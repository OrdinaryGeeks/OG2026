namespace OrdinaryGeeks.PriceProof.Photos;

/// <summary>
/// Stores user-opted-in public photos in cloud blob storage.
/// Photos that stay on-device are NOT handled here.
/// </summary>
public interface IPhotoStorage
{
    /// <summary>
    /// Returns the public URL of the stored photo.
    /// </summary>
    Task<string> UploadAsync(Stream content, string contentType, string suggestedName, CancellationToken ct = default);

    Task DeleteAsync(string publicUrl, CancellationToken ct = default);
}
