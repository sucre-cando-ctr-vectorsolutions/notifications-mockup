namespace Api.Middleware;

/// <summary>
/// Validates the x-vtp-principal header against GRAPHQL_API_KEY env var.
/// Applies to all requests except the GraphQL schema introspection health path.
/// </summary>
public class ApiKeyMiddleware
{
    private const string HeaderName = "x-vtp-principal";
    private readonly RequestDelegate _next;
    private readonly string _apiKey;

    public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _apiKey = configuration["GRAPHQL_API_KEY"]
            ?? throw new InvalidOperationException(
                "GRAPHQL_API_KEY is not configured. Set it in .env or environment variables.");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip auth for liveness / readiness probes
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/healthz", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var key)
            || key.ToString() != _apiKey)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                """{"error":"Unauthorized","detail":"Missing or invalid x-vtp-principal header"}""");
            return;
        }

        await _next(context);
    }
}
