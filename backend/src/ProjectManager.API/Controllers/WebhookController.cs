using Microsoft.AspNetCore.Mvc;
using ProjectManager.API.Common.Constants;
using ProjectManager.API.Services.EncryptionService;
using ProjectManager.API.Services.GitWebhookService;
using ProjectManager.API.Services.GitWebhookService.Payloads;
using ProjectManager.API.Services.IntegrationService;
using ProjectManager.API.Services.RateLimit;
using System.Text.Json;

namespace ProjectManager.API.Controllers
{
    [ApiController]
    [Route("api/git/webhook")]
    public class WebhookController : ControllerBase
    {
        //A payload teljes egészében memóriába kerül (a string UTF-16, tehát a bájtméret
        //kétszerese), majd az EnableBuffering miatt még egyszer pufferelődik - korlát nélkül
        //ez memórianyomás mindkét replikán.
        //
        //A korlát a HITELESÍTÉS ELŐTT érvényesül: a sorrend kérésszám-korlát → törzs
        //beolvasása → az integráció megkeresése. A kérésszám-korlát emellett a kérésben
        //kapott webhook tokenre kulcsol, tehát más tokennel külön vödröt kap a hívó - vagyis
        //ez a méretkorlát az egyetlen határ az azonosítás előtti memóriafoglalásra.
        //
        //Az 5 MB a legnagyobb realisztikus push payloadhoz van szabva: a GitHub legfeljebb
        //2048 commitot küld, commitonként 400-700 bájttal, tehát a valós csúcs 1-3 MB.
        //
        //Maradékkockázat: a GitHub 25 MB-ig kézbesít, tehát 5 MB felett a push NEM
        //feldolgozható, és nyilvántartási sor sem keletkezik róla (a payload nem is kerül
        //értelmezésre). Ha a szolgáltatói 25 MB-ot teljes egészében el kell fogadni, ez az
        //érték emelhető - de akkor a magasabb memóriaigényt is vállalni kell.
        private const int MaxPayloadBytes = 5_000_000;

        private readonly IGitWebhookService _gitWebhookService;
        private readonly IIntegrationService _integrationService;
        private readonly IEncryptionService _encryptionService;
        private readonly IRateLimitService _rateLimitService;
        private readonly IEnumerable<IGitPayloadParser> _payloadParsers;
        private readonly ILogger<WebhookController> _logger;

        public WebhookController(
            IGitWebhookService gitWebhookService,
            IIntegrationService integrationService,
            IEncryptionService encryptionService,
            IRateLimitService rateLimitService,
            IEnumerable<IGitPayloadParser> payloadParsers,
            ILogger<WebhookController> logger)
        {
            _gitWebhookService = gitWebhookService;
            _integrationService = integrationService;
            _encryptionService = encryptionService;
            _rateLimitService = rateLimitService;
            _payloadParsers = payloadParsers;
            _logger = logger;
        }

        [HttpPost("{webhookToken}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        [RequestSizeLimit(MaxPayloadBytes)]
        public async Task<IActionResult> HandleWebhookAsync(string webhookToken)
        {
            //Ez publikus végpont: a rate limit az integráció-lekérdezés ELŐTT fut,
            //különben hitelesítés nélkül terhelhető az adatbázis
            var (isLimited, retryAfter) = await _rateLimitService
                .IsRateLimitedAsync($"webhook:{webhookToken}", 60, TimeSpan.FromMinutes(1));
            if (isLimited)
            {
                _logger.LogWarning("Rate limit elérve webhook végponton");
                Response.Headers.RetryAfter = retryAfter.ToString();
                return StatusCode(StatusCodes.Status429TooManyRequests, "Túl sok kérés!");
            }

            // Request body újraolvasásának engedélyezése
            Request.EnableBuffering();

            //Payload kiolvasása
            using var reader = new StreamReader(Request.Body, leaveOpen: true);
            var payload = await reader.ReadToEndAsync();
            Request.Body.Position = 0;

            //Token alapján integráció keresése.
            //Maga a token nem kerül a naplóba: hitelesítő adat.
            var integration = await _integrationService.GetByWebhookTokenAsync(webhookToken);

            if (integration == null)
            {
                _logger.LogWarning("Webhook ismeretlen tokennel - nincs ilyen integráció");
                return Unauthorized("Érvénytelen webhook token!");
            }

            if (!integration.IsEnabled)
            {
                _logger.LogWarning(
                    "Webhook letiltott integrációhoz | IntegrationId: {IntegrationId} | ProjectId: {ProjectId}",
                    integration.Id, integration.ProjectId);
                return Unauthorized("Érvénytelen webhook token!");
            }

            //Provider alapján validáció
            if (integration.Provider == GitProviders.GitHub)
            {
                var signature = Request.Headers["X-Hub-Signature-256"].ToString();
                if (string.IsNullOrEmpty(signature))
                    return Unauthorized("Hiányzó GitHub signature!");

                var decryptedSecret = _encryptionService.Decrypt(integration.WebhookSecret);
                if (!_gitWebhookService.ValidateGitHubSignature(payload, signature, decryptedSecret))
                    return Unauthorized("Érvénytelen GitHub signature!");
            }
            else if (integration.Provider == GitProviders.GitLab)
            {
                var token = Request.Headers["X-Gitlab-Token"].ToString();
                if (string.IsNullOrEmpty(token))
                    return Unauthorized("Hiányzó GitLab token!");

                var decryptedSecret = _encryptionService.Decrypt(integration.WebhookSecret);
                if (!_gitWebhookService.ValidateGitLabSignature(token, decryptedSecret))
                    return Unauthorized("Érvénytelen GitLab token!");
            }
            else
            {
                //Fail-closed: ismeretlen provider esetén NE fusson le a feldolgozás
                //aláírás-ellenőrzés nélkül
                _logger.LogWarning("Ismeretlen provider a webhook végponton | Provider: {Provider} | IntegrationId: {IntegrationId}",
                    integration.Provider, integration.Id);
                return Unauthorized("Ismeretlen provider!");
            }

            //A payload értelmezése innentől a szolgáltató parserének a dolga:
            //Ez az egyetlen hely, ahol a provider neve kódra fordul.
            //Az aláírás-ellenőrzés fentebb azért marad külön, mert az nem a payload alakjáról szól,
            //hanem arról, hogy melyik FEJLÉCBEN érkezik a hitelesítő adat és egy biztonsági ág átrendezése külön döntés.
            var parser = _payloadParsers.FirstOrDefault(p => p.Provider == integration.Provider);
            if (parser == null)
            {
                _logger.LogError("Nincs payload parser a providerhez | Provider: {Provider} | IntegrationId: {IntegrationId}",
                    integration.Provider, integration.Id);
                return Unauthorized("Ismeretlen provider!");
            }

            JsonElement payloadJson;
            try
            {
                payloadJson = JsonDocument.Parse(payload).RootElement;
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Hibás JSON a webhook payloadban | IntegrationId: {IntegrationId}", integration.Id);
                return BadRequest("Érvénytelen JSON payload!");
            }

            var eventHeader = Request.Headers[parser.EventHeaderName].ToString();

            switch (parser.ResolveEventKind(eventHeader))
            {
                case WebhookEventKind.Ping:
                    await _integrationService.VerifyIntegrationAsync(integration.Id);
                    return Ok("pong");

                case WebhookEventKind.Push:
                    if (!parser.TryParsePush(payloadJson, out var pushEvent))
                        return IgnoreEvent(integration.Id, parser.Provider, eventHeader);

                    if (pushEvent.SkippedCommitCount > 0)
                    {
                        //Néma adatvesztés lenne: a push feldolgozottnak látszik, miközben commitok maradtak ki belőle
                        _logger.LogWarning(
                            "Értelmezhetetlen commitok a push payloadban | Kihagyva: {SkippedCount} | IntegrationId: {IntegrationId}",
                            pushEvent.SkippedCommitCount, integration.Id);
                    }

                    await _gitWebhookService.ProcessPushEventAsync(
                        integration.ProjectId, integration.Id, integration.Provider, pushEvent);
                    break;

                case WebhookEventKind.PullRequest:
                    if (!parser.TryParsePullRequest(payloadJson, out var prEvent))
                        return IgnoreEvent(integration.Id, parser.Provider, eventHeader);

                    await _gitWebhookService.ProcessPullRequestEventAsync(
                        integration.ProjectId, integration.Id, integration.Provider, prEvent);
                    break;

                default:
                    return IgnoreEvent(integration.Id, parser.Provider, eventHeader);
            }

            //Az első sikeresen feldolgozott esemény verifikálja az integrációt.
            if (!integration.IsVerified)
                await _integrationService.VerifyIntegrationAsync(integration.Id);

            return Ok("Webhook processed!");
        }

        /// <summary>
        /// Nem kezelt vagy értelmezhetetlen esemény. Amely szándékos 200 OK: 
        /// A szolgáltatók a hibakódokat megjegyzik, és ismétlődő hiba után maguktól kikapcsolják a webhookot.
        /// Egy általunk figyelmen kívül hagyott esemény pedig nem hiba.
        /// </summary>
        private IActionResult IgnoreEvent(Guid integrationId, string provider, string eventHeader)
        {
            _logger.LogInformation(
                "Webhook esemény feldolgozás nélkül átugorva | Provider: {Provider} | Event: {Event} | IntegrationId: {IntegrationId}",
                provider, eventHeader, integrationId);

            return Ok("Event ignored");
        }
    }
}