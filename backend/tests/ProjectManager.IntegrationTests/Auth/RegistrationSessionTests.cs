using Microsoft.EntityFrameworkCore;
using ProjectManager.API.DTOs.Auth;
using ProjectManager.API.Model;
using ProjectManager.IntegrationTests.Infrastructure;

namespace ProjectManager.IntegrationTests.Auth
{
    /// <summary>
    /// A regisztrációkor kiadott első munkamenet.
    ///
    /// A regisztráció korábban beégetett 30 napos refresh tokent adott, miközben a
    /// bejelentkezés és a megújítás a beállított élettartamot használta. Egy rövidebbre
    /// állított élettartam így éppen az új fiókokra nem érvényesült.
    /// </summary>
    public class RegistrationSessionTests(PostgresFixture fixture) : DatabaseTestBase(fixture)
    {
        [Fact]
        public async Task Register_IssuesARefreshTokenWithTheConfiguredLifetime()
        {
            const string version = "2026-01-01";

            await using (var arrange = CreateContext())
            {
                arrange.TermsVersions.Add(new TermsVersion
                {
                    Version = version,
                    EffectiveFrom = DateTime.UtcNow.AddDays(-1)
                });
                await arrange.SaveChangesAsync();
            }

            await using var context = CreateContext();
            var (sut, ctx) = ServiceFactory.CreateAuthService(context);

            var before = DateTime.UtcNow;
            await sut.RegisterAsync(new RegisterDto
            {
                Email = "uj@example.com",
                DisplayName = "Uj Felhasznalo",
                Password = "Teszt-Jelszo-123",
                AcceptedTerms = true,
                AcceptedTermsVersion = version
            }, ctx.IpAddress);

            await using var verify = CreateContext();
            var token = await verify.RefreshTokens.AsNoTracking()
                .SingleAsync(rt => rt.User.Email == "uj@example.com");

            //A ServiceFactory 10080 percet (7 napot) állít be
            var expected = before.AddMinutes(10080);
            Assert.InRange(token.ExpiresAt, expected.AddMinutes(-1), expected.AddMinutes(1));
        }
    }
}
