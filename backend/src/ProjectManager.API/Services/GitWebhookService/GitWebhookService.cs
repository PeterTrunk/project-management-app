using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ProjectManager.API.Common.Constants;
using ProjectManager.API.Data;
using ProjectManager.API.Hubs;
using ProjectManager.API.Model;
using ProjectManager.API.Services.ActivityService;
using ProjectManager.API.Services.GitBackfillService;
using ProjectManager.API.Services.GitWebhookService.Payloads;
using System.Security.Cryptography;
using System.Text;

namespace ProjectManager.API.Services.GitWebhookService
{
    public class GitWebhookService : IGitWebhookService
    {
        //A rövidített sha hossza az activity szövegében. A git maga is 7 karakterrel kezdi.
        private const int ShortShaLength = 7;

        //Ennyi karakter kerül a commit üzenetéből az activity szövegébe
        private const int MessagePreviewLength = 50;

        private readonly AppDbContext _context;
        private readonly IHubContext<ProjectHub> _hubContext;
        private readonly IActivityService _activityService;
        private readonly IBackfillQueue _backfillQueue;
        private readonly ILogger<GitWebhookService> _logger;

        public GitWebhookService(
            AppDbContext context,
            IHubContext<ProjectHub> hubContext,
            IActivityService activityService,
            IBackfillQueue backfillQueue,
            ILogger<GitWebhookService> logger)
        {
            _context = context;
            _hubContext = hubContext;
            _activityService = activityService;
            _backfillQueue = backfillQueue;
            _logger = logger;
        }

        public async Task ProcessPullRequestEventAsync(
            Guid projectId, Guid integrationId, string provider, GitPullRequestEvent prEvent)
        {
            //Egy PR több taskhoz is illeszkedhet, tehát TÖBB sora lehet. Korábban a keresés
            //FirstOrDefault volt, így merge után csak az első sor kapta meg az új állapotot -
            //a többi task alatt "open" maradt a jelölés.
            var existingLinks = await _context.PrLinks
                .Where(pl => pl.IntegrationId == integrationId && pl.PrNumber == prEvent.Number)
                .ToListAsync();

            var stateChanged = existingLinks.Any(link => link.State != prEvent.State);

            foreach (var link in existingLinks)
            {
                link.State = prEvent.State;
                link.MergedAt = prEvent.MergedAt;
                link.Title = prEvent.Title;
            }

            //Az illesztés a címre és is leírásra fut. 
            var tasks = await MatchTasksAsync(
                projectId, TaskKeyMatcher.CombineTitleAndBody(prEvent.Title, prEvent.Description));

            var alreadyLinkedTaskIds = existingLinks
                .Where(link => link.TaskId.HasValue)
                .Select(link => link.TaskId!.Value)
                .ToHashSet();

            //Újraillesztés: a szerkesztés ága korábban korán visszatért,
            //tehát aki utólag írta bele a kulcsot a PR címébe vagy leírásába,
            //annál az összekapcsolás sosem jött létre.

            //Ha ehhez a PR-hez tartozik kézzel beállított sor, az illesztés kimarad:
            //valaki már eldöntötte, hova tartozik igazából.
            //Enélkül egy szerkesztés vagy merge újra megtalálná az eredeti, hibás kulcsot, és a PR mindkét task alatt megjelenne.
            var isManuallyLinked = existingLinks.Any(link => link.IsManuallyLinked);

            var newLinks = new List<(ProjectTask Task, PrLink Link)>();
            if (!isManuallyLinked)
            {
                foreach (var task in tasks)
                {
                    if (alreadyLinkedTaskIds.Contains(task.Id)) continue;

                    var link = NewPrLink(task.Id, integrationId, prEvent);
                    _context.PrLinks.Add(link);
                    newLinks.Add((task, link));
                }
            }

            //A hozzárendeletlen helyőrző sor felesleges,
            //amint van valódi találat - különben a PR egyszerre látszana a "hozzárendeletlen" listában és a task alatt
            var placeholder = existingLinks.FirstOrDefault(link => link.TaskId == null);
            if (placeholder != null && newLinks.Count > 0)
            {
                _context.PrLinks.Remove(placeholder);
                existingLinks.Remove(placeholder);
            }

            PrLink? unmatchedLink = null;
            if (existingLinks.Count == 0 && tasks.Count == 0)
            {
                unmatchedLink = NewPrLink(null, integrationId, prEvent);
                _context.PrLinks.Add(unmatchedLink);
            }

            await _context.SaveChangesAsync();

            if (unmatchedLink != null)
            {
                await BroadcastAsync(projectId, "PrLinked", PrLinkedPayload(unmatchedLink, null));

                //A kiküldés a hozzárendeletlen sorra IS megy. Enélkül a git nézet
                //hozzárendeletlen listája csak oldalfrissítésre jelenítette meg az új PR-t:
                //nincs taskja, tehát a korábbi kód egyáltalán nem szólt róla a böngészőnek.
                await LogSystemActivityAsync(
                    projectId, "PullRequest", integrationId, "Unmatched",
                    $"Hozzárendeletlen PR érkezett: #{prEvent.Number} — {prEvent.Title} ({prEvent.AuthorName})");
            }

            foreach (var (task, link) in newLinks)
            {
                await BroadcastAsync(projectId, "PrLinked", PrLinkedPayload(link, task));
                await LogPrStateActivityAsync(projectId, provider, task, link);
            }

            //Állapotváltozás a MÁR meglévő sorokon.
            //Enélkül a mentés megtörténik, de a böngésző nem tud róla:
            //a felhasználó egy mergelt PR-t "open" jelöléssel lát egészen az oldal újratöltéséig,
            //és a tevékenységlistába sem kerül semmi.
            if (!stateChanged) return;

            foreach (var link in existingLinks)
            {
                //A task csak a hozzárendelt sorokhoz tartozik; hozzárendeletlennél null.
                var task = link.TaskId.HasValue
                    ? await _context.ProjectTasks.FirstOrDefaultAsync(t => t.Id == link.TaskId.Value)
                    : null;

                //A KIKÜLDÉS minden sorra megy, a hozzárendeletlenre is: a korábbi
                //`Where(link => link.TaskId.HasValue)` szűrő miatt egy hozzárendeletlen PR
                //mergelése nyomtalan volt, és a git nézet "open" jelöléssel mutatta tovább.
                await BroadcastAsync(projectId, "PrLinked", PrLinkedPayload(link, task));

                //Az AKTIVITÁS viszont taskot IGÉNYEL: a szövege a `TaskKey`-re hivatkozik,
                //tehát hozzárendeletlen sorra nem is lenne mit kiírni. Ezért nem a szűrő
                //elhagyása volt a javítás, hanem a ciklus kettéválasztása.
                if (task == null) continue;

                await LogPrStateActivityAsync(projectId, provider, task, link);
            }
        }

        public async Task ProcessPushEventAsync(
            Guid projectId, Guid integrationId, string provider, GitPushEvent pushEvent)
        {
            var newLinks = new List<(ProjectTask Task, CommitLink Link)>();

            //A létrejött sorra is szükség van, nem csak az activity szövegére: a kiküldés a
            //hivatkozás azonosítóját hordozza. A korábbi kód a `CreateCommitLink` visszatérési
            //értékét eldobta, ezért a hozzárendeletlen commitról nem is lehetett szólni.
            var unmatchedLinks = new List<(CommitLink Link, string ActivityText)>();

            foreach (var commit in pushEvent.Commits)
            {
                //Egy commit üzenete több task kulcsát is tartalmazhatja,
                //tehát TÖBB sora lehet - ugyanaz a szerkezet, mint a pull requesteknél
                var existingLinks = await _context.CommitLinks
                    .Where(cl => cl.IntegrationId == integrationId && cl.CommitSha == commit.Sha)
                    .ToListAsync();

                //Forcepush: az üzenet és az URL felülíródhat ugyanazon a sha-n
                foreach (var link in existingLinks)
                {
                    link.Message = commit.Message;
                    link.CommitUrl = commit.Url;
                }

                var tasks = await MatchTasksAsync(projectId, commit.Message);

                var alreadyLinkedTaskIds = existingLinks
                    .Where(link => link.TaskId.HasValue)
                    .Select(link => link.TaskId!.Value)
                    .ToHashSet();

                //Lásd a pull request ágát: kézzel beállított sor mellett nem illesztünk újra
                var isManuallyLinked = existingLinks.Any(link => link.IsManuallyLinked);
                var linkedNow = 0;

                if (!isManuallyLinked)
                {
                    foreach (var task in tasks)
                    {
                        if (alreadyLinkedTaskIds.Contains(task.Id)) continue;

                        newLinks.Add((task, CreateCommitLink(task.Id, integrationId, commit)));
                        linkedNow++;
                    }
                }

                //A hozzárendeletlen helyőrző sor felesleges, amint van valódi találat
                var placeholder = existingLinks.FirstOrDefault(link => link.TaskId == null);
                if (placeholder != null && linkedNow > 0)
                {
                    _context.CommitLinks.Remove(placeholder);
                    existingLinks.Remove(placeholder);
                }

                if (existingLinks.Count > 0 || tasks.Count > 0) continue;

                unmatchedLinks.Add((
                    CreateCommitLink(null, integrationId, commit),
                    $"{ShortSha(commit.Sha)} — {Preview(commit.Message)} ({commit.AuthorName})"));
            }

            await _context.SaveChangesAsync();

            foreach (var (link, activityText) in unmatchedLinks)
            {
                //Ugyanaz, mint a pull requesteknél: a hozzárendeletlen sorról is szólunk.
                await BroadcastAsync(projectId, "CommitLinked", CommitLinkedPayload(link, null));

                await LogSystemActivityAsync(
                    projectId, "Commit", integrationId, "Unmatched",
                    $"Hozzárendeletlen commit érkezett: {activityText}");
            }

            foreach (var (task, link) in newLinks)
            {
                await BroadcastAsync(projectId, "CommitLinked", CommitLinkedPayload(link, task));

                await LogSystemActivityAsync(
                    projectId, "Commit", task.Id, "Linked",
                    $"{provider} kapcsolta a {ShortSha(link.CommitSha)} commitot a {task.TaskKey} taskhoz: {Preview(link.Message)}");
                    //A szolgáltató neve a payloadból jön: korábban itt "GitHub" volt beégetve
            }

            //A végén, és külön mentéssel: a hiány nyilvántartásba vétele nem ronthatja el
            //a kapcsolatok mentését, amely addigra már megtörtént.
            await RecordTruncatedPushAsync(integrationId, pushEvent);
        }

        /// <summary>
        /// Ha a payload feltehetően nem a teljes pusht hozta, erről nyilvántartási sor készül.
        ///
        /// Enélkül a csonkolás NÉMA: a push feldolgozottnak látszik, miközben commitok maradtak
        /// ki belőle, és ha épp egy kimaradt commit üzenetében volt a task kulcsa, a kapcsolat
        /// soha nem jön létre. Ez rosszabb egy elvesztett valós idejű értesítésnél: azt a
        /// következő betöltés pótolja, ezt semmi.
        ///
        /// Itt még CSAK a feljegyzés történik meg. A pótlás külön kérésben indul, mert a
        /// szolgáltató API-jának megkérdezése a webhook válaszidejét kötné a szolgáltatóéhoz,
        /// a lassú webhookot pedig a GitHub és a GitLab is hibásnak jelöli, végül kikapcsolja.
        /// </summary>
        private async Task RecordTruncatedPushAsync(Guid integrationId, GitPushEvent pushEvent)
        {
            if (!pushEvent.CommitsPossiblyTruncated) return;

            var backfill = new CommitBackfill
            {
                Id = Guid.NewGuid(),
                IntegrationId = integrationId,
                Ref = pushEvent.Ref,
                BeforeSha = pushEvent.BeforeSha,
                AfterSha = pushEvent.AfterSha,
                BaseRef = ResolveBaseRef(pushEvent),
                ReportedCommitCount = pushEvent.ProviderReportedCommitCount,
                ReceivedCommitCount = pushEvent.ReceivedCommitCount,
                State = BackfillStates.Pending
            };

            try
            {
                //Újraküldés: ugyanarról a pushról ne keletkezzen második sor. A versenyhelyzetet
                //az egyedi index zárja ki, ez a kérdés csak a gyakori, nem versenyző esetre való.
                if (pushEvent.AfterSha != null)
                {
                    var alreadyRecorded = await _context.CommitBackfills.AnyAsync(b =>
                        b.IntegrationId == integrationId && b.AfterSha == pushEvent.AfterSha);

                    if (alreadyRecorded) return;
                }

                _context.CommitBackfills.Add(backfill);
                await _context.SaveChangesAsync();

                _logger.LogWarning(
                    "Hiányos push payload | Ígért: {Reported} | Érkezett: {Received} | Ref: {Ref} | IntegrationId: {IntegrationId} | BackfillId: {BackfillId}",
                    pushEvent.ProviderReportedCommitCount?.ToString() ?? "ismeretlen (a szolgáltató nem közli)",
                    pushEvent.ReceivedCommitCount, pushEvent.Ref, integrationId, backfill.Id);

                await QueueAutomaticBackfillAsync(integrationId, backfill.Id);
            }
            catch (DbUpdateException ex)
            {
                //A webhook ettől még sikeres: a kapcsolatok mentve vannak. A sor hiánya azt
                //jelenti, hogy a pótlás nem lesz felkínálva - ezért Error, nem Warning.
                _context.Entry(backfill).State = EntityState.Detached;

                _logger.LogError(ex,
                    "A hiányos push nyilvántartásba vétele nem sikerült | IntegrationId: {IntegrationId}",
                    integrationId);
            }
        }

        /// <summary>
        /// Új ág első pushánál az alapértelmezett ág, amelyhez képest a pótlás futhat.
        ///
        /// Enélkül az ilyen push hiánya nem volt pótolható: a "before" a csupa nulla azonosító,
        /// a compare végpont erre "nem található" választ ad, és a felület a tokent vagy a
        /// tárházat jelölte meg okként. Egy hosszabb helyi ág első pusha pedig épp az a helyzet,
        /// amikor a 20 commitos határ a legkönnyebben túllépődik.
        ///
        /// Ha maga az alapértelmezett ág jött létre, nincs mihez képest kérdezni: null.
        /// </summary>
        private static string? ResolveBaseRef(GitPushEvent pushEvent)
        {
            if (!GitShas.IsNull(pushEvent.BeforeSha)) return null;
            if (string.IsNullOrWhiteSpace(pushEvent.DefaultBranch)) return null;

            if (pushEvent.Ref == $"refs/heads/{pushEvent.DefaultBranch}") return null;

            return pushEvent.DefaultBranch;
        }

        /// <summary>
        /// Ha az integráción be van kapcsolva az automatikus pótlás, a nyilvántartási sor
        /// azonosítója várólistára kerül.
        ///
        /// Itt szándékosan CSAK a betétel történik: a lekérés a webhook válasza UTÁN, egy
        /// háttérfutásban indul. A szolgáltató így sosem lát lassú webhookot - a GitHub és a
        /// GitLab a lassan válaszoló webhookot hibásnak jelöli, és végül kikapcsolja.
        ///
        /// A kapcsoló állását a futás pillanatában újra megkérdezzük, tehát ez a lekérdezés
        /// nem döntés, csak szűrés: a kikapcsolt integráció sora ne is kerüljön a listára.
        /// </summary>
        private async Task QueueAutomaticBackfillAsync(Guid integrationId, Guid backfillId)
        {
            var autoEnabled = await _context.Integrations
                .Where(i => i.Id == integrationId)
                .Select(i => i.AutoBackfillEnabled)
                .FirstOrDefaultAsync();

            if (!autoEnabled) return;

            if (_backfillQueue.TryEnqueue(backfillId))
            {
                _logger.LogInformation(
                    "Automatikus commit pótlás várólistára került | IntegrationId: {IntegrationId} | BackfillId: {BackfillId}",
                    integrationId, backfillId);
                return;
            }

            //Tele a várólista. A sor Pending marad, tehát semmi nem veszett el: a felhasználó
            //a felületről elindíthatja. A torlódás viszont tünet, ezért figyelmeztetés.
            _logger.LogWarning(
                "Az automatikus pótlás várólistája tele van, a pótlás kézi indításra vár | BackfillId: {BackfillId}",
                backfillId);
        }

        public bool ValidateGitHubSignature(string payload, string signature, string secret)
        {
            var secretBytes = Encoding.UTF8.GetBytes(secret);
            var payloadBytes = Encoding.UTF8.GetBytes(payload);

            using var hmac = new HMACSHA256(secretBytes);
            var hash = hmac.ComputeHash(payloadBytes);
            var expectedSignature = "sha256=" + Convert.ToHexString(hash).ToLower();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedSignature),
                Encoding.UTF8.GetBytes(signature)
            );
        }

        public bool ValidateGitLabSignature(string token, string secret)
        {
            if (string.IsNullOrEmpty(secret)) return false;
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(token)
            );
        }

        private async Task<List<ProjectTask>> MatchTasksAsync(Guid projectId, string text)
        {
            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null) return [];

            var taskKeys = TaskKeyMatcher.ExtractTaskKeys(project.ProjKey, text);
            if (taskKeys.Count == 0) return [];

            return await _context.ProjectTasks
                .Where(t => t.ProjectId == projectId && taskKeys.Contains(t.TaskKey))
                .ToListAsync();
        }

        private static PrLink NewPrLink(Guid? taskId, Guid integrationId, GitPullRequestEvent prEvent) =>
            new()
            {
                Id = Guid.NewGuid(),
                TaskId = taskId,
                IntegrationId = integrationId,
                PrNumber = prEvent.Number,
                PrUrl = prEvent.Url,
                Title = prEvent.Title,
                State = prEvent.State,
                AuthorName = prEvent.AuthorName,
                CreatedAt = DateTime.UtcNow,
                MergedAt = prEvent.MergedAt
            };

        private CommitLink CreateCommitLink(Guid? taskId, Guid integrationId, GitCommitInfo commit)
        {
            var link = new CommitLink
            {
                Id = Guid.NewGuid(),
                TaskId = taskId,
                IntegrationId = integrationId,
                CommitSha = commit.Sha,
                CommitUrl = commit.Url,
                Message = commit.Message,
                AuthorName = commit.AuthorName,
                AuthorEmail = commit.AuthorEmail,
                CommittedAt = commit.CommittedAt
            };

            _context.CommitLinks.Add(link);
            return link;
        }

        /// <summary>
        /// A SignalR küldés sosem buktathatja el a webhook feldolgozását.
        /// </summary>
        private async Task BroadcastAsync(Guid projectId, string eventName, object payload)
        {
            try
            {
                await _hubContext.Clients
                    .Group($"project-{projectId}")
                    .SendAsync(eventName, payload);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SignalR broadcast hiba | Event: {Event} | ProjectId: {ProjectId}",
                    eventName, projectId);
            }
        }

        private async Task LogSystemActivityAsync(
            Guid projectId, string entityType, Guid entityId, string action, string description)
        {
            try
            {
                var activity = await _activityService.LogSystemActivityAsync(
                    projectId, entityType, entityId, action, description);

                await BroadcastAsync(projectId, "ActivityCreated", activity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Activity naplózási hiba | EntityType: {EntityType} | ProjectId: {ProjectId}",
                    entityType, projectId);
            }
        }

        private Task LogPrStateActivityAsync(Guid projectId, string provider, ProjectTask task, PrLink link)
        {
            var (action, actionText) = link.State switch
            {
                GitPrStates.Merged => ("Merged", "mergelte"),
                GitPrStates.Closed => ("Closed", "lezárta"),
                _ => ("Opened", "megnyitotta")
            };

            return LogSystemActivityAsync(
                projectId, "PullRequest", task.Id, action,
                $"{provider} {actionText} a #{link.PrNumber} PR-t a {task.TaskKey} taskhoz: {link.Title}");
                //A szolgáltató neve a payloadból jön: korábban itt "GitHub" volt beégetve,
                //tehát egy GitLab merge requestről is azt írta volna ki
        }

        /// <summary>
        /// A SignalR payload alakja azonos a válasz DTO-jával, + taskId.
        /// Korábban a két forrás: a webhook és a kézi összekapcsolás esetén különböztek.
        /// </summary>
        /// <remarks>
        /// A <c>taskId</c> a SOR sajátja, és <b>nullable</b>: a hozzárendeletlen hivatkozásnak
        /// nincs taskja. Korábban külön paraméter volt, ami két hibát is megengedett - a
        /// soréval nem egyező azonosítót, és azt, hogy a hozzárendeletlen sorról egyáltalán ne
        /// menjen ki esemény.
        /// </remarks>
        private static object PrLinkedPayload(PrLink link, ProjectTask? task) => new
        {
            taskId = link.TaskId,
            //A task kulcsa és címe a payload része, és NEM a kliens oldali feladatlistából
            //származtatjuk: a lista a lezárt sprintek feladatait nem tartalmazza, márpedig
            //a legtöbb hivatkozás épp a régebbi munkához tartozik. Enélkül a git nézetben a
            //kulcs-jelölő üresen maradna azoknál.
            taskKey = task?.TaskKey,
            taskTitle = task?.Title,
            id = link.Id,
            prNumber = link.PrNumber,
            prUrl = link.PrUrl,
            title = link.Title,
            state = link.State,
            authorName = link.AuthorName,
            createdAt = link.CreatedAt,
            mergedAt = link.MergedAt,
            //A kézi jelölő is kell: enélkül a felhasználó SAJÁT átrendelése után a jelölő
            //csak oldalfrissítésre jelent volna meg - pont akkor hiányozva, amikor keletkezik.
            isManuallyLinked = link.IsManuallyLinked
        };

        /// <inheritdoc cref="PrLinkedPayload"/>
        //Az AuthorEmail szándékosan nincs: harmadik személy adata, amire ma nem épül funkció
        private static object CommitLinkedPayload(CommitLink link, ProjectTask? task) => new
        {
            taskId = link.TaskId,
            taskKey = task?.TaskKey,
            taskTitle = task?.Title,
            id = link.Id,
            commitSha = link.CommitSha,
            commitUrl = link.CommitUrl,
            message = link.Message,
            authorName = link.AuthorName,
            committedAt = link.CommittedAt,
            isManuallyLinked = link.IsManuallyLinked
        };

        /// <summary>
        /// A sha eleje az activity szövegéhez. A hossz-ellenőrzés nem elméleti:
        /// egy csonka payloadból rövidebb azonosító is érkezhet, és a vágás akkor kivételt dobna.
        /// </summary>
        private static string ShortSha(string sha) =>
            sha.Length <= ShortShaLength ? sha : sha[..ShortShaLength];

        private static string Preview(string message) =>
            message.Length <= MessagePreviewLength ? message : message[..MessagePreviewLength];
    }
}
