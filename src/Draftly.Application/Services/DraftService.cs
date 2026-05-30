namespace Draftly.Application.Services;

using Draftly.Application.DTOs;
using Draftly.Core.Entities;
using Draftly.Core.Interfaces;

public class DraftService
{
    private readonly IDraftRepository _drafts;
    private readonly IUserRepository _users;
    private readonly IAIService _ai;
    private readonly IGmailService _gmail;

    public DraftService(IDraftRepository drafts, IUserRepository users,
        IAIService ai, IGmailService gmail)
    {
        _drafts = drafts;
        _users = users;
        _ai = ai;
        _gmail = gmail;
    }

    public async Task<DraftResponse> GenerateDraftAsync(Guid userId, GenerateDraftRequest req)
    {
        var user = await _users.GetByIdAsync(userId)
            ?? throw new Exception("User not found");

        // Generate AI draft
        var generatedBody = await _ai.GenerateDraftReplyAsync(
            req.OriginalBody, req.SenderName, req.Subject, user.StyleProfile, req.Tone);

        var draft = new EmailDraft
        {
            UserId = userId,
            GmailMessageId = req.GmailMessageId,
            GmailThreadId = req.GmailThreadId,
            SenderEmail = req.SenderEmail,
            SenderName = req.SenderName,
            Subject = req.Subject,
            OriginalBody = req.OriginalBody,
            ReceivedAt = req.ReceivedAt,
            GeneratedBody = generatedBody,
            Tone = req.Tone,
            Status = DraftStatus.Pending
        };

        var created = await _drafts.CreateAsync(draft);
        await _drafts.AddAuditLogAsync(new DraftAuditLog
        {
            DraftId = created.Id,
            Action = "Generated",
            Notes = $"AI generated with tone: {req.Tone}"
        });

        return ToResponse(created);
    }

    public async Task<DraftResponse> UpdateDraftAsync(Guid userId, Guid draftId, UpdateDraftRequest req)
    {
        var draft = await _drafts.GetByIdAsync(draftId)
            ?? throw new Exception("Draft not found");

        if (draft.UserId != userId)
            throw new UnauthorizedAccessException("Not your draft");

        switch (req.Action.ToLower())
        {
            case "approve":
                draft.Status = DraftStatus.Approved;
                draft.ApprovedAt = DateTime.UtcNow;
                break;
            case "edit":
                if (string.IsNullOrEmpty(req.EditedBody))
                    throw new ArgumentException("EditedBody required for edit action");
                draft.EditedBody = req.EditedBody;
                draft.Status = DraftStatus.Edited;
                draft.ApprovedAt = DateTime.UtcNow;
                break;
            case "reject":
                draft.Status = DraftStatus.Rejected;
                break;
            default:
                throw new ArgumentException("Action must be: approve, edit, or reject");
        }

        var updated = await _drafts.UpdateAsync(draft);
        await _drafts.AddAuditLogAsync(new DraftAuditLog
        {
            DraftId = draftId,
            Action = req.Action,
            Notes = req.Notes
        });

        return ToResponse(updated);
    }

    public async Task<DraftResponse> SendDraftAsync(Guid userId, Guid draftId, string accessToken)
    {
        var draft = await _drafts.GetByIdAsync(draftId)
            ?? throw new Exception("Draft not found");

        if (draft.UserId != userId)
            throw new UnauthorizedAccessException("Not your draft");

        if (draft.Status != DraftStatus.Approved && draft.Status != DraftStatus.Edited)
            throw new InvalidOperationException("Draft must be approved before sending");

        var bodyToSend = draft.EditedBody ?? draft.GeneratedBody;

        try
        {
            await _gmail.SendReplyAsync(accessToken, draft.GmailThreadId,
                draft.SenderEmail, draft.Subject, bodyToSend);

            draft.Status = DraftStatus.Sent;
            draft.SentAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            draft.Status = DraftStatus.Failed;
            draft.FailureReason = ex.Message;
            draft.RetryCount++;
        }

        var updated = await _drafts.UpdateAsync(draft);
        await _drafts.AddAuditLogAsync(new DraftAuditLog
        {
            DraftId = draftId,
            Action = draft.Status.ToString(),
            Notes = draft.FailureReason
        });

        return ToResponse(updated);
    }

    public async Task<IEnumerable<DraftResponse>> GetUserDraftsAsync(Guid userId) =>
        (await _drafts.GetByUserIdAsync(userId)).Select(ToResponse);

    private static DraftResponse ToResponse(EmailDraft d) => new(
        d.Id, d.SenderEmail, d.SenderName, d.Subject,
        d.OriginalBody, d.GeneratedBody, d.EditedBody,
        d.Status.ToString(), d.Tone, d.CreatedAt, d.SentAt);
}