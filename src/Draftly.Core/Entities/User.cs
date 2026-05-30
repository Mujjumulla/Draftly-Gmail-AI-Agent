namespace Draftly.Core.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string EncryptedAccessToken { get; set; } = string.Empty;
    public string EncryptedRefreshToken { get; set; } = string.Empty;
    public DateTime TokenExpiresAt { get; set; }
    public string? StyleProfile { get; set; } // JSON - learned from sent emails
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<EmailDraft> Drafts { get; set; } = new List<EmailDraft>();
}