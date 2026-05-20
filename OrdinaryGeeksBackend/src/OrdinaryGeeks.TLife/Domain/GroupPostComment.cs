using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

public class GroupPostComment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PostId { get; set; }

    public Guid GroupId { get; set; }

    [Required, MaxLength(450)]
    public string AuthorId { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? AuthorDisplayName { get; set; }

    [Required, MaxLength(2000)]
    public string Body { get; set; } = string.Empty;

    public bool IsRemoved { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
