using Microsoft.AspNetCore.Mvc;
using MusicSync.Api.Models;
using MusicSync.Core;
using MusicSync.Infrastructure;

namespace MusicSync.Api.Controllers;

[ApiController]
[Route("api/youtube")]
public sealed class YouTubeController : ControllerBase
{
    private readonly YouTubeLinkService _youtube;
    private readonly RequestLimits _limits;
    public YouTubeController(YouTubeLinkService youtube, RequestLimits? limits = null) { _youtube = youtube; _limits = limits ?? new RequestLimits(); }

    [HttpPost("preview")]
    public async Task<ActionResult<ApiResponse<YouTubePreview>>> Preview(YouTubePreviewRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Url) || request.Url.Length > _limits.MaxUrlLength)
            return BadRequest(ApiResponse<YouTubePreview>.Failure(400, "La URL de YouTube no es válida o supera el límite permitido."));
        try { return Ok(ApiResponse<YouTubePreview>.Success(200, "Video de YouTube consultado.", await _youtube.PreviewAsync(request.Url, ct))); }
        catch (ArgumentException ex) { return BadRequest(ApiResponse<YouTubePreview>.Failure(400, ex.Message)); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse<YouTubePreview>.Failure(400, ex.Message)); }
    }

    [HttpPost("enqueue")]
    public async Task<ActionResult<ApiResponse<YouTubeEnqueueResult>>> Enqueue(YouTubeEnqueueRequest request, CancellationToken ct)
    {
        try { return Accepted(ApiResponse<YouTubeEnqueueResult>.Success(202, "Video de YouTube añadido a la cola.", await _youtube.EnqueueAsync(request.Url, request.RecordingMbid, ct))); }
        catch (InvalidOperationException ex) { return Conflict(ApiResponse<YouTubeEnqueueResult>.Failure(409, ex.Message)); }
    }
}

public sealed record YouTubePreviewRequest(string Url);
public sealed record YouTubeEnqueueRequest(string Url, Guid RecordingMbid);
