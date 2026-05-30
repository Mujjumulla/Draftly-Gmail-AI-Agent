namespace Draftly.Application.DTOs;

using Draftly.Core.Entities;

public record GenerateDraftRequest(
    string GmailMessageId,
    string GmailThreadId,
    string SenderEmail,
    string SenderName,
    string Subject,
    string OriginalBody,
    DateTime ReceivedAt,
    string Tone = "professional"
);

public record UpdateDraftRequest(
    string Action,       // "approve" | "edit" | "reject"
    string? EditedBody,
    string? Notes
);

public record DraftResponse(
    Guid Id,
    string SenderEmail,
    string SenderName,
    string Subject,
    string OriginalBody,
    string GeneratedBody,
    string? EditedBody,
    string Status,
    string Tone,
    DateTime CreatedAt,
    DateTime? SentAt
);

public record AuthResponse(
    string Token,
    string Email,
    string Name,
    Guid UserId
);