using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using OrdinaryGeeks.PriceProof.Photos;

namespace OrdinaryGeeks.PriceProof.Photos;

public class AzureBlobPhotoStorage : IPhotoStorage
{
    private readonly BlobContainerClient _container;

    public AzureBlobPhotoStorage(string connectionString, string containerName)
    {
        var service = new BlobServiceClient(connectionString);
        _container = service.GetBlobContainerClient(containerName);
        _container.CreateIfNotExists(PublicAccessType.Blob);
    }

    public async Task<string> UploadAsync(Stream content, string contentType, string suggestedName, CancellationToken ct = default)
    {
        var blobName = $"{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid():N}-{Sanitize(suggestedName)}";
        var blob = _container.GetBlobClient(blobName);
        await blob.UploadAsync(content,
            new BlobHttpHeaders { ContentType = contentType }, cancellationToken: ct);
        return blob.Uri.ToString();
    }

    public async Task DeleteAsync(string publicUrl, CancellationToken ct = default)
    {
        var uri = new Uri(publicUrl);
        var blobName = uri.AbsolutePath.TrimStart('/');
        // strip container name from front of path
        if (blobName.StartsWith(_container.Name + "/"))
            blobName = blobName[(_container.Name.Length + 1)..];
        var blob = _container.GetBlobClient(blobName);
        await blob.DeleteIfExistsAsync(cancellationToken: ct);
    }

    private static string Sanitize(string name)
    {
        var safe = new string(name.Where(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_').ToArray());
        return string.IsNullOrEmpty(safe) ? "photo.jpg" : safe;
    }
}
