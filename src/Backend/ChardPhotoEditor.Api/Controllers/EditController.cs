using ChardPhotoEditor.Api.DTOs;
using ChardPhotoEditor.Api.Middleware;
using ChardPhotoEditor.Core.Domain;
using ChardPhotoEditor.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChardPhotoEditor.Api.Controllers;

/// <summary>
/// Photo editing endpoints (CROP-1/2/3, ADJ-1..6).
/// All endpoints require authentication.
/// </summary>
[ApiController]
[Route("api/photos/{photoId:guid}/edit")]
public sealed class EditController : ControllerBase
{
    private readonly PhotoEditingService _service;

    public EditController(PhotoEditingService service) => _service = service;

    /// <summary>Get current edit state (ADJ-6 — reopen behavior).</summary>
    [HttpGet("state")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEditState(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.GetCurrentEditStateAsync(userId, photoId, ct);
        return Ok(state);
    }

    /// <summary>Apply crop (CROP-1, CROP-2).</summary>
    [HttpPost("crop")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crop(Guid photoId, [FromBody] CropRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var crop = new CropRegion
        {
            X = request.X,
            Y = request.Y,
            Width = request.Width,
            Height = request.Height,
            AspectRatioLock = request.AspectRatioLock
        };
        var state = await _service.CropPhotoAsync(userId, photoId, crop, ct);
        return Ok(state);
    }

    /// <summary>Apply rotation (CROP-3).</summary>
    [HttpPost("rotate")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> Rotate(Guid photoId, [FromBody] RotateRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.RotatePhotoAsync(userId, photoId, request.AngleDegrees, ct);
        return Ok(state);
    }

    /// <summary>Apply flip (CROP-3).</summary>
    [HttpPost("flip")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> Flip(Guid photoId, [FromBody] FlipRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.FlipPhotoAsync(userId, photoId, request.FlipHorizontal, request.FlipVertical, ct);
        return Ok(state);
    }

    /// <summary>Set an adjustment value (ADJ-1..4).</summary>
    [HttpPost("adjust")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetAdjustment(Guid photoId, [FromBody] SetAdjustmentRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.SetAdjustmentAsync(userId, photoId, request.Type, request.Value, ct);
        return Ok(state);
    }

    /// <summary>Reset a single adjustment to default (ADJ-1..4).</summary>
    [HttpPost("adjust/reset")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetAdjustment(Guid photoId, [FromBody] ResetAdjustmentRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.ResetAdjustmentAsync(userId, photoId, request.Type, ct);
        return Ok(state);
    }

    /// <summary>Reset all adjustments to default (ADJ-1..4).</summary>
    [HttpPost("adjust/reset-all")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetAllAdjustments(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.ResetAllAdjustmentsAsync(userId, photoId, ct);
        return Ok(state);
    }

    /// <summary>Undo last change (ADJ-5).</summary>
    [HttpPost("undo")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Undo(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.UndoAsync(userId, photoId, ct);
        return Ok(state);
    }

    /// <summary>Redo last undone change (ADJ-5).</summary>
    [HttpPost("redo")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Redo(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.RedoAsync(userId, photoId, ct);
        return Ok(state);
    }

    /// <summary>Revert to original (ADJ-5).</summary>
    [HttpPost("revert")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    public async Task<IActionResult> RevertToOriginal(Guid photoId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.RevertToOriginalAsync(userId, photoId, ct);
        return Ok(state);
    }
}
