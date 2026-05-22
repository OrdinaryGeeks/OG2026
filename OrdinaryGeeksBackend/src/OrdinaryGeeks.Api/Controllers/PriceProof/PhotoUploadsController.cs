using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

/// <summary>
/// New presigned-URL upload path for PriceProof photos. Coexists with the
/// legacy multipart endpoint at <c>POST /api/items/{itemId}/prices/photo</c> —
/// new clients should prefer this one because it bypasses backend bandwidth.
///
/// PriceProof photos are *publicly* readable (the user explicitly opts in
/// to publishing), so the response also includes the unsigned public URL
/// the client persists on the PriceEntry.
/// </summary>
[ApiController]
[Authorize]
[Route("api/priceproof/photos")]
public class PriceProofPhotoUploadsController : ControllerBase
{
    private const string AppPrefix = "priceproof";

    private readonly IObjectStorage _storage;

    public PriceProofPhotoUploadsController(IObjectStorage storage) { _storage = storage; }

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
            // PublicBaseUrl wasn't configured — fall back to a signed GET. Client
            // gets a usable URL either way; admin can set R2:PublicBaseUrl later.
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
