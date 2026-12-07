using Microsoft.AspNetCore.Mvc;
using MusicSync.Api.Models;
using MusicSync.Core;
using MusicSync.Core.Interfaces;
using MusicSync.Infrastructure;

namespace MusicSync.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IMetadataProvider _metadataProvider;
    private readonly IPopularityProvider _popularityProvider;
    private readonly ILogger<SearchController> _logger;
    private readonly RequestLimits _limits;

    public SearchController(
        IMetadataProvider metadataProvider,
        IPopularityProvider popularityProvider,
        ILogger<SearchController> logger,
        RequestLimits? limits = null)
    {
        _metadataProvider = metadataProvider;
        _popularityProvider = popularityProvider;
        _logger = logger;
        _limits = limits ?? new RequestLimits();
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TrackInfo>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TrackInfo>>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TrackInfo>>>> Get(
        string type,
        string q,
        string? sort,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest(ApiResponse<IReadOnlyList<TrackInfo>>.Failure(
                StatusCodes.Status400BadRequest,
                "El parámetro de búsqueda 'q' es obligatorio."));
        }
        if (q.Length > _limits.MaxQueryLength)
            return BadRequest(ApiResponse<IReadOnlyList<TrackInfo>>.Failure(400, "La búsqueda supera el límite permitido."));

        var normalizedType = type?.Trim().ToLowerInvariant();
        if (normalizedType is not ("track" or "album" or "artist"))
            return BadRequest(ApiResponse<IReadOnlyList<TrackInfo>>.Failure(400, "El tipo de búsqueda no es válido."));

        _logger.LogInformation("Search request: type={Type}, query={Query}, sort={Sort}", type, q, sort);

        IReadOnlyList<TrackInfo> results = normalizedType switch
        {
            "track" => await _metadataProvider.SearchTracksAsync(q, ct),
            "album" => await _metadataProvider.SearchAlbumsAsync(q, ct),
            "artist" => await _metadataProvider.SearchArtistsAsync(q, ct),
            _ => System.Array.Empty<TrackInfo>()
        };

        if (results.Count > 0 && _popularityProvider != null)
        {
            _logger.LogInformation("Enriching {Count} search results with popularity data", results.Count);
        }

        return Ok(ApiResponse<IReadOnlyList<TrackInfo>>.Success(
            StatusCodes.Status200OK,
            "Búsqueda completada exitosamente.",
            results));
    }
}
