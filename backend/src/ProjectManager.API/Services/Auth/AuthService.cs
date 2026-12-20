using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OtpNet;
using ProjectManager.API.Common.Constants;
using ProjectManager.API.Common.Exceptions;
using ProjectManager.API.Common.Options;
using ProjectManager.API.Common.Security;
using ProjectManager.API.Data;
using ProjectManager.API.DTOs.Auth;
using ProjectManager.API.Model;
using ProjectManager.API.Services.CurrentUserService;
using ProjectManager.API.Services.EmailService;
using ProjectManager.API.Services.EncryptionService;
using ProjectManager.API.Services.RateLimit;
//A névtér és az osztály neve egybeesik, ezért a statikus tagokhoz alias kell
using EncryptionSvc = ProjectManager.API.Services.EncryptionService.EncryptionService;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ProjectManager.API.Services.Auth
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly ICurrentUserService _currentUserService;
        private readonly IEmailService _emailService;
        private readonly IRateLimitService _rateLimitService;
        private readonly IEncryptionService _encryptionService;
        private readonly ILogger<AuthService> _logger;
        private readonly JwtOptions _jwtOptions;
        private readonly IHttpContextAccessor _httpContextAccessor;

        //Explicit work factor: enélkül a könyvtár alapértelmezettjét használnánk, amely egy csomagfrissítéssel csendben megváltozhat.
        //A Verify a hash-ből olvassa ki a faktort, ezért a korábban mentett jelszavak továbbra is érvényesek maradnak.
        private const int BcryptWorkFactor = 12;

        //A rotációs lánc követésének korlátja - lásd ResolveRotationRaceAsync.
        //A lánc csak akkor nyúlik, ha a türelmi ablakon belül többször is rotáltak,
        //a korlát azért van, hogy sérült adat se okozhasson végtelen ciklust.
        private const int MaxRotationRaceHops = 5;

        //A bejelentkezés gyakori művelet, ezért magasabb, mint a jelszó-visszaállítás 15-ös IP-korlátja.
        //Egy közös kijárat mögötti csapatnak bőven elég, egy címlista végigpróbálásához viszont kevés.
        private const int LoginIpAttemptsPerWindow = 50;

        //A két tokenbeváltó végpont korlátja. NEM a találgatás ellen: a tokenek 256 bitesek
        //(SecureTokenGenerator), a brute force nem reális fenyegetés - ugyanaz az érvelés,
        //mint a meghívó tokennél. Amit megszüntet: hitelesítés nélkül, korlátlanul indítható
        //adatbázis-lekérdezés. Mindkettő CSAK IP-alapú, mert e-mailt nem is kapunk, csak tokent.
        //A küszöb azért tágabb a forgot_password_ip 15-énél, mert itt a jóhiszemű használat
        //egy megosztott kijárat mögül több kérést is jelenthet (elgépelt link újrapróbálása).
        private const int ResetPasswordIpAttemptsPerWindow = 10;
        private const int VerifyEmailIpAttemptsPerWindow = 20;

        //Ugyanannyi, mint a jelszó-visszaállító tokené: elég idő a levél megnyitására, 
        //de a token nem marad korlátlanul érvényes. Lejárat után új link kérhető.
        private static readonly TimeSpan EmailVerificationTokenLifetime = TimeSpan.FromHours(1);

        //A nem létező email ágán is le kell futnia egy BCrypt ellenőrzésnek,
        //különben a válaszidő elárulja, létezik-e a fiók. Egyszer számoljuk ki, induláskor.
        private static readonly string DummyPasswordHash =
            BCrypt.Net.BCrypt.HashPassword("timing-equalization-placeholder", BcryptWorkFactor);

        public AuthService(
            AppDbContext context, 
            ICurrentUserService currentUserService, 
            IEmailService emailService,
            IRateLimitService rateLimitService,
            IEncryptionService encryptionService,
            ILogger<AuthService> logger,
            IOptions<JwtOptions> jwtOptions,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _currentUserService = currentUserService;
            _emailService = emailService;
            _rateLimitService = rateLimitService;
            _encryptionService = encryptionService;
            _logger = logger;
            _jwtOptions = jwtOptions.Value;
            _httpContextAccessor = httpContextAccessor;
        }

        private string GetIpAddress() =>
            _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        //Az email cím nem kerülhet nyersen a naplóba. A JWT titokkal kulcsolt HMAC determinisztikus,
        //tehát a bejegyzések továbbra is összefűzhetők egy fiókra, de a cím a napló birtokában sem állítható vissza.
        private string EmailRef(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "unknown";

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_jwtOptions.Secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()));
            return Convert.ToHexString(hash)[..12].ToLowerInvariant();
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            //Rate limiting
            var ipAddress = GetIpAddress();
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"login:{ipAddress}:{dto.Email}", 5, TimeSpan.FromMinutes(15));
            if (isLimited)
            {
                _logger.LogWarning("Rate limit elérve bejelentkezésnél | EmailRef: {EmailRef}", EmailRef(dto.Email));
                throw new RateLimitException($"Meghaladtad a maximális bejelentkezési kísérletek számát! Próbáld újra {retryAfter} másodperc múlva!");
            }

            //Tágabb, csak IP-alapú korlát. A fenti kulcs az e-mail címet is tartalmazza, tehát
            //minden új címhez ÚJ vödör tartozik - egyetlen gépről így korlátlanul lehetne
            //végigpróbálni egy címlistát. A szűkebb kulcs mégis kell: önmagában az IP-alapú
            //korlát egy megosztott kijáratról kizárná a jóhiszemű felhasználókat.
            var (isIpLimited, ipRetryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"login_ip:{ipAddress}", LoginIpAttemptsPerWindow, TimeSpan.FromMinutes(15));
            if (isIpLimited)
            {
                _logger.LogWarning("IP szintű rate limit elérve bejelentkezésnél | IP: {IpAddress}", ipAddress);
                throw new RateLimitException($"Túl sok kérés. Próbáld újra {ipRetryAfter} másodperc múlva!");
            }

            //DB ellenörzése
            var user = await _context.Users.FirstOrDefaultAsync(user => user.Email == dto.Email);

            //A Verify akkor is lefut, ha nincs ilyen felhasználó: így a válaszidő nem árulja el a fiók létezését
            var isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user?.PasswordHash ?? DummyPasswordHash);

            if (user == null || !isPasswordValid)
            {
                _logger.LogWarning("Sikertelen bejelentkezés | EmailRef: {EmailRef}", EmailRef(dto.Email));
                throw new ValidationException("Hibás email vagy jelszó!");
            }

            //Letiltott fiók nem léphet be - a hibaüzenet szándékosan általános
            if (!user.IsActive)
            {
                _logger.LogWarning("Bejelentkezési kísérlet letiltott fiókkal | UserId: {UserId}", user.Id);
                throw new ValidationException("Hibás email vagy jelszó!");
            }

            //Ha TOTP aktív akkor ne adjunk JWT-t, csak jelezzük hogy kell a TOTP token
            if (user.IsTotpEnabled)
            {
                _logger.LogInformation("TOTP szükséges | UserId: {UserId}", user.Id);
                return new AuthResponseDto
                {
                    RequiresTotp = true,
                    Email = user.Email,
                    UserId = user.Id,
                    DisplayName = user.DisplayName
                };
            }

            //Token előállítás
            var token = CreateToken(user);

            //Refresh Token
            var refreshTokenEntry = new RefreshToken
            {
                Token = SecureTokenGenerator.Generate(),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.RefreshTokenLifetimeMinutes),
                RememberMe = dto.RememberMe
            };

            await _context.RefreshTokens.AddAsync(refreshTokenEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Sikeres bejelentkezés | UserId: {UserId}", user.Id);

            return new AuthResponseDto
            {
                Token = token,
                UserId = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                RefreshToken = refreshTokenEntry.Token,
                RememberMe = refreshTokenEntry.RememberMe
            };
        }

        private string CreateToken(User user)
        {
            //Claims: A token tartalma
            var claims = new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.DisplayName)
            };

            //Aláíró kulcs
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_jwtOptions.Secret));

            var token = new JwtSecurityToken(
                issuer: _jwtOptions.Issuer,
                audience: _jwtOptions.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtOptions.ExpiryMinutes),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, string ipAddress)
        {
            //A rate limit MINDEN ág előtt fut: ha a foglaltság-ellenőrzés előzné meg,
            //a támadó a számláló növelése nélkül tesztelhetne tetszőleges címeket
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"register:{ipAddress}", 5, TimeSpan.FromHours(1));
            if (isLimited)
            {
                _logger.LogWarning("Rate limit elérve regisztrációnál | IP: {IpAddress}", ipAddress);
                throw new RateLimitException($"Túl sok regisztrációs kísérlet. Próbáld újra {retryAfter} másodperc múlva!");
            }

            //A hatályos verzió a legkésőbbi, már hatályba lépett sor,
            //Ygy nincs külön "aktív" jelző, ami elavulhatna, és egy jövőbeli verzió előre felvehető.
            var currentTermsVersion = await _context.TermsVersions
                .Where(tv => tv.EffectiveFrom <= DateTime.UtcNow)
                .OrderByDescending(tv => tv.EffectiveFrom)
                .FirstOrDefaultAsync();

            if (currentTermsVersion == null)
            {
                //Konfigurációs hiba: a startup seednek ezt létre kellett volna hoznia.
                //Inkább nem engedjünk regisztrálni, mint hogy elfogadás nélküli fiók jöjjön létre.
                _logger.LogError("Nincs hatályos dokumentumverzió az adatbázisban, a regisztráció elutasítva!");
                throw new ValidationException("A regisztráció átmenetileg nem érhető el. Próbáld újra később!");
            }

            if (dto.AcceptedTermsVersion != currentTermsVersion.Version)
            {
                //Jellemzően régóta nyitva hagyott, gyorsítótárazott felület
                _logger.LogWarning(
                    "Nem a hatályos dokumentumverzió elfogadása | Kapott: {Received} | Hatályos: {Current}",
                    dto.AcceptedTermsVersion, currentTermsVersion.Version);
                throw new ValidationException(
                    "A felhasználási feltételek időközben módosultak. Töltsd újra az oldalt, és fogadd el a friss változatot!");
            }

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            {
                _logger.LogWarning("Regisztrációs kísérlet foglalt email-lel | EmailRef: {EmailRef}", EmailRef(dto.Email));
                throw new ValidationException("Ez az email már foglalt!");
            }
            
            User user = new()
            {
                Email = dto.Email,
                DisplayName = dto.DisplayName,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, BcryptWorkFactor)
            };

            //Az elfogadás a felhasználóval EGY mentésben, tehát egy tranzakcióban keletkezik:
            //elfogadás nélküli fiók még részleges hiba esetén sem jöhet létre.
            //A navigációs gyűjteményen át vesszük fel, így a UserId-t az EF köti be.
            user.TermsAcceptances.Add(new UserTermsAcceptance
            {
                TermsVersionId = currentTermsVersion.Id,
                AcceptedAt = DateTime.UtcNow
            });

            //A felvétel DB-be + mentés
            await _context.AddAsync(user);
            await _context.SaveChangesAsync();

            //Token előállítás
            var token = CreateToken(user);

            //Refresh Token
            var refreshTokenEntry = new RefreshToken
            {
                Token = SecureTokenGenerator.Generate(),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.RefreshTokenLifetimeMinutes),
            };

            await _context.RefreshTokens.AddAsync(refreshTokenEntry);

            var verificationToken = SecureTokenGenerator.Generate();
            user.EmailVerificationToken = verificationToken;
            user.EmailVerificationTokenExpiresAt = DateTime.UtcNow.Add(EmailVerificationTokenLifetime);
            await _context.SaveChangesAsync();

            await _emailService.SendEmailVerificationAsync(user.Email, user.DisplayName, verificationToken);

            _logger.LogInformation("Sikeres regisztráció | UserId: {UserId}", user.Id);

            return new AuthResponseDto
            {
                Token = token,
                UserId = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                RefreshToken = refreshTokenEntry.Token
            };
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
        {
            //A rotáció EGYETLEN tranzakcióban fut, és ez nem a félbeszakadás ellen véd.
            //Enélkül a versenyben vesztes fél beleláthatna a félkész állapotba - a régi sor
            //már visszavonva, az utód sora még nincs meg, és egy ártatlan versenyhelyzetet
            //visszajátszásnak minősítene. Tranzakcióval a vesztes vagy a módosítás ELŐTTI
            //állapotot látja (és akkor a saját UPDATE-je vár a sorzárolásra), vagy a teljes,
            //utódostul kiírt utániat.
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var revokedAt = DateTime.UtcNow;

            //A token értékét ELŐRE előállítjuk, hogy a visszavonás és az utódra mutató
            //hivatkozás ugyanabban az UPDATE-ben íródjon ki: így nincs olyan pillanat,
            //amikor a sor visszavont, de a lánc nem követhető.
            var newTokenValue = SecureTokenGenerator.Generate();

            //Feltételes UPDATE, csak akkor állítja is_revoked = true-ra
            //ha is_revoked még false, ettől atomikus: nem lehet race condition!
            var rowsAffected = await _context.RefreshTokens
                .Where(rf => rf.Token == refreshToken && !rf.IsRevoked)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(rf => rf.IsRevoked, true)
                    .SetProperty(rf => rf.RevokedAt, revokedAt)
                    .SetProperty(rf => rf.ReplacedByToken, newTokenValue));

            if (rowsAffected == 0)
            {
                //Nem minden sikertelen rotáció visszajátszás - lásd ResolveRotationRaceAsync.
                var successor = await ResolveRotationRaceAsync(refreshToken);

                if (successor == null)
                {
                    await HandleFailedRotationAsync(refreshToken);
                    //A riasztás írásait meg kell tartani, ezért a dobás ELŐTT commitolunk:
                    //a using rollbackje különben visszacsinálná a visszavonásokat.
                    await transaction.CommitAsync();
                    throw new ValidationException("Token nem található vagy már felhasználva!");
                }

                var raceUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == successor.UserId);

                if (raceUser == null)
                    throw new NotFoundException("Felhasználó nem található!");

                if (!raceUser.IsActive)
                    throw new ValidationException("Token nem található vagy már felhasználva!");

                _logger.LogWarning(
                    "Rotációs versenyhelyzet feloldva, az élő utód munkamenetét adjuk vissza " +
                    "| UserId: {UserId}", raceUser.Id);

                //A tranzakció itt commit nélkül, visszagörgetéssel zárul - és ez helyes:
                //ezen az ágon a feltételes UPDATE nulla sort érintett, tehát nincs mit menteni.
                return BuildAuthResponse(raceUser, successor);
            }

            //Token adatainak lekérése
            var refreshTokenEntry = await _context.RefreshTokens
                .FirstOrDefaultAsync(rf => rf.Token == refreshToken);

            if (refreshTokenEntry!.ExpiresAt < DateTime.UtcNow)
            {
                //A visszavonás maradjon érvényben: a lejárt tokent ne lehessen újra bemutatni
                await transaction.CommitAsync();
                _logger.LogWarning("Lejárt refresh token használata | UserId: {UserId}", refreshTokenEntry.UserId);
                throw new ValidationException("Token lejárt!");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == refreshTokenEntry.UserId);

            if (user == null)
                throw new NotFoundException("Felhasználó nem található!");

            //Letiltott fiók a meglévő refresh tokenjével sem újíthat meg munkamenetet
            if (!user.IsActive)
            {
                //Itt is: a visszavonás a védelem része, nem szabad visszagörgetni
                await transaction.CommitAsync();
                _logger.LogWarning("Token megújítási kísérlet letiltott fiókkal | UserId: {UserId}", user.Id);
                throw new ValidationException("Token nem található vagy már felhasználva!");
            }

            var newRefreshTokenEntry = new RefreshToken
            {
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.RefreshTokenLifetimeMinutes),
                Token = newTokenValue,
                UserId = user.Id,
                RememberMe = refreshTokenEntry.RememberMe
            };

            await _context.RefreshTokens.AddAsync(newRefreshTokenEntry);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Token megújítva | UserId: {UserId}", user.Id);

            return BuildAuthResponse(user, newRefreshTokenEntry);
        }

        /// <summary>
        /// Egy sikertelen rotáció nem feltétlenül visszajátszás.
        ///
        /// A kliens több ablaka UGYANAZT a sütit küldi, a megújítás-összevonás
        /// (<c>refreshTokenOnce</c>) viszont ablakonként. Ha két fül egyszerre újít meg -
        /// jellemzően alvásból ébredéskor, amikor minden lemaradt időzítő egyszerre sül el -,
        /// akkor az egyik nyer, a másik ugyanazzal a MÁR visszavont tokennel érkezik. Ez
        /// ártatlan verseny, nem támadás; riasztásként kezelve a felhasználót minden
        /// eszközéről kiléptetné. Ugyanez az indoklás áll a <c>LogoutAsync</c> törlése mögött.
        ///
        /// A megkülönböztetés az IDŐ: a verseny ezredmásodperceken belül zajlik, 
        /// a lopott token visszajátszása jellemzően órákkal később. 
        /// A türelmi ablakon belül visszavont token ezért versenynek számít, az azon kívüli visszajátszásnak.
        ///
        /// Ára van, és ezt ki kell mondani: az a támadó, aki az ablakon BELÜL játszik vissza, riasztás nélkül kap munkamenetet. 
        /// Ezért rövid az ablak, és ezért nem környezeti változó.
        ///
        /// A vesztes fél az utódot kapja vissza, ÚJABB rotáció nélkül: 
        /// így a fülek ugyanarra a tokenre futnak ki, és nem indul azonnal újabb verseny.
        /// </summary>
        /// <returns>Az élő utód, ha versenyhelyzet volt; <c>null</c>, ha visszajátszás-gyanú.</returns>
        private async Task<RefreshToken?> ResolveRotationRaceAsync(string presentedToken)
        {
            var graceCutoff = DateTime.UtcNow.AddSeconds(-_jwtOptions.RefreshRotationGraceSeconds);

            var current = await _context.RefreshTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(rf => rf.Token == presentedToken);

            for (var hop = 0; hop < MaxRotationRaceHops; hop++)
            {
                //A RevokedAt hiánya a mező bevezetése előtti sorokat jelenti: azokról nem
                //tudjuk, mikor lettek visszavonva, tehát a szigorúbb ágra kerülnek.
                if (current == null
                    || !current.IsRevoked
                    || current.RevokedAt == null
                    || current.RevokedAt < graceCutoff
                    || current.ReplacedByToken == null)
                    return null;

                var successor = await _context.RefreshTokens
                    .AsNoTracking()
                    .FirstOrDefaultAsync(rf => rf.Token == current.ReplacedByToken);

                if (successor != null && !successor.IsRevoked)
                    return successor.ExpiresAt < DateTime.UtcNow ? null : successor;

                //Az utódot időközben SZINTÉN rotálták: a láncot tovább követjük
                current = successor;
            }

            return null;
        }

        private AuthResponseDto BuildAuthResponse(User user, RefreshToken refreshTokenEntry) => new()
        {
            DisplayName = user.DisplayName,
            Token = CreateToken(user),
            Email = user.Email,
            UserId = user.Id,
            RefreshToken = refreshTokenEntry.Token,
            RememberMe = refreshTokenEntry.RememberMe
        };

        public async Task LogoutAsync(string refreshToken)
        {
            var refreshTokenEntry = await _context.RefreshTokens.FirstOrDefaultAsync(rf =>
                rf.Token == refreshToken);

            if (refreshTokenEntry == null)
            {
                _logger.LogWarning("Kijelentkezési kísérlet érvénytelen tokennel");
                throw new ValidationException("Token nem található!");
            }

            //Törlés, nem visszavonás. Enélkül a kijelentkezett token megkülönböztethetetlen
            //lenne a rotáció során visszavonttól, és egy ártatlan versenyhelyzet - a háttérfül
            //még egyszer megpróbálja - a visszajátszás-riasztást váltaná ki, ami MINDEN
            //eszközről kiléptetné a felhasználót. A naplózási érték elhanyagolható:
            //a TokenCleanupJob amúgy is takarítja ezeket a sorokat.
            _context.RefreshTokens.Remove(refreshTokenEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Sikeres kijelentkezés | UserId: {UserId}", refreshTokenEntry.UserId);
        }

        public async Task<UserProfileDto> MeAsync(Guid userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található");

            return new UserProfileDto
            {
                DisplayName = user.DisplayName,
                Email = user.Email,
                UserId = user.Id,
                IsTotpEnabled = user.IsTotpEnabled,
                IsEmailVerified = user.IsEmailVerified
            };
        }

        public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId);

            if (user == null)
                throw new NotFoundException("Felhasználó nem található");
            
            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            {
                _logger.LogWarning("Sikertelen jelszóváltoztatás - hibás jelenlegi jelszó | UserId: {UserId}", userId);
                throw new ValidationException("Hibás jelenlegi jelszó!");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword, BcryptWorkFactor);
            await _context.SaveChangesAsync();

            //Minden meglévő munkamenet érvénytelenítése - a jelszóváltás célja pont az,
            //hogy egy esetleges támadó hozzáférése megszűnjön
            var revokedCount = await RevokeAllRefreshTokensAsync(userId);

            _logger.LogInformation(
                "Jelszó sikeresen megváltoztatva | UserId: {UserId} | Visszavont refresh tokenek: {RevokedCount}", userId, revokedCount);
        }
        
        public async Task DeleteAccountAsync(DeleteAccountDto dto)
        {
            var userId = _currentUserService.UserId;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található!");

            //Ismételt hitelesítés: egy ellopott access token önmagában ne tudjon fiókot törölni
            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            {
                _logger.LogWarning("Sikertelen fióktörlés - hibás jelszó | UserId: {UserId}", userId);
                throw new ForbiddenException("Hibás jelszó!");
            }

            //Ha a fiókon él a második faktor, a törlés sem kerülheti meg
            if (user.IsTotpEnabled)
            {
                if (string.IsNullOrWhiteSpace(dto.TotpToken))
                    throw new ValidationException("A fiók törléséhez add meg a kétfaktoros kódot is!");

                if (string.IsNullOrEmpty(user.TotpSecret))
                    throw new ValidationException("TOTP nincs beállítva!");

                var totp = new Totp(Base32Encoding.ToBytes(ReadTotpSecret(user.TotpSecret)));
                if (!totp.VerifyTotp(dto.TotpToken, out _, VerificationWindow.RfcSpecifiedNetworkDelay))
                {
                    _logger.LogWarning("Sikertelen fióktörlés - érvénytelen TOTP | UserId: {UserId}", userId);
                    throw new ForbiddenException("Érvénytelen kétfaktoros kód!");
                }
            }

            //Jelenleg nincs tulajdonos jogosultság átadás / felhatalmazás, és minden projektnek pontosan egy Ownere van.
            //Ha van projektje akkor megtagadjuk a törlést, elöbb törölje önszántából a projektjeit.
            var ownedProjects = await _context.Projects
                .Where(p => p.OwnerId == userId)
                .Select(p => p.Name)
                .OrderBy(name => name)
                .ToListAsync();

            if (ownedProjects.Count > 0)
            {
                throw new ConflictException(
                    "A fiók törlése előtt töröld az általad tulajdonolt projekteket: " +
                    string.Join(", ", ownedProjects));
            }

            //A régi nevet az activity-leírásokhoz még használnunk kell, ezért az átírás ELŐTT mentjük
            var oldDisplayName = user.DisplayName;

            //Egy tranzakció: félbeszakadva nem maradhat félig anonimizált fiók
            //
            //A művelet HATÓKÖRE a fiók saját azonosítói (e-mail, név, jelszó-hash, második
            //faktor) és a rendszer által GENERÁLT szövegek. Amit nem fed, és amit ezért nem is
            //szabad anonimizálásnak nevezni: a szabad szöveges tartalom (hozzászólások,
            //feladatcímek és -leírások, csatolmányok fájlnevei) bármit tartalmazhat, amit
            //valaki beírt, a git hivatkozásokon tárolt szerzői név és e-mail pedig külön
            //adatkör (az integrációval, illetve a projekttel együtt szűnik meg).
            //Ezek kérelemre, kézzel kereshetők meg - lásd OPERATIONS.md, érintetti kérések.
            await using var transaction = await _context.Database.BeginTransactionAsync();

            user.Email = UserAnonymization.EmailFor(user.Id);
            user.DisplayName = UserAnonymization.DisplayName;
            //Friss véletlen hash: az üres érték bejelentkezési ágakon okozhatna meglepetést
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                SecureTokenGenerator.Generate(), BcryptWorkFactor);
            user.TotpSecret = null;
            user.IsTotpEnabled = false;
            user.EmailVerificationToken = null;
            user.EmailVerificationTokenExpiresAt = null;
            user.IsEmailVerified = false;
            user.IsActive = false;
            user.DeletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            //Valódi törlés, az felhasználóhoz kötődő elemeknek nincs értelme törlés után.
            var refreshDeleted = await _context.RefreshTokens
                .Where(rt => rt.UserId == userId)
                .ExecuteDeleteAsync();

            var resetDeleted = await _context.PasswordResetTokens
                .Where(t => t.UserId == userId)
                .ExecuteDeleteAsync();

            var activitiesUpdated = await ScrubDisplayNameFromActivitiesAsync(userId, oldDisplayName);

            await transaction.CommitAsync();
            
            _logger.LogInformation(
                "{EventType} | UserId: {UserId} | ErasedAt: {ErasedAt} | Törölt refresh tokenek: {RefreshCount} | "
                + "Törölt jelszó-tokenek: {ResetCount} | Átírt activity sorok: {ActivityCount}",
                "UserErasure", userId, user.DeletedAt, refreshDeleted, resetDeleted, activitiesUpdated);
        }

        /// <summary>
        /// A régi DisplayName-et lecseréli az ÖRÖKÖLT activity-leírásokban.
        ///
        /// Ez mostmár csak biztonsági háló. 
        /// Az activity-leírások sablont tárolnak, a neveket a kiolvasás helyettesíti be a hivatkozott felhasználó aktuális nevéből,
        /// így az anonimizálás magától érvényesül, és az átnevezés sem hagy hátra régi nevet.
        ///
        /// A sablonok bevezetése ELŐTT keletkezett sorok viszont kész szöveget tartalmaznak beégetett névvel.
        /// Azokat ez a csere próbálja eltakarítani.
        ///
        /// KORLÁT (csak az örökölt sorokra): substring-csere, tehát egy rövid név más szöveg
        /// belsejébe is beleeshet, és csak az UTOLSÓ nevet ismeri - ha a felhasználó korábban
        /// átnevezte magát, a régebbi néven keletkezett örökölt sorok érintetlenek maradnak.
        ///
        /// A hatókör azok a projektek, ahol a felhasználó tag volt, nem csak ahol ő az ActorId:
        /// az örökölt szövegekben a név elszenvedőként is szerepelhet
        /// ("X eltávolította Y-t a projektből").
        /// </summary>
        private async Task<int> ScrubDisplayNameFromActivitiesAsync(Guid userId, string oldDisplayName)
        {
            if (string.IsNullOrWhiteSpace(oldDisplayName))
                return 0;

            var projectIds = await _context.ProjectMembers
                .Where(pm => pm.UserId == userId)
                .Select(pm => pm.ProjectId)
                .ToListAsync();

            if (projectIds.Count == 0)
                return 0;

            return await _context.Activities
                .Where(a => projectIds.Contains(a.ProjectId) && a.Description.Contains(oldDisplayName))
                .ExecuteUpdateAsync(s => s.SetProperty(
                    a => a.Description,
                    a => a.Description.Replace(oldDisplayName, UserAnonymization.DisplayName)));
        }
        
        /// <summary>
        /// A tárolt TOTP titok nyers base32 alakja.
        ///
        /// Megengedő olvasás: a titkosítás bevezetése előtt mentett értékek prefix nélkül, nyersen állnak az adatbázisban,
        /// és azokat NEM szabad megpróbálni visszafejteni - a base32 szöveg átmegy a base64 dekódoláson,
        /// a Decrypt szeletelése viszont már kivétellel szállna el, vagyis a felhasználó nem tudna bejelentkezni.
        ///
        /// Az induláskor futó EncryptExistingTotpSecretsAsync ezeket fokozatosan felszámolja;
        /// az ág addig marad, amíg biztosan nincs prefix nélküli sor.
        /// </summary>
        private string ReadTotpSecret(string storedSecret) =>
            EncryptionSvc.IsEncrypted(storedSecret)
                ? _encryptionService.Decrypt(storedSecret)
                : storedSecret;

        /// <summary>
        /// Sikertelen token-rotáció: a feltételes UPDATE nem talált visszavonatlan sort.
        ///
        /// Két eset lehet. Ha a sor NEM létezik, találgatásról van szó - nincs mit tenni.
        /// Ha viszont LÉTEZIK és visszavont, akkor egy már elhasznált tokent játszottak vissza,
        /// és ez lopott token jele: valaki más már rotált vele, vagy épp most rotál.
        ///
        /// A válasz a felhasználó ÖSSZES tokenjének visszavonása. 
        /// Enélkül a támadó tokenje érvényben maradna, a jogos felhasználó pedig csak annyit látna,
        /// hogy ki kellett jelentkeznie - a hozzáférés a támadónál maradna.
        ///
        /// A kijelentkezés ezért TÖRLI a sort, nem visszavonja: különben minden kijelentkezés
        /// utáni késői kérés ide futna be.
        /// </summary>
        private async Task HandleFailedRotationAsync(string refreshToken)
        {
            var replayed = await _context.RefreshTokens
                .FirstOrDefaultAsync(rf => rf.Token == refreshToken);

            if (replayed == null)
            {
                _logger.LogWarning("Nem létező refresh token használata");
                return;
            }

            var revokedCount = await RevokeAllRefreshTokensAsync(replayed.UserId);

            _logger.LogWarning(
                "Refresh token visszajátszás - minden munkamenet visszavonva | UserId: {UserId} | Visszavont tokenek: {RevokedCount}",
                replayed.UserId, revokedCount);
        }

        //Egy felhasználó összes nem revoked refresh tokenjének revoke-olja.
        //Jelszóváltás, jelszó-visszaállítás és 2FA módosítás után kinyirja a munkameneteket.
        private async Task<int> RevokeAllRefreshTokensAsync(Guid userId)
        {
            var revokedAt = DateTime.UtcNow;

            return await _context.RefreshTokens
                .Where(rt => rt.UserId == userId && !rt.IsRevoked)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(rt => rt.IsRevoked, true)
                    .SetProperty(rt => rt.RevokedAt, revokedAt));
        }

        public async Task<UserProfileDto> ChangeUserProfileAsync(Guid userId, UpdateProfileDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == userId);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található");

            user.DisplayName = dto.DisplayName;
            await _context.SaveChangesAsync();
            return new UserProfileDto
            {
                DisplayName = user.DisplayName,
                Email = user.Email,
                UserId = user.Id
            };
        }

        public async Task<TotpSetupResponseDto> SetupTotpAsync()
        {
            var userId = _currentUserService.UserId;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található!");

            //Aktív 2FA mellett a secret nem írható felül: különben egy eltulajdonított
            //munkamenettel kizárható a jogos tulajdonos a saját fiókjából új secret felülírással
            if (user.IsTotpEnabled)
            {
                _logger.LogWarning("2FA újrabeállítási kísérlet aktív 2FA mellett | UserId: {UserId}", userId);
                throw new ValidationException(
                    "A kétfaktoros hitelesítés már aktív. Előbb kapcsold ki, majd állítsd be újra!");
            }

            //Random 20 byte-os secret generálás
            var secretKey = KeyGeneration.GenerateRandomKey(20);
            var base32Secret = Base32Encoding.ToString(secretKey);

            //Ideiglenesen tároljuk (még nincs aktiválva). Titkosítva: a titok állandó és a
            //jelszótól független, tehát egy adatbázis-szivárgás után is ez az egyetlen dolog,
            //ami a második faktort még megvédi. A kulcs környezeti változóban él, nem a DB-ben.
            user.TotpSecret = _encryptionService.Encrypt(base32Secret);
            await _context.SaveChangesAsync();

            //otpauth:// URI generálás Google Authenticator számára
            var otpAuthUri = $"otpauth://totp/ProjectManager:{Uri.EscapeDataString(user.Email)}" +
                             $"?secret={base32Secret}&issuer=ProjectManager&algorithm=SHA1&digits=6&period=30";

            return new TotpSetupResponseDto
            {
                SecretKey = base32Secret,
                OtpAuthUri = otpAuthUri
            };
        }

        public async Task<bool> VerifyAndEnableTotpAsync(string token)
        {
            var userId = _currentUserService.UserId;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található!");
            if (string.IsNullOrEmpty(user.TotpSecret))
                throw new ValidationException("TOTP nincs beállítva!");

            var secretKey = Base32Encoding.ToBytes(ReadTotpSecret(user.TotpSecret));
            var totp = new Totp(secretKey);

            var isValid = totp.VerifyTotp(
                token,
                out _,
                VerificationWindow.RfcSpecifiedNetworkDelay
            );

            if (!isValid)
            {
                _logger.LogWarning("Sikertelen TOTP aktiválás - érvénytelen token | UserId: {UserId}", userId);
                return false;
            }
                

            user.IsTotpEnabled = true;
            await _context.SaveChangesAsync();

            //A 2FA bekapcsolása előtt nyitott munkamenetek még 2FA nélkül jöhettek létre,
            //ezeket is érvényteleníteni kell, különben a védelem megkerülhető marad egy régi kapcsolaton keresztül
            var revokedCount = await RevokeAllRefreshTokensAsync(userId);

            _logger.LogInformation(
                "TOTP sikeresen aktiválva | UserId: {UserId} | Visszavont refresh tokenek: {RevokedCount}", userId, revokedCount);
            return true;
        }

        public async Task DisableTotpAsync(DisableTotpDto dto)
        {
            var userId = _currentUserService.UserId;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található!");

            //Ismételt hitelesítés: egy ellopott access token önmagában ne tudja
            //leszedni a fiókról a második faktort
            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            {
                _logger.LogWarning("Sikertelen 2FA kikapcsolás - hibás jelszó | UserId: {UserId}", userId);
                throw new ForbiddenException("Hibás jelszó!");
            }

            //A jelszó egymagában nem elég: ez a művelet SZÜNTETI MEG a második faktort,
            //tehát utána a fiókot már csak a jelszó védi, és a támadó saját titkot
            //állíthatna be. Egy ellopott munkamenet + kiszivárgott jelszó párosnak ezért
            //itt is el kell buknia a kódon - ugyanaz az érvelés, mint a fióktörlésnél.
            //Nem rontja a visszanyerhetőséget: a kikapcsolás végpontja csak bejelentkezve
            //érhető el, a bejelentkezés pedig aktív második faktor mellett amúgy is kódot kér.
            if (user.IsTotpEnabled)
            {
                if (string.IsNullOrWhiteSpace(dto.TotpToken))
                    throw new ValidationException("A kikapcsoláshoz add meg a kétfaktoros kódot is!");

                if (string.IsNullOrEmpty(user.TotpSecret))
                    throw new ValidationException("TOTP nincs beállítva!");

                var totp = new Totp(Base32Encoding.ToBytes(ReadTotpSecret(user.TotpSecret)));

                if (!totp.VerifyTotp(dto.TotpToken, out _, VerificationWindow.RfcSpecifiedNetworkDelay))
                {
                    _logger.LogWarning("Sikertelen 2FA kikapcsolás - érvénytelen TOTP | UserId: {UserId}", userId);
                    throw new ForbiddenException("Érvénytelen kétfaktoros kód!");
                }
            }

            user.TotpSecret = null;
            user.IsTotpEnabled = false;
            await _context.SaveChangesAsync();

            //A 2FA szintjének csökkentése után minden korábbi munkamenet érvénytelen
            var revokedCount = await RevokeAllRefreshTokensAsync(userId);

            _logger.LogInformation(
                "TOTP kikapcsolva | UserId: {UserId} | Visszavont refresh tokenek: {RevokedCount}", userId, revokedCount);
        }

        public async Task<AuthResponseDto> LoginWithTotpAsync(LoginWithTotpDto dto)
        {
            var ipAddress = GetIpAddress();
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"login:{ipAddress}:{dto.Email}", 5, TimeSpan.FromMinutes(15));
            if (isLimited)
            {
                _logger.LogWarning("Rate limit elérve TOTP bejelentkezésnél | EmailRef: {EmailRef}", EmailRef(dto.Email));
                throw new RateLimitException($"Meghaladtad a maximális bejelentkezési kísérletek számát! Próbáld újra {retryAfter} másodperc múlva!");
            }

            //Tágabb, csak IP-alapú korlát. A fenti kulcs az e-mail címet is tartalmazza,
            //tehát minden új címhez ÚJ vödör tartozik - egyetlen gépről így korlátlanul lehetne végigpróbálni egy címlistát.
            //A szűkebb kulcs mégis kell: önmagában az IP-alapú korlát egy megosztott kijáratról kizárná a jóhiszemű felhasználókat.
            var (isIpLimited, ipRetryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"login_ip:{ipAddress}", LoginIpAttemptsPerWindow, TimeSpan.FromMinutes(15));
            if (isIpLimited)
            {
                _logger.LogWarning("IP szintű rate limit elérve bejelentkezésnél | IP: {IpAddress}", ipAddress);
                throw new RateLimitException($"Túl sok kérés. Próbáld újra {ipRetryAfter} másodperc múlva!");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);

            var isPasswordValid = BCrypt.Net.BCrypt.Verify(
                dto.Password,
                user?.PasswordHash ?? DummyPasswordHash);

            if (user == null || !isPasswordValid)
            {
                _logger.LogWarning("Sikertelen TOTP bejelentkezés - hibás jelszó | EmailRef: {EmailRef}", EmailRef(dto.Email));
                throw new ValidationException("Hibás email vagy jelszó!");
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("TOTP bejelentkezési kísérlet letiltott fiókkal | UserId: {UserId}", user.Id);
                throw new ValidationException("Hibás email vagy jelszó!");
            }

            if (!user.IsTotpEnabled || string.IsNullOrEmpty(user.TotpSecret))
                throw new ValidationException("TOTP nincs bekapcsolva ennél a felhasználónál!");

            var secretKey = Base32Encoding.ToBytes(ReadTotpSecret(user.TotpSecret));
            var totp = new Totp(secretKey);

            var isValid = totp.VerifyTotp(
                dto.TotpToken,
                out _,
                VerificationWindow.RfcSpecifiedNetworkDelay
            );

            if (!isValid)
            {
                _logger.LogWarning("Sikertelen TOTP bejelentkezés - érvénytelen token | UserId: {UserId}", user.Id);
                throw new ValidationException("Érvénytelen TOTP token!");
            } 

            var token = CreateToken(user);

            var refreshTokenEntry = new RefreshToken
            {
                Token = SecureTokenGenerator.Generate(),
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.RefreshTokenLifetimeMinutes),
                RememberMe = dto.RememberMe
            };

            await _context.RefreshTokens.AddAsync(refreshTokenEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Sikeres TOTP bejelentkezés | UserId: {UserId}", user.Id);

            return new AuthResponseDto
            {
                Token = token,
                UserId = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                RefreshToken = refreshTokenEntry.Token,
                IsTotpEnabled = true,
                RememberMe = refreshTokenEntry.RememberMe
            };
        }

        public async Task VerifyEmailAsync(string token)
        {
            //A korlát a lekérdezés ELŐTT fut, különben nem védene attól, amiért van:
            //a hitelesítés nélküli adatbázis-terheléstől. Ugyanaz a sorrend, mint a
            //webhook végponton és a regisztráción.
            var ipAddress = GetIpAddress();
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"verify_email_ip:{ipAddress}", VerifyEmailIpAttemptsPerWindow, TimeSpan.FromHours(1));

            if (isLimited)
                throw new RateLimitException(
                    $"Túl sok megerősítési kísérlet! Próbáld újra {retryAfter} másodperc múlva!");

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.EmailVerificationToken == token);
            if (user == null)
                throw new ValidationException("Érvénytelen vagy lejárt token!");

            //A lejárt esetet szándékosan megkülönböztetjük: a token nagy entrópiájú titok,
            //aki birtokolja, az a levélből kapta, így nincs mit kiszivárogtatni. 
            //Cserébe a felhasználó megtudja, mit tegyen a "valami nem jó" helyett.
            //
            //A null lejárat NEM számít lejártnak: a mező bevezetése előtt kiküldött linkek így nem törnek el.
            //Ezekből a takarítás sem csinál semmit, mert nincs mihez mérnie.
            if (user.EmailVerificationTokenExpiresAt < DateTime.UtcNow)
            {
                _logger.LogInformation("Lejárt megerősítő token használata | UserId: {UserId}", user.Id);
                throw new ValidationException(
                    "A megerősítő link lejárt. Jelentkezz be, és kérj új linket!");
            }

            user.IsEmailVerified = true;
            user.EmailVerificationToken = null;
            user.EmailVerificationTokenExpiresAt = null;
            await _context.SaveChangesAsync();
        }

        public async Task ResendVerificationEmailAsync(string email)
        {
            //Enélkül a végpont email-bombázásra és a levélküldő kvóta kimerítésére használható,
            //utóbbi a jelszó-visszaállító leveleket is megbénítaná
            var ipAddress = GetIpAddress();
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"resend_verification:{ipAddress}:{email}", 3, TimeSpan.FromHours(1));
            if (isLimited)
            {
                _logger.LogWarning("Rate limit elérve verifikációs email újraküldésnél | EmailRef: {EmailRef}", EmailRef(email));
                throw new RateLimitException($"Túl sok kérés. Próbáld újra {retryAfter} másodperc múlva!");
            }
            
            var (isIpLimited, ipRetryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"resend_verification_ip:{ipAddress}", 15, TimeSpan.FromHours(1));
            if (isIpLimited)
            {
                _logger.LogWarning("IP szintű rate limit elérve verifikációs email újraküldésnél | IP: {IpAddress}", ipAddress);
                throw new RateLimitException($"Túl sok kérés. Próbáld újra {ipRetryAfter} másodperc múlva!");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                throw new NotFoundException("Felhasználó nem található!");
            if (user.IsEmailVerified)
                throw new ValidationException("Az email cím már van megerősítve!");

            var verificationToken = SecureTokenGenerator.Generate();
            user.EmailVerificationToken = verificationToken;
            user.EmailVerificationTokenExpiresAt = DateTime.UtcNow.Add(EmailVerificationTokenLifetime);
            await _context.SaveChangesAsync();

            await _emailService.SendEmailVerificationAsync(user.Email, user.DisplayName, verificationToken);
        }

        public async Task ForgotPasswordAsync(string email)
        {
            //A kulcs IP-t is tartalmaz: csak email alapján bárki kizárhatna bárkit a jelszó-visszaállításból
            var ipAddress = GetIpAddress();
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"forgot_password:{ipAddress}:{email}", 3, TimeSpan.FromHours(1));
            if (isLimited)
            {
                _logger.LogWarning("Rate limit elérve jelszó visszaállításnál | EmailRef: {EmailRef}", EmailRef(email));
                throw new RateLimitException($"Meghaladtad a maximális jelszó változtatási kisérletek számát!. Próbáld újra {retryAfter} másodperc múlva!");
            }

            //Tágabb, csak IP-alapú limit a sok címre szórt támadás ellen
            var (isIpLimited, ipRetryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"forgot_password_ip:{ipAddress}", 15, TimeSpan.FromHours(1));
            if (isIpLimited)
            {
                _logger.LogWarning("IP szintű rate limit elérve jelszó visszaállításnál | IP: {IpAddress}", ipAddress);
                throw new RateLimitException($"Túl sok kérés. Próbáld újra {ipRetryAfter} másodperc múlva!");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            //Biztonsági okokból ne jelezzük ha nem létezik a user
            if (user == null)
            {
                _logger.LogInformation("Jelszó visszaállítás nem létező email-re | EmailRef: {EmailRef}", EmailRef(email));
                return;
            }
            //Régi tokenek érvénytelenítése
            var oldTokens = await _context.PasswordResetTokens
                .Where(t => t.UserId == user.Id && !t.IsUsed)
                .ToListAsync();
            foreach (var oldToken in oldTokens)
                oldToken.IsUsed = true;

            var token = SecureTokenGenerator.Generate();
            var resetToken = new PasswordResetToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                IsUsed = false
            };

            await _context.PasswordResetTokens.AddAsync(resetToken);
            await _context.SaveChangesAsync();

            await _emailService.SendPasswordResetAsync(user.Email, user.DisplayName, token);

            _logger.LogInformation("Jelszó visszaállítási email elküldve | UserId: {UserId}", user.Id);
        }

        public async Task ResetPasswordAsync(string token, string newPassword)
        {
            //A korlát a lekérdezés ELŐTT fut - lásd a VerifyEmailAsync megjegyzését.
            var ipAddress = GetIpAddress();
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"reset_password_ip:{ipAddress}", ResetPasswordIpAttemptsPerWindow, TimeSpan.FromHours(1));

            if (isLimited)
                throw new RateLimitException(
                    $"Túl sok jelszó-visszaállítási kísérlet! Próbáld újra {retryAfter} másodperc múlva!");

            var resetToken = await _context.PasswordResetTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == token && !t.IsUsed);

            if (resetToken == null)
            {
                _logger.LogWarning("Érvénytelen jelszó visszaállítási token használata");
                throw new ValidationException("Érvénytelen vagy lejárt token!");
            }
                

            if (resetToken.ExpiresAt < DateTime.UtcNow)
            {
                _logger.LogWarning("Lejárt jelszó visszaállítási token használata | UserId: {UserId}", resetToken.UserId);
                resetToken.IsUsed = true;
                await _context.SaveChangesAsync();
                throw new ValidationException("A token lejárt!");
            }

            resetToken.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, BcryptWorkFactor);
            resetToken.IsUsed = true;
            await _context.SaveChangesAsync();

            //A visszaállítás gyakran épp fiókátvétel utáni történhet - a támadó
            //munkamenetét revoke-oljuk
            var revokedCount = await RevokeAllRefreshTokensAsync(resetToken.UserId);

            _logger.LogInformation(
                "Jelszó sikeresen visszaállítva | UserId: {UserId} | Visszavont refresh tokenek: {RevokedCount}",
                resetToken.UserId, revokedCount);
        }
    }
}
