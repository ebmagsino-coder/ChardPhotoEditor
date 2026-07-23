namespace ChardPhotoEditor.Api.Middleware;

/// <summary>Helpers to extract the authenticated user from HttpContext after auth middleware runs.</summary>
public static class HttpContextExtensions
{
    public static Guid GetUserId(this HttpContext context) =>
        context.Items["UserId"] is Guid userId
            ? userId
            : throw new UnauthorizedAccessException("User identity not available.");

    public static string GetSessionToken(this HttpContext context) =>
        context.Items["SessionToken"] as string
            ?? throw new UnauthorizedAccessException("Session token not available.");
}
