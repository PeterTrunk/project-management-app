namespace ProjectManager.API.Services.GitWebhookService.Payloads
{
    /// <summary>
    /// Commit-azonosítókkal kapcsolatos szabályok, mindkét szolgáltatóra.
    /// </summary>
    public static class GitShas
    {
        /// <summary>
        /// A csupa nulla azonosító. A GitLab és a GitHub ezt küldi a push "before" mezőjében, ha
        /// a push egy új ágat hozott létre (és az "after" mezőben, ha ágat törölt). Ez nem
        /// létező commit: a compare végpont nem tud mit kezdeni vele.
        /// </summary>
        public static bool IsNull(string? sha) =>
            !string.IsNullOrEmpty(sha) && sha.All(c => c == '0');
    }
}
