namespace BnsNewsRss.Constants;

public static class Configuration
{
    public const string HostUrl = "https://rss.geras.page";
    public const int FetchIntervalHours = 2;

    /// <summary>WordPress (RSS Category Importer plugin) endpoint that is told to import the refreshed feeds.</summary>
    public const string WordPressImportUrl = "https://ziniu.lt/wp-json/rss-importer/v1/import";

    /// <summary>Environment variable holding the plugin's webhook token (from .env locally, defined in production).</summary>
    public const string WordPressImportTokenVariable = "RSS_IMPORTER_TOKEN";

    /// <summary>Optional environment variable overriding <see cref="WordPressImportUrl" /> (e.g. for a staging site).</summary>
    public const string WordPressImportUrlVariable = "RSS_IMPORTER_URL";

    /// <summary>A client may send this many requests per <see cref="RateLimitWindow" />; one more gets its IP banned.</summary>
    public const int RateLimitMaxRequests = 15;

    public static readonly TimeSpan RateLimitWindow = TimeSpan.FromSeconds(30);

    /// <summary>First ban. Every further ban of the same IP is twice as long, up to <see cref="MaxBanDuration" />.</summary>
    public static readonly TimeSpan FirstBanDuration = TimeSpan.FromHours(6);

    public static readonly TimeSpan MaxBanDuration = TimeSpan.FromHours(48);

    /// <summary>An IP that behaves for this long after its last ban ended starts again at the first ban.</summary>
    public static readonly TimeSpan BanHistoryRetention = TimeSpan.FromDays(7);

    /// <summary>
    ///     Optional environment variable: comma separated IPs / CIDR ranges of reverse proxies with a public address
    ///     (e.g. a CDN). Proxies in private networks are trusted without it.
    /// </summary>
    public const string TrustedProxiesVariable = "TRUSTED_PROXIES";
}