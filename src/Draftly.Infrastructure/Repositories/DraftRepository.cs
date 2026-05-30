namespace Draftly.Infrastructure.Repositories;

using Draftly.Core.Entities;
using Draftly.Core.Interfaces;
using Draftly.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class DraftRepository : IDraftRepository
{
    private readonly AppDbContext _db;
    public DraftRepository(AppDbContext db) => _db = db;

    public async Task<EmailDraft?> GetByIdAsync(Guid id) =>
        await _db.EmailDrafts.Include(d => d.AuditLogs).FirstOrDefaultAsync(d => d.Id == id);

    public async Task<IEnumerable<EmailDraft>> GetByUserIdAsync(Guid userId) =>
        await _db.EmailDrafts.Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt).ToListAsync();

    public async Task<IEnumerable<EmailDraft>> GetPendingByUserIdAsync(Guid userId) =>
        await _db.EmailDrafts.Where(d => d.UserId == userId && d.Status == DraftStatus.Pending)
            .OrderByDescending(d => d.CreatedAt).ToListAsync();

    public async Task<EmailDraft> CreateAsync(EmailDraft draft)
    {
        draft.Id = Guid.NewGuid();
        _db.EmailDrafts.Add(draft);
        await _db.SaveChangesAsync();
        return draft;
    }

    public async Task<EmailDraft> UpdateAsync(EmailDraft draft)
    {
        _db.EmailDrafts.Update(draft);
        await _db.SaveChangesAsync();
        return draft;
    }

    public async Task<IEnumerable<DraftAuditLog>> GetAuditLogsAsync(Guid draftId) =>
        await _db.DraftAuditLogs.Where(l => l.DraftId == draftId)
            .OrderBy(l => l.Timestamp).ToListAsync();

    public async Task AddAuditLogAsync(DraftAuditLog log)
    {
        log.Id = Guid.NewGuid();
        _db.DraftAuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }
}