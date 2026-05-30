namespace Draftly.Core.Entities;

public class DraftAuditLog
{
    public Guid Id { get; set; }
    public Guid DraftId { get; set; }
    public EmailDraft Draft { get; set; } = null!;
    public string Action { get; set; } = string.Empty; // Generated, Approved, Edited, Rejected, Sent
    public string? Notes { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}