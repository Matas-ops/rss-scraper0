namespace BnsNewsRss.Middleware;

/// <summary>
///     Logs every 404 as a warning, and any other response for a path that was not mapped at startup as an error:
///     nothing but the mapped paths is supposed to answer.
/// </summary>
public class ResponseLoggingMiddleware
{
    private readonly ILogger<ResponseLoggingMiddleware> _logger;
    private readonly RequestDelegate _next;
    private readonly PathString _staticFilesPath;

    public ResponseLoggingMiddleware(RequestDelegate next, ILogger<ResponseLoggingMiddleware> logger,
        PathString staticFilesPath)
    {
        _next = next;
        _logger = logger;
        _staticFilesPath = staticFilesPath;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Set by routing for all mapped paths, also when the method does not match (405).
        var isMapped = context.GetEndpoint() is not null || context.Request.Path.StartsWithSegments(_staticFilesPath);

        await _next(context);

        var statusCode = context.Response.StatusCode;
        if (statusCode == StatusCodes.Status404NotFound)
            _logger.LogWarning("{Method} {Path} from {Ip} returned 404.",
                context.Request.Method, context.Request.Path.ToUriComponent(), context.Connection.RemoteIpAddress);
        else if (!isMapped)
            _logger.LogError("Unmapped path answered: {Method} {Path} from {Ip} returned {StatusCode}.",
                context.Request.Method, context.Request.Path.ToUriComponent(), context.Connection.RemoteIpAddress,
                statusCode);
    }
}
