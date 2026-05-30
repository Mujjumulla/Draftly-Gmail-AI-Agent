namespace Draftly.Core.Interfaces;

using Draftly.Core.Entities;

public interface IDraftRepository
{
    Task<EmailDraft?> GetByIdAsync(Guid id);
    Task<IEnumerable<EmailDraft>> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<EmailDraft>> GetPendingByUserIdAsync(Guid userId);
    Task<EmailDraft> CreateAsync(EmailDraft draft);
    Task<EmailDraft> UpdateAsync(EmailDraft draft);
    Task<IEnumerable<DraftAuditLog>> GetAuditLogsAsync(Guid draftId);
    Task AddAuditLogAsync(DraftAuditLog log);
}