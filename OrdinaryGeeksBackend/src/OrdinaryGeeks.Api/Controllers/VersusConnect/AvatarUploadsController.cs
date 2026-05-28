using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.Api.Controllers.VersusConnect;

/// <summary>
/// Presigned-URL flow for avatar uploads. Same pattern as the other OG apps
/// — client requests a URL, PUTs bytes directly to R2, then calls
/// <c>PUT /api/versusconnect/profile/me/avatar</c> with the returned ObjectKey.
/// </summary>
[ApiController]
[Authorize]
[Route("api/versusconnect/avatars")]
[Tags("VersusConnect · Avatars")]
public class VersusConnectAvatarUploadsController : ControllerBase
{
    private const string AppPrefix = "versusconnect";

    private readonly IObjectStorage _storage;
    public VersusConnectAvatarUploadsController(IObjectStorage storage) { _storage = storage; }

    public record CreateUploadUrlRequest(string ContentType, string? Extension);
    public record CreateUploadUrlResponse(
        string ObjectKey,
        string UploadUrl,
        string UploadMethod,
        string PublicUrl,
        DateTimeOffset ExpiresAt);

    [HttpPost("upload-url")]
    public ActionResult<CreateUploadUrlResponse> CreateUploadUrl([FromBody] CreateUploadUrlRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ContentType) || !req.ContentType.StartsWith("image/"))
            return BadRequest(new { message = "ContentType must be an image/* MIME type." });

        var userId = User.GetUserId();
        var presign = _storage.CreateUploadUrl(AppPrefix, userId, req.ContentType, req.Extension);

        string publicUrl;
        try
        {
            publicUrl = _storage.PublicUrl(presign.Key);
        }
        catch (InvalidOperationException)
        {
            publicUrl = _storage.CreateDownloadUrl(presign.Key, TimeSpan.FromDays(1));
        }

        return Ok(new CreateUploadUrlResponse(
            presign.Key,
            presign.Url,
            presign.Method,
            publicUrl,
            presign.ExpiresAt));
    }
}
