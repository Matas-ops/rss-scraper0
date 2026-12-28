namespace BnsNewsRss.Middleware;

/// <summary>
///     Logs an error when a path that was not mapped at startup returns anything but 404: nothing but the mapped
///     paths is supposed to answer. The 404s themselves are already warnings in the Cloud Run request log.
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
        if (!isMapped && statusCode != StatusCodes.Status404NotFound)
            _logger.LogError("Unmapped path answered: {Method} {Path} from {Ip} returned {StatusCode}.",
                context.Request.Method, context.Request.Path.ToUriComponent(), context.Connection.RemoteIpAddress,
                statusCode);
    }
}
