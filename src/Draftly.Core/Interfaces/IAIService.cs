namespace Draftly.Core.Interfaces;

public interface IAIService
{
    Task<string> GenerateDraftReplyAsync(
        string originalEmailBody,
        string senderName,
        string subject,
        string? styleProfile,
        string tone = "professional"
    );
    Task<string> BuildStyleProfileAsync(IEnumerable<string> sentEmails);
}