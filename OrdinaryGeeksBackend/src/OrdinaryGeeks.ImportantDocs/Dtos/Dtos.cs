namespace OrdinaryGeeks.ImportantDocs.Dtos;

public record DocumentSummary(
    long Id,
    string Description,
    string ContentType,
    string? FileName,
    long SizeBytes,
    bool HasPassword,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record UpdateDocumentRequest(string? Description);

public record UnlockRequest(string? Password);
