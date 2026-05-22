namespace OrdinaryGeeks.PriceProof.Photos;

/// <summary>
/// Stores user-opted-in public photos in cloud blob storage.
/// Photos that stay on-device are NOT handled here.
///
/// This is the original PriceProof-only contract used by the existing
/// multipart upload endpoint. New code that needs presigned URLs or
/// other apps should use <c>OrdinaryGeeks.Shared.Media.IObjectStorage</c>.
/// </summary>
public interface IPhotoStorage
{
    Task<string> UploadAsync(Stream content, string contentType, string suggestedName, CancellationToken ct = default);
    Task DeleteAsync(string publicUrl, CancellationToken ct = default);
}
