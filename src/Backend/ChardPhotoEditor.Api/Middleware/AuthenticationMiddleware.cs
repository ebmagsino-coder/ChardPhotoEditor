using ChardPhotoEditor.Core.Services;

namespace ChardPhotoEditor.Api.Middleware;

/// <summary>
/// Custom authentication middleware: validates the session token from the Authorization header
/// on every request (except public endpoints), attaches the resolved UserId to HttpContext.Items,
/// and implements sliding 7-day expiration (BR10.1) via IdentityService.ValidateSession.
/// Per nfr-design-patterns.md: runs early in the pipeline, short-circuits with 401 if invalid.
/// </summary>
public sealed class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly HashSet<string> PublicPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/register",
        "/api/auth/login"
    };

    public AuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IdentityService identityService)
    {
        var path = context.Request.Path.Value ?? "";

        // Skip auth for public endpoints
        if (PublicPaths.Contains(path) || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var token = ExtractToken(context);
        if (string.IsNullOrEmpty(token))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Authentication required." });
            return;
        }


        var userId = await identityService.ValidateSessionAsync(token);
        if (userId is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Invalid or expired session." });
            return;
        }

        // Attach user identity to the request for downstream use
        context.Items["UserId"] = userId.Value;
        context.Items["SessionToken"] = token;

        await _next(context);
    }

    private static string? ExtractToken(HttpContext context)
    {
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return authHeader["Bearer ".Length..].Trim();

        // Fallback: query-string token, ONLY for image-binary endpoints (thumbnail/export).
        // Browsers cannot attach custom headers to <img src="..."> requests, so these
        // specific GET endpoints accept the session token as a query parameter instead.
        // Tradeoff (documented, accepted for personal-scale/local-network deployment):
        // the token becomes visible in browser history and raw access logs for these
        // routes. Not used for any other endpoint.
        var path = context.Request.Path.Value ?? "";
        if (context.Request.Method == HttpMethods.Get &&
            (path.EndsWith("/thumbnail", StringComparison.OrdinalIgnoreCase)
             || path.EndsWith("/original", StringComparison.OrdinalIgnoreCase)))
        {
            var queryToken = context.Request.Query["access_token"].FirstOrDefault();
            if (!string.IsNullOrEmpty(queryToken))
                return queryToken;
        }

        return null;
    }
}

/// <summary>Extension method to register the middleware in Program.cs.</summary>
public static class AuthenticationMiddlewareExtensions
{
    public static IApplicationBuilder UseCustomAuthentication(this IApplicationBuilder app) =>
        app.UseMiddleware<AuthenticationMiddleware>();
}
