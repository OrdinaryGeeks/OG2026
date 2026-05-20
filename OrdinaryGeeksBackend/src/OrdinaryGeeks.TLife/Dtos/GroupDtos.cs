using System.ComponentModel.DataAnnotations;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Dtos;

// ── Group ─────────────────────────────────────────────────────────────────

public record GroupSummaryDto(
    Guid Id,
    string Name,
    string Description,
    string Privacy,
    string Focus,
    string OwnerId,
    int MemberCount,
    DateTime CreatedAt,
    string? MyRole)
{
    public static GroupSummaryDto From(AccountabilityGroup g, string? myRole) =>
        new(g.Id, g.Name, g.Description, g.Privacy, g.Focus, g.OwnerId,
            g.MemberCount, g.CreatedAt, myRole);
}

public record GroupDetailDto(
    Guid Id,
    string Name,
    string Description,
    string Privacy,
    string Focus,
    string OwnerId,
    int MemberCount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? MyRole,
    int? PendingRequestCount)
{
    public static GroupDetailDto From(AccountabilityGroup g, string? myRole, int? pendingCount) =>
        new(g.Id, g.Name, g.Description, g.Privacy, g.Focus, g.OwnerId,
            g.MemberCount, g.CreatedAt, g.UpdatedAt, myRole, pendingCount);
}

public class CreateGroupRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>"open" | "request" | "secret".</summary>
    [Required, MaxLength(20)]
    public string Privacy { get; set; } = "open";

    [MaxLength(60)]
    public string Focus { get; set; } = string.Empty;
}

public class UpdateGroupRequest
{
    [MaxLength(120)]
    public string? Name { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(20)]
    public string? Privacy { get; set; }

    [MaxLength(60)]
    public string? Focus { get; set; }
}

// ── Membership / join requests ────────────────────────────────────────────

public record GroupMemberDto(
    string UserId,
    string? DisplayName,
    string Role,
    DateTime JoinedAt)
{
    public static GroupMemberDto From(GroupMembership m) =>
        new(m.UserId, m.DisplayName, m.Role, m.JoinedAt);
}

public class JoinGroupRequest
{
    [MaxLength(500)]
    public string? Message { get; set; }
}

public record GroupJoinRequestDto(
    Guid Id,
    Guid GroupId,
    string UserId,
    string? Message,
    string Status,
    DateTime RequestedAt)
{
    public static GroupJoinRequestDto From(GroupJoinRequest r) =>
        new(r.Id, r.GroupId, r.UserId, r.Message, r.Status, r.RequestedAt);
}

public class DecideJoinRequest
{
    /// <summary>"approve" | "deny".</summary>
    [Required, MaxLength(20)]
    public string Decision { get; set; } = "approve";
}

// ── Feed ──────────────────────────────────────────────────────────────────

public record GroupPostDto(
    Guid Id,
    Guid GroupId,
    string AuthorId,
    string? AuthorDisplayName,
    string Body,
    decimal? WeightLbs,
    string? Mood,
    string? EatingTag,
    int CommentCount,
    int CheerCount,
    bool MineCheered,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static GroupPostDto From(GroupPost p, bool mineCheered) =>
        new(p.Id, p.GroupId, p.AuthorId, p.AuthorDisplayName, p.Body,
            p.WeightLbs, p.Mood, p.EatingTag, p.CommentCount, p.CheerCount,
            mineCheered, p.CreatedAt, p.UpdatedAt);
}

public class CreatePostRequest
{
    [Required, MaxLength(4000)]
    public string Body { get; set; } = string.Empty;

    public decimal? WeightLbs { get; set; }

    [MaxLength(20)]
    public string? Mood { get; set; }

    [MaxLength(20)]
    public string? EatingTag { get; set; }
}

public record GroupCommentDto(
    Guid Id,
    Guid PostId,
    string AuthorId,
    string? AuthorDisplayName,
    string Body,
    DateTime CreatedAt)
{
    public static GroupCommentDto From(GroupPostComment c) =>
        new(c.Id, c.PostId, c.AuthorId, c.AuthorDisplayName, c.Body, c.CreatedAt);
}

public class CreateCommentRequest
{
    [Required, MaxLength(2000)]
    public string Body { get; set; } = string.Empty;
}

// ── Chat ──────────────────────────────────────────────────────────────────

public record GroupChatMessageDto(
    Guid Id,
    Guid GroupId,
    string AuthorId,
    string? AuthorDisplayName,
    string Body,
    DateTime SentAt)
{
    public static GroupChatMessageDto From(GroupChatMessage m) =>
        new(m.Id, m.GroupId, m.AuthorId, m.AuthorDisplayName, m.Body, m.SentAt);
}

public class SendChatRequest
{
    [Required, MaxLength(2000)]
    public string Body { get; set; } = string.Empty;
}

// ── Reports / blocks ──────────────────────────────────────────────────────

public class CreateReportRequest
{
    /// <summary>"post" | "comment" | "chat" | "user".</summary>
    [Required, MaxLength(20)]
    public string TargetType { get; set; } = "post";

    public Guid? TargetId { get; set; }

    [MaxLength(450)]
    public string? TargetUserId { get; set; }

    [Required, MaxLength(40)]
    public string Reason { get; set; } = "other";

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public record GroupReportDto(
    Guid Id,
    Guid GroupId,
    string ReporterId,
    string TargetType,
    Guid? TargetId,
    string? TargetUserId,
    string Reason,
    string? Notes,
    string Status,
    DateTime CreatedAt)
{
    public static GroupReportDto From(GroupReport r) =>
        new(r.Id, r.GroupId, r.ReporterId, r.TargetType, r.TargetId,
            r.TargetUserId, r.Reason, r.Notes, r.Status, r.CreatedAt);
}

public class BlockUserRequest
{
    [Required, MaxLength(450)]
    public string UserId { get; set; } = string.Empty;
}
