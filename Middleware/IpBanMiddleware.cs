using System.Globalization;
using BnsNewsRss.Services;

namespace BnsNewsRss.Middleware;

/// <summary>Answers requests of banned clients with 429 before anything else handles them.</summary>
public class IpBanMiddleware
{
    private readonly IpBanService _bans;
    private readonly RequestDelegate _next;

    public IpBanMiddleware(RequestDelegate next, IpBanService bans)
    {
        _next = next;
        _bans = bans;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (context.Connection.RemoteIpAddress is not { } address || _bans.RegisterRequest(address) is not { } remaining)
            return _next(context);

        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter =
            Math.Ceiling(remaining.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        return Task.CompletedTask;
    }
}
