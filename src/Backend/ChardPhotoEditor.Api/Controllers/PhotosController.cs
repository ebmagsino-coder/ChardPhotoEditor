using ChardPhotoEditor.Api.Middleware;
using ChardPhotoEditor.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChardPhotoEditor.Api.Controllers;

/// <summary>
/// Photo library endpoints (LIB-1, LIB-2, LIB-3).
/// All endpoints require authentication (handled by AuthenticationMiddleware).
/// </summary>
[ApiController]
[Route("api/photos")]
public sealed class PhotosController : ControllerBase
{
    private readonly PhotoEditingService _service;

    public PhotosController(PhotoEditingService service) => _service = service;

    /// <summary>Upload a photo (LIB-1).</summary>
    [HttpPost("upload")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [RequestSizeLimit(26 * 1024 * 1024)] // slightly above 25MB to account for multipart overhead
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        var photo = await _service.UploadPhotoAsync(userId, bytes, file.FileName, file.ContentType, ct);
        return Created($"/api/photos/{photo.PhotoId}", new { photo.PhotoId, photo.OriginalFileName, photo.UploadedAt });
    }

    /// <summary>List all photos for the current user (LIB-2).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var photos = await _service.ListPhotosAsync(userId, ct);
        var response = photos.Select(p => new
        {
            p.PhotoId,
            p.OriginalFileName,
            p.UploadedAt
        });
        return Ok(response);
    }

    /// <summary>Get a single photo's metadata (LIB-2).</summary>
    [HttpGet("{photoId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var photo = await _service.GetPhotoAsync(userId, photoId, ct);
        // Include image dimensions for the frontend crop tool
        var dims = await _service.GetImageDimensionsAsync(userId, photoId, ct);
        return Ok(new { photo.PhotoId, photo.OriginalFileName, photo.UploadedAt, photo.CurrentEditState, ImageWidth = dims.Width, ImageHeight = dims.Height });
    }

    /// <summary>Get a photo's thumbnail image (LIB-2).</summary>
    [HttpGet("{photoId:guid}/thumbnail")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetThumbnail(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var thumbnail = await _service.GetThumbnailAsync(userId, photoId, ct);
        return File(thumbnail, "image/jpeg");
    }

    /// <summary>Get the full-resolution original image for canvas preview rendering.</summary>
    [HttpGet("{photoId:guid}/original")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOriginal(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var photo = await _service.GetPhotoAsync(userId, photoId, ct);
        return File(photo.OriginalImageData, photo.OriginalContentType);
    }

    /// <summary>Delete a photo (LIB-3).</summary>
    [HttpDelete("{photoId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        await _service.DeletePhotoAsync(userId, photoId, ct);
        return NoContent();
    }
}
