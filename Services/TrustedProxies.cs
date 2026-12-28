using System.Net;
using BnsNewsRss.Constants;

namespace BnsNewsRss.Services;

/// <summary>
///     Addresses that belong to the hosting infrastructure rather than to visitors. Their X-Forwarded-For header is
///     believed, and they are never banned: a ban on the reverse proxy would block everyone behind it.
/// </summary>
public class TrustedProxies
{
    /// <summary>Loopback, private, carrier-grade NAT and link-local ranges: not reachable from the internet.</summary>
    private static readonly string[] InternalNetworks =
    [
        "127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "100.64.0.0/10", "169.254.0.0/16",
        "::1/128", "fc00::/7", "fe80::/10"
    ];

    public TrustedProxies(ILogger<TrustedProxies> logger)
    {
        var networks = InternalNetworks.Select(n => IPNetwork.Parse(n)).ToList();

        var configured = Environment.GetEnvironmentVariable(Configuration.TrustedProxiesVariable) ?? "";
        foreach (var entry in configured.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (IPNetwork.TryParse(entry, out var network))
                networks.Add(network);
            else if (IPAddress.TryParse(entry, out var address))
                networks.Add(new IPNetwork(address, address.GetAddressBytes().Length * 8));
            else
                logger.LogWarning("{Variable}: \"{Entry}\" is not an IP address or CIDR range and is ignored.",
                    Configuration.TrustedProxiesVariable, entry);
        }

        Networks = networks;
    }

    public IReadOnlyList<IPNetwork> Networks { get; }

    public bool Contains(IPAddress address) => Networks.Any(n => n.Contains(address));
}
