using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

namespace ProjectManager.API.Middleware
{
    /// <summary>
    /// A kliens valódi IP-címe a kliens => Cloudflare => Traefik => API úton. Enélkül az API
    /// mindig a Traefik címét látja, és az IP-alapú korlátok minden felhasználóra együtt számolnak.
    /// <list type="number">
    /// <item>Az <c>X-Forwarded-For</c> jobb szélső eleme (ezt a Traefik írja) akkor számít, ha
    /// a közvetlen küldő belső cím. A Traefik címe nem rögzített, ezért a teljes belső
    /// tartomány megbízható; ott csak a saját konténereink vannak.</item>
    /// <item>A <c>CF-Connecting-IP</c> akkor számít, ha az így kapott cím Cloudflare-edge.
    /// Ha nem az, a fejlécet figyelmen kívül hagyjuk, így a Cloudflare megkerülésével nem
    /// lehet hamis címet beírni.</item>
    /// </list>
    /// </summary>
    public static class ClientIpResolution
    {
        /// <summary>A visszacsatolás és a magáncímtartományok (RFC 1918, RFC 4193).</summary>
        public static readonly IReadOnlyList<System.Net.IPNetwork> TrustedProxyNetworks =
        [
            System.Net.IPNetwork.Parse("127.0.0.0/8"),
            System.Net.IPNetwork.Parse("::1/128"),
            System.Net.IPNetwork.Parse("10.0.0.0/8"),
            System.Net.IPNetwork.Parse("172.16.0.0/12"),
            System.Net.IPNetwork.Parse("192.168.0.0/16"),
            System.Net.IPNetwork.Parse("fc00::/7"),
        ];

        /// <summary>
        /// Forrás: https://www.cloudflare.com/ips-v4 és /ips-v6 (letöltve: 2026-12-18).
        /// A frissítés menete az OPERATIONS.md-ben van.
        /// </summary>
        public static readonly IReadOnlyList<System.Net.IPNetwork> CloudflareNetworks =
        [
            System.Net.IPNetwork.Parse("173.245.48.0/20"),
            System.Net.IPNetwork.Parse("103.21.244.0/22"),
            System.Net.IPNetwork.Parse("103.22.200.0/22"),
            System.Net.IPNetwork.Parse("103.31.4.0/22"),
            System.Net.IPNetwork.Parse("141.101.64.0/18"),
            System.Net.IPNetwork.Parse("108.162.192.0/18"),
            System.Net.IPNetwork.Parse("190.93.240.0/20"),
            System.Net.IPNetwork.Parse("188.114.96.0/20"),
            System.Net.IPNetwork.Parse("197.234.240.0/22"),
            System.Net.IPNetwork.Parse("198.41.128.0/17"),
            System.Net.IPNetwork.Parse("162.158.0.0/15"),
            System.Net.IPNetwork.Parse("104.16.0.0/13"),
            System.Net.IPNetwork.Parse("104.24.0.0/14"),
            System.Net.IPNetwork.Parse("172.64.0.0/13"),
            System.Net.IPNetwork.Parse("131.0.72.0/22"),
            System.Net.IPNetwork.Parse("2400:cb00::/32"),
            System.Net.IPNetwork.Parse("2606:4700::/32"),
            System.Net.IPNetwork.Parse("2803:f800::/32"),
            System.Net.IPNetwork.Parse("2405:b500::/32"),
            System.Net.IPNetwork.Parse("2405:8100::/32"),
            System.Net.IPNetwork.Parse("2a06:98c0::/29"),
            System.Net.IPNetwork.Parse("2c0f:f248::/32"),
        ];

        public static void ConfigureForwardedHeaders(ForwardedHeadersOptions options)
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;

            //Csak a Traefik által hozzáfűzött, jobb szélső elem számít.
            options.ForwardLimit = 1;

            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var network in TrustedProxyNetworks)
                options.KnownIPNetworks.Add(network);
        }

        //Az IPv6-ba képzett IPv4-címet (::ffff:a.b.c.d) a .NET 10 Contains is illeszti.
        public static bool IsCloudflare(IPAddress address) =>
            CloudflareNetworks.Any(n => n.Contains(address));
    }

    /// <summary>
    /// A <c>CF-Connecting-IP</c> átvétele Cloudflare-edge küldő esetén.
    /// A <see cref="ForwardedHeadersMiddleware"/> után kell futnia.
    /// </summary>
    public class CloudflareClientIpMiddleware
    {
        public const string HeaderName = "CF-Connecting-IP";

        private readonly RequestDelegate _next;

        public CloudflareClientIpMiddleware(RequestDelegate next) => _next = next;

        public Task InvokeAsync(HttpContext context)
        {
            var peer = context.Connection.RemoteIpAddress;

            if (peer != null
                && ClientIpResolution.IsCloudflare(peer)
                && IPAddress.TryParse(context.Request.Headers[HeaderName].ToString(), out var client))
            {
                context.Connection.RemoteIpAddress = client;
            }

            return _next(context);
        }
    }
}
