using System.Net;
using System.Net.Sockets;

namespace ScriptiumBackend.Utils.RateLimiting;

/// <summary>
/// Finds out who sent a request. In production visitors come through Cloudflare, which names them in
/// a header; our own services (the website's server and the Discord bot) connect directly.
/// </summary>
public static class ClientAddress
{
    private const string CloudflareHeader = "CF-Connecting-IP";

    private const int Ipv6NetworkBytes = 8;

    /// <summary>Source: https://www.cloudflare.com/ips</summary>
    private static readonly IPNetwork[] Cloudflare = Networks(
        "173.245.48.0/20", "103.21.244.0/22", "103.22.200.0/22", "103.31.4.0/22", "141.101.64.0/18",
        "108.162.192.0/18", "190.93.240.0/20", "188.114.96.0/20", "197.234.240.0/22", "198.41.128.0/17",
        "162.158.0.0/15", "104.16.0.0/13", "104.24.0.0/14", "172.64.0.0/13", "131.0.72.0/22",
        "2400:cb00::/32", "2606:4700::/32", "2803:f800::/32", "2405:b500::/32", "2405:8100::/32",
        "2a06:98c0::/29", "2c0f:f248::/32");

    private static readonly IPNetwork[] Internal = Networks(
        "127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "::1/128", "fc00::/7", "fe80::/10");

    /// <summary>
    /// The visitor's address, or null for our own services. The header counts only when Cloudflare or a
    /// proxy in our network sent it: anyone else could write a different address into it every time.
    /// </summary>
    public static string? Visitor(HttpContext context)
    {
        var peer = Unmapped(context.Connection.RemoteIpAddress);
        if (peer is null) return null;

        var isInternal = Contains(Internal, peer);
        if ((isInternal || Contains(Cloudflare, peer))
            && IPAddress.TryParse(context.Request.Headers[CloudflareHeader], out var visitor))
            return KeyOf(Unmapped(visitor)!);

        return isInternal ? null : KeyOf(peer);
    }

    /// <summary>One IPv6 subscriber owns a whole /64 network, so its addresses count as one.</summary>
    private static string KeyOf(IPAddress address) =>
        address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, Ipv6NetworkBytes))
            : address.ToString();

    private static IPAddress? Unmapped(IPAddress? address) =>
        address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;

    private static bool Contains(IPNetwork[] networks, IPAddress address) =>
        networks.Any(network => network.Contains(address));

    private static IPNetwork[] Networks(params string[] networks) => networks.Select(IPNetwork.Parse).ToArray();
}
