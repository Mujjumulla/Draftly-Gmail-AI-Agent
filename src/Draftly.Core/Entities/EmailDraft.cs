namespace Draftly.Core.Entities;

public enum DraftStatus
{
    Pending,
    Approved,
    Edited,
    Rejected,
    Sent,
    Failed
}

public class EmailDraft
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // Original email info
    public string GmailMessageId { get; set; } = string.Empty;
    public string GmailThreadId { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string OriginalBody { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }

    // Draft info
    public string GeneratedBody { get; set; } = string.Empty;
    public string? EditedBody { get; set; }
    public DraftStatus Status { get; set; } = DraftStatus.Pending;
    public string Tone { get; set; } = "professional";

    // Tracking
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string? FailureReason { get; set; }
    public int RetryCount { get; set; } = 0;

    public ICollection<DraftAuditLog> AuditLogs { get; set; } = new List<DraftAuditLog>();
}