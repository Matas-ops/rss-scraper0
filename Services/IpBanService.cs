using System.Net;
using System.Net.Sockets;
using BnsNewsRss.Constants;

namespace BnsNewsRss.Services;

/// <summary>
///     Counts requests per client IP and temporarily bans clients that send too many. Repeated offenders get longer
///     bans. Everything is kept in memory: a restart lifts all bans and forgets earlier ones.
/// </summary>
public class IpBanService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(1);

    private readonly Dictionary<IPAddress, Client> _clients = new();
    private readonly Lock _lock = new();
    private readonly ILogger<IpBanService> _logger;
    private readonly TimeProvider _time;
    private readonly TrustedProxies _trustedProxies;
    private DateTimeOffset _nextCleanup;

    public IpBanService(TimeProvider time, TrustedProxies trustedProxies, ILogger<IpBanService> logger)
    {
        _time = time;
        _trustedProxies = trustedProxies;
        _logger = logger;
    }

    /// <summary>Counts a request and bans the client when it is one too many.</summary>
    /// <returns>How long the client is still banned, or null when the request may proceed.</returns>
    public TimeSpan? RegisterRequest(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        lock (_lock)
        {
            var now = _time.GetUtcNow();
            RemoveStaleClients(now);

            var key = GetClientKey(address);
            if (!_clients.TryGetValue(key, out var client))
                _clients[key] = client = new Client();

            if (client.BannedUntil > now)
                return client.BannedUntil - now;

            if (client.BanCount > 0 && client.BannedUntil + Configuration.BanHistoryRetention <= now)
                client.BanCount = 0;

            while (client.Requests.TryPeek(out var oldest) && oldest <= now - Configuration.RateLimitWindow)
                client.Requests.Dequeue();
            client.Requests.Enqueue(now);

            if (client.Requests.Count <= Configuration.RateLimitMaxRequests)
                return null;

            client.Requests.Clear();

            if (_trustedProxies.Contains(address))
            {
                _logger.LogWarning(
                    "{Ip} exceeded {MaxRequests} requests per {WindowSeconds} seconds but is not banned: it is an internal or trusted proxy address. If these are visitors' requests, the proxy does not send X-Forwarded-For.",
                    address, Configuration.RateLimitMaxRequests, Configuration.RateLimitWindow.TotalSeconds);
                return null;
            }

            var duration = GetBanDuration(client.BanCount);
            client.BanCount++;
            client.BannedUntil = now + duration;

            _logger.LogError(
                "Banned IP {Ip} for {BanHours} hours, until {BannedUntil:yyyy-MM-dd HH:mm:ss} UTC (ban no. {BanCount}): more than {MaxRequests} requests in {WindowSeconds} seconds.",
                address, duration.TotalHours, client.BannedUntil, client.BanCount,
                Configuration.RateLimitMaxRequests, Configuration.RateLimitWindow.TotalSeconds);

            return duration;
        }
    }

    /// <summary>6, 12, 24, then always 48 hours.</summary>
    private static TimeSpan GetBanDuration(int previousBans)
    {
        var duration = Configuration.FirstBanDuration;
        for (var i = 0; i < previousBans && duration < Configuration.MaxBanDuration; i++)
            duration *= 2;

        return duration < Configuration.MaxBanDuration ? duration : Configuration.MaxBanDuration;
    }

    /// <summary>An IPv6 client usually owns a whole /64 and could switch address for every request.</summary>
    private static IPAddress GetClientKey(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address;

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes);
    }

    private void RemoveStaleClients(DateTimeOffset now)
    {
        if (now < _nextCleanup)
            return;

        _nextCleanup = now + CleanupInterval;

        foreach (var (key, client) in _clients)
        {
            var isIdle = client.Requests.All(r => r <= now - Configuration.RateLimitWindow);
            var isForgiven = client.BanCount == 0 || client.BannedUntil + Configuration.BanHistoryRetention <= now;
            if (isIdle && isForgiven)
                _clients.Remove(key);
        }
    }

    private class Client
    {
        public Queue<DateTimeOffset> Requests { get; } = new();
        public DateTimeOffset BannedUntil { get; set; }
        public int BanCount { get; set; }
    }
}
