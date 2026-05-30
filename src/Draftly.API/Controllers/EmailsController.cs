namespace Draftly.API.Controllers;

using Draftly.Core.Interfaces;
using Draftly.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

[ApiController]
[Route("api/emails")]
[Authorize]
public class EmailsController : ControllerBase
{
    private readonly IGmailService _gmail;
    private readonly IUserRepository _users;
    private readonly TokenEncryptionService _encryption;

    public EmailsController(IGmailService gmail, IUserRepository users,
        TokenEncryptionService encryption)
    {
        _gmail = gmail;
        _users = users;
        _encryption = encryption;
    }

    /// <summary>Fetch unread emails from Gmail inbox</summary>
    [HttpGet("inbox")]
    public async Task<IActionResult> GetInbox([FromQuery] int maxResults = 10)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user = await _users.GetByIdAsync(userId)
            ?? throw new Exception("User not found");

        // Refresh token if expired
        var accessToken = user.TokenExpiresAt < DateTime.UtcNow
            ? await _gmail.RefreshAccessTokenAsync(_encryption.Decrypt(user.EncryptedRefreshToken))
            : _encryption.Decrypt(user.EncryptedAccessToken);

        var emails = await _gmail.FetchUnreadEmailsAsync(accessToken, maxResults);
        return Ok(emails);
    }
}