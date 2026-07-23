using ChardPhotoEditor.Api.DTOs;
using ChardPhotoEditor.Api.Middleware;
using ChardPhotoEditor.Core.Domain;
using ChardPhotoEditor.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChardPhotoEditor.Api.Controllers;

/// <summary>
/// Preset endpoints (PRESET-1..6).
/// All endpoints require authentication.
/// </summary>
[ApiController]
[Route("api/presets")]
public sealed class PresetsController : ControllerBase
{
    private readonly PhotoEditingService _service;

    public PresetsController(PhotoEditingService service) => _service = service;

    /// <summary>List all presets visible to the current user (built-in + custom) (PRESET-1).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Preset>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var presets = await _service.ListPresetsAsync(userId, ct);
        return Ok(presets);
    }

    /// <summary>Apply a preset to a photo (PRESET-1, PRESET-2). Does not modify manual adjustment sliders.</summary>
    [HttpPost("~/api/photos/{photoId:guid}/edit/apply-preset")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApplyPreset(Guid photoId, [FromBody] ApplyPresetRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.ApplyPresetAsync(userId, photoId, request.PresetId, ct);
        return Ok(state);
    }

    /// <summary>Set the blend intensity (0-100) for the currently applied preset (PRESET-2).</summary>
    [HttpPost("~/api/photos/{photoId:guid}/edit/preset-intensity")]
    [ProducesResponseType(typeof(EditState), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetPresetIntensity(Guid photoId, [FromBody] SetPresetIntensityRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var state = await _service.SetPresetIntensityAsync(userId, photoId, request.Intensity, ct);
        return Ok(state);
    }

    /// <summary>Save current adjustments as a custom preset (PRESET-3).</summary>
    [HttpPost("~/api/photos/{photoId:guid}/presets/save")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SavePreset(Guid photoId, [FromBody] SavePresetRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var presetId = await _service.SavePresetAsync(userId, photoId, request.Name, ct);
        return Created($"/api/presets/{presetId}", new { PresetId = presetId });
    }

    /// <summary>Rename a custom preset (PRESET-4).</summary>
    [HttpPut("{presetId:guid}/rename")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Rename(Guid presetId, [FromBody] RenamePresetRequest request, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        await _service.RenamePresetAsync(userId, presetId, request.NewName, ct);
        return NoContent();
    }

    /// <summary>Delete a custom preset (PRESET-4).</summary>
    [HttpDelete("{presetId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid presetId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        await _service.DeletePresetAsync(userId, presetId, ct);
        return NoContent();
    }

    /// <summary>Import a preset file (PRESET-5).</summary>
    [HttpPost("import")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Import(IFormFile file, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var presetId = await _service.ImportPresetAsync(userId, ms.ToArray(), ct);
        return Created($"/api/presets/{presetId}", new { PresetId = presetId });
    }

    /// <summary>Export a preset to a downloadable file (PRESET-6).</summary>
    [HttpGet("{presetId:guid}/export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Export(Guid presetId, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        var fileBytes = await _service.ExportPresetAsync(userId, presetId, ct);
        return File(fileBytes, "application/json", "preset.json");
    }
}
