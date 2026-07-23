using ChardPhotoEditor.Api.DTOs;
using ChardPhotoEditor.Api.Middleware;
using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChardPhotoEditor.Api.Controllers;

/// <summary>
/// Photo export/download endpoint (EXPORT-1).
/// Triggers server-side final render via SkiaSharp.
/// </summary>
[ApiController]
[Route("api/photos/{photoId:guid}/export")]
public sealed class ExportController : ControllerBase
{
    private readonly PhotoEditingService _service;

    public ExportController(PhotoEditingService service) => _service = service;

    /// <summary>Export/download the edited photo as a high-quality final render (EXPORT-1).</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Export(Guid photoId, [FromBody] ExportPhotoRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();

        var format = request.Format?.ToLowerInvariant() switch
        {
            "jpeg" or "jpg" => ExportFormat.Jpeg,
            "png" => ExportFormat.Png,
            "webp" => ExportFormat.WebP,
            _ => ExportFormat.Jpeg
        };

        var bytes = await _service.ExportPhotoAsync(userId, photoId, format, request.Quality, ct);

        var contentType = format switch
        {
            ExportFormat.Jpeg => "image/jpeg",
            ExportFormat.Png => "image/png",
            ExportFormat.WebP => "image/webp",
            _ => "image/jpeg"
        };

        return File(bytes, contentType, $"export.{request.Format?.ToLowerInvariant() ?? "jpg"}");
    }
}
