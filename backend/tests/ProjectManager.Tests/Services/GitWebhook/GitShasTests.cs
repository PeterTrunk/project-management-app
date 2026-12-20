using ProjectManager.API.Services.GitWebhookService.Payloads;

namespace ProjectManager.Tests.Services.GitWebhook
{
    /// <summary>
    /// A csupa nulla azonosító: új ág első pushánál a "before" mezőben érkezik, és nem
    /// létező commit. SHA-256-os tárháznál 64 karakter, ezért nem a hossz dönt.
    /// </summary>
    public class GitShasTests
    {
        [Theory]
        [InlineData("0000000000000000000000000000000000000000", true)]
        [InlineData("0000000000000000000000000000000000000000000000000000000000000000", true)]
        [InlineData("03668b5dfdf98e017979ae0922d3cdff4b22e150", false)]
        [InlineData("0000000000000000000000000000000000000001", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void IsNull_RecognisesOnlyTheAllZeroId(string? sha, bool expected)
        {
            Assert.Equal(expected, GitShas.IsNull(sha));
        }
    }
}
