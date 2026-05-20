using System.ComponentModel.DataAnnotations;

namespace OrdinaryGeeks.TLife.Domain;

/// <summary>
/// Reaction row — a "cheer" (encouragement) on a post. One per (post, user).
/// Acts as the unique constraint that prevents inflating <see cref="GroupPost.CheerCount"/>.
/// </summary>
public class GroupPostCheer
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PostId { get; set; }
    public Guid GroupId { get; set; }

    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
