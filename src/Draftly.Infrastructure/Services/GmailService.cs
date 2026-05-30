namespace Draftly.Infrastructure.Services;

using System.Text;
using Draftly.Core.Interfaces;
using Draftly.Core.Models;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using Microsoft.Extensions.Configuration;

// ← Renamed to avoid clash with Google.Apis.Gmail.v1.GmailService
public class GmailIntegrationService : IGmailService
{
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _redirectUri;

    public GmailIntegrationService(IConfiguration config)
    {
        _clientId     = config["Gmail:ClientId"]!;
        _clientSecret = config["Gmail:ClientSecret"]!;
        _redirectUri  = config["Gmail:RedirectUri"]!;
    }

    // ── Auth ─────────────────────────────────────────────────────────────────

    public Task<string> GetAuthorizationUrlAsync()
    {
        var flow = CreateFlow();
        var url  = flow.CreateAuthorizationCodeRequest(_redirectUri).Build().AbsoluteUri;
        return Task.FromResult(url);
    }

    public async Task<GmailTokenResult> ExchangeCodeForTokensAsync(string code)
    {
        var flow  = CreateFlow();
        var token = await flow.ExchangeCodeForTokenAsync(
                        "user", code, _redirectUri, CancellationToken.None);

        // Use the token to fetch the user's Gmail profile
        var credential = new UserCredential(flow, "user", token);
        using var svc  = CreateGmailServiceFromCredential(credential);
        var profile    = await svc.Users.GetProfile("me").ExecuteAsync();

        return new GmailTokenResult
        {
            AccessToken  = token.AccessToken,
            RefreshToken = token.RefreshToken ?? string.Empty,
            ExpiresAt    = DateTime.UtcNow.AddSeconds(token.ExpiresInSeconds ?? 3600),
            Email        = profile.EmailAddress,
            Name         = profile.EmailAddress.Split('@')[0]
        };
    }

    // ── Email fetching ───────────────────────────────────────────────────────

    public async Task<IEnumerable<GmailEmail>> FetchUnreadEmailsAsync(
        string accessToken, int maxResults = 10)
    {
        using var svc = CreateGmailServiceFromToken(accessToken);

        var listReq   = svc.Users.Messages.List("me");
        listReq.Q           = "is:unread";
        listReq.MaxResults  = maxResults;

        var listResp = await listReq.ExecuteAsync();
        if (listResp.Messages == null)
            return Enumerable.Empty<GmailEmail>();

        var emails = new List<GmailEmail>();
        foreach (var msg in listResp.Messages)
        {
            var full = await svc.Users.Messages.Get("me", msg.Id).ExecuteAsync();
            emails.Add(ParseEmail(full));
        }
        return emails;
    }

    // ── Sending ──────────────────────────────────────────────────────────────

    public async Task SendReplyAsync(
        string accessToken, string threadId,
        string toEmail, string subject, string body)
    {
        using var svc   = CreateGmailServiceFromToken(accessToken);
        var rawMessage  = BuildRawMessage(toEmail, subject, body);
        var message     = new Message { Raw = rawMessage, ThreadId = threadId };
        await svc.Users.Messages.Send(message, "me").ExecuteAsync();
    }

    // ── Token refresh ────────────────────────────────────────────────────────

    public async Task<string> RefreshAccessTokenAsync(string refreshToken)
    {
        var flow = CreateFlow();

        // Build a TokenResponse from the stored refresh token
        var existingToken = new TokenResponse { RefreshToken = refreshToken };
        var credential    = new UserCredential(flow, "user", existingToken);

        // Force a refresh — returns true if successful
        await credential.RefreshTokenAsync(CancellationToken.None);
        return credential.Token.AccessToken;
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private GoogleAuthorizationCodeFlow CreateFlow() =>
        new(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId     = _clientId,
                ClientSecret = _clientSecret
            },
            Scopes = new[]
            {
                Google.Apis.Gmail.v1.GmailService.Scope.GmailModify,
                Google.Apis.Gmail.v1.GmailService.Scope.GmailSend
            },
            DataStore = new NullDataStore()   // we manage token storage ourselves
        });

    // Create Gmail service from UserCredential (OAuth flow)
    private Google.Apis.Gmail.v1.GmailService CreateGmailServiceFromCredential(
        UserCredential credential) =>
        new(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName       = "Draftly"
        });

    // Create Gmail service from a raw access token string
    private Google.Apis.Gmail.v1.GmailService CreateGmailServiceFromToken(
        string accessToken) =>
        new(new BaseClientService.Initializer
        {
            HttpClientInitializer = GoogleCredential.FromAccessToken(accessToken),
            ApplicationName       = "Draftly"
        });

    private static GmailEmail ParseEmail(Message message)
    {
        var headers = message.Payload?.Headers
                      ?? new List<MessagePartHeader>();

        string GetHeader(string name) =>
            headers.FirstOrDefault(h =>
                string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase))
                   ?.Value ?? string.Empty;

        var from = GetHeader("From");

        return new GmailEmail
        {
            MessageId  = message.Id,
            ThreadId   = message.ThreadId,
            From       = from,
            FromEmail  = ExtractEmail(from),
            Subject    = GetHeader("Subject"),
            Body       = ExtractBody(message.Payload),
            ReceivedAt = message.InternalDate.HasValue
                ? DateTimeOffset.FromUnixTimeMilliseconds(message.InternalDate.Value).UtcDateTime
                : DateTime.UtcNow
        };
    }

    private static string ExtractEmail(string from)
    {
        var start = from.IndexOf('<');
        var end   = from.IndexOf('>');
        return start >= 0 && end > start
            ? from[(start + 1)..end]
            : from.Trim();
    }

    private static string ExtractBody(MessagePart? payload)
    {
        if (payload == null) return string.Empty;

        // Direct body
        if (!string.IsNullOrEmpty(payload.Body?.Data))
            return DecodeBase64(payload.Body.Data);

        // Search parts for text/plain
        if (payload.Parts != null)
            foreach (var part in payload.Parts)
            {
                if (part.MimeType == "text/plain" &&
                    !string.IsNullOrEmpty(part.Body?.Data))
                    return DecodeBase64(part.Body.Data);

                // Nested multipart
                if (part.Parts != null)
                    foreach (var nested in part.Parts)
                        if (nested.MimeType == "text/plain" &&
                            !string.IsNullOrEmpty(nested.Body?.Data))
                            return DecodeBase64(nested.Body.Data);
            }

        return string.Empty;
    }

    private static string DecodeBase64(string data) =>
        Encoding.UTF8.GetString(
            Convert.FromBase64String(
                data.Replace('-', '+').Replace('_', '/')));

    private static string BuildRawMessage(
        string to, string subject, string body)
    {
        var email =
            $"To: {to}\r\n" +
            $"Subject: Re: {subject}\r\n" +
            $"Content-Type: text/plain; charset=utf-8\r\n\r\n" +
            body;

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(email))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}

// ── Minimal no-op data store (we handle token storage in PostgreSQL) ──────────
internal sealed class NullDataStore : IDataStore
{
    public Task StoreAsync<T>(string key, T value) => Task.CompletedTask;
    public Task DeleteAsync<T>(string key)         => Task.CompletedTask;
    public Task<T> GetAsync<T>(string key)         => Task.FromResult(default(T)!);
    public Task ClearAsync()                        => Task.CompletedTask;
}