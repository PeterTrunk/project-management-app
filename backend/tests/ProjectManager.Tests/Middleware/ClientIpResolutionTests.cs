using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProjectManager.API.Middleware;
using System.Net;

namespace ProjectManager.Tests.Middleware
{
    /// <summary>
    /// A kliens IP visszaállítása a két proxy (Cloudflare → Traefik) mögött.
    ///
    /// A tesztek a VALÓDI <see cref="ForwardedHeadersMiddleware"/>-t futtatják a saját
    /// beállításunkkal, utána a Cloudflare-lépést - ugyanabban a sorrendben, mint a pipeline.
    /// Így a konfigurációt mérik, nem egy újraírt másolatát.
    ///
    /// A címek: 172.18.0.5 a Traefik konténere, 162.158.1.1 egy Cloudflare-edge,
    /// 203.0.113.x és 198.51.100.x dokumentációs (RFC 5737) "valódi" kliensek.
    /// </summary>
    public class ClientIpResolutionTests
    {
        private const string Traefik = "172.18.0.5";
        private const string CloudflareEdge = "162.158.1.1";
        private const string Client = "203.0.113.7";
        private const string DirectVisitor = "198.51.100.20";

        private static async Task<IPAddress?> ResolveAsync(string peer, string? forwardedFor = null, string? cfConnectingIp = null)
        {
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
            if (forwardedFor != null)
                context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            if (cfConnectingIp != null)
                context.Request.Headers[CloudflareClientIpMiddleware.HeaderName] = cfConnectingIp;

            var options = new ForwardedHeadersOptions();
            ClientIpResolution.ConfigureForwardedHeaders(options);

            IPAddress? seen = null;
            var cloudflare = new CloudflareClientIpMiddleware(ctx =>
            {
                seen = ctx.Connection.RemoteIpAddress;
                return Task.CompletedTask;
            });
            var forwarded = new ForwardedHeadersMiddleware(
                cloudflare.InvokeAsync, NullLoggerFactory.Instance, Options.Create(options));

            await forwarded.Invoke(context);
            return seen;
        }

        [Fact]
        public async Task FullChain_TraefikThenCloudflare_ResolvesTheClient()
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: CloudflareEdge, cfConnectingIp: Client);

            Assert.Equal(IPAddress.Parse(Client), ip);
        }

        [Fact]
        public async Task WithoutForwardedHeaders_TheProxyAddressStays()
        {
            var ip = await ResolveAsync(Traefik);

            Assert.Equal(IPAddress.Parse(Traefik), ip);
        }

        //Aki a Cloudflare-t megkerülve közvetlenül a szerverre csatlakozik: a Traefik az ő
        //valódi címét fűzi a fejléchez, és ennél nem írhat be mást.
        [Fact]
        public async Task BypassingCloudflare_TheVisitorAppearsWithItsRealAddress()
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: DirectVisitor);

            Assert.Equal(IPAddress.Parse(DirectVisitor), ip);
        }

        [Fact]
        public async Task BypassingCloudflare_ASpoofedCfHeaderIsIgnored()
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: DirectVisitor, cfConnectingIp: Client);

            Assert.Equal(IPAddress.Parse(DirectVisitor), ip);
        }

        //A bal oldali elemeket bárki beírhatja a saját kérésébe; csak a Traefik által
        //hozzáfűzött, jobb szélső elem megbízható.
        [Fact]
        public async Task OnlyTheRightmostForwardedEntryCounts()
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: $"{Client}, {DirectVisitor}");

            Assert.Equal(IPAddress.Parse(DirectVisitor), ip);
        }

        //Ha a jobb szélső elem maga is belső cím, az sem nyitja meg a tőle balra lévőt:
        //egyetlen proxy-ugrást dolgozunk fel (ForwardLimit = 1), a többi elem hamisítható.
        [Fact]
        public async Task ARightmostInternalEntry_DoesNotUnlockTheNextOne()
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: $"{Client}, 10.0.0.9");

            Assert.Equal(IPAddress.Parse("10.0.0.9"), ip);
        }

        //Nem belső küldő fejléce nem számít: csak a saját proxynk írhatja át a címet.
        [Fact]
        public async Task UntrustedPeer_ForwardedHeaderIsIgnored()
        {
            var ip = await ResolveAsync(DirectVisitor, forwardedFor: Client);

            Assert.Equal(IPAddress.Parse(DirectVisitor), ip);
        }

        [Fact]
        public async Task UntrustedPeer_CfHeaderIsIgnored()
        {
            var ip = await ResolveAsync(DirectVisitor, cfConnectingIp: Client);

            Assert.Equal(IPAddress.Parse(DirectVisitor), ip);
        }

        [Theory]
        [InlineData("not-an-ip")]
        [InlineData("")]
        [InlineData("203.0.113.7, 203.0.113.8")]
        public async Task InvalidCfHeader_TheEdgeAddressStays(string header)
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: CloudflareEdge, cfConnectingIp: header);

            Assert.Equal(IPAddress.Parse(CloudflareEdge), ip);
        }

        //A kétvermes Kestrel az IPv4 küldőt ::ffff: alakban adhatja.
        [Fact]
        public async Task Ipv4MappedProxyAddress_IsStillTrusted()
        {
            var ip = await ResolveAsync("::ffff:" + Traefik, forwardedFor: CloudflareEdge, cfConnectingIp: Client);

            Assert.Equal(IPAddress.Parse(Client), ip);
        }

        [Fact]
        public async Task Ipv6CloudflareEdge_IsRecognised()
        {
            var ip = await ResolveAsync(Traefik, forwardedFor: "2606:4700::1", cfConnectingIp: Client);

            Assert.Equal(IPAddress.Parse(Client), ip);
        }

        [Theory]
        [InlineData("162.158.1.1", true)]
        [InlineData("::ffff:162.158.1.1", true)]
        [InlineData("2a06:98c0::1", true)]
        [InlineData("172.18.0.5", false)]
        [InlineData("198.51.100.20", false)]
        public void IsCloudflare_MatchesThePublishedRanges(string address, bool expected)
        {
            Assert.Equal(expected, ClientIpResolution.IsCloudflare(IPAddress.Parse(address)));
        }

        //A lista a Cloudflare közzétett tartományainak másolata. Ha ez a szám változik,
        //a forrással (https://www.cloudflare.com/ips-v4, /ips-v6) kell egyeztetni.
        [Fact]
        public void CloudflareRangeCount_MatchesThePublishedList()
        {
            Assert.Equal(22, ClientIpResolution.CloudflareNetworks.Count);
        }
    }
}
