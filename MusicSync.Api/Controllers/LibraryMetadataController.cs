using Microsoft.AspNetCore.Mvc;
using MusicSync.Api.Models;
using MusicSync.Core;
using MusicSync.Infrastructure;

namespace MusicSync.Api.Controllers;

[ApiController]
[Route("api/library/metadata")]
public sealed class LibraryMetadataController : ControllerBase
{
    private readonly LibraryMetadataService _metadata;
    private readonly RequestLimits _limits;
    public LibraryMetadataController(LibraryMetadataService metadata, RequestLimits? limits = null) { _metadata = metadata; _limits = limits ?? new RequestLimits(); }

    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<MetadataRefreshSummary>>> Refresh(MetadataRefreshRequest? request, CancellationToken ct)
    {
        if (request?.FileIds is { Length: > 0 } ids && (ids.Length > _limits.MaxMetadataRefreshFiles || ids.Distinct().Count() != ids.Length || ids.Any(id => id <= 0)))
            return BadRequest(ApiResponse<MetadataRefreshSummary>.Failure(400, "La solicitud de actualización de metadatos no es válida o supera el límite permitido."));
        var summary = await _metadata.RefreshAsync(request?.FileIds, ct);
        return Ok(ApiResponse<MetadataRefreshSummary>.Success(200, "Metadatos actualizados.", summary));
    }
}

public sealed record MetadataRefreshRequest(int[]? FileIds);
