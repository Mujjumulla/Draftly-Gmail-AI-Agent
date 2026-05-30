namespace Draftly.Core.Interfaces;

using Draftly.Core.Models;

public interface IGmailService
{
    Task<string> GetAuthorizationUrlAsync();
    Task<GmailTokenResult> ExchangeCodeForTokensAsync(string code);
    Task<IEnumerable<GmailEmail>> FetchUnreadEmailsAsync(string accessToken, int maxResults = 10);
    Task SendReplyAsync(string accessToken, string threadId, string toEmail, string subject, string body);
    Task<string> RefreshAccessTokenAsync(string refreshToken);
}