namespace Draftly.API.Controllers;

using Draftly.Application.DTOs;
using Draftly.Core.Interfaces;
using Draftly.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IGmailService _gmail;
    private readonly IUserRepository _users;
    private readonly TokenEncryptionService _encryption;
    private readonly IConfiguration _config;

    public AuthController(IGmailService gmail, IUserRepository users,
        TokenEncryptionService encryption, IConfiguration config)
    {
        _gmail = gmail;
        _users = users;
        _encryption = encryption;
        _config = config;
    }

    /// <summary>Get Gmail OAuth2 authorization URL</summary>
    [HttpGet("gmail/url")]
    public async Task<IActionResult> GetAuthUrl()
    {
        var url = await _gmail.GetAuthorizationUrlAsync();
        return Ok(new { url });
    }

    /// <summary>Exchange OAuth2 code for tokens and login/register user</summary>
    [HttpPost("gmail/callback")]
    public async Task<IActionResult> Callback([FromBody] string code)
    {
        var tokenResult = await _gmail.ExchangeCodeForTokensAsync(code);

        var user = await _users.GetByEmailAsync(tokenResult.Email);
        if (user == null)
        {
            user = await _users.CreateAsync(new Core.Entities.User
            {
                Email = tokenResult.Email,
                Name = tokenResult.Name,
                EncryptedAccessToken = _encryption.Encrypt(tokenResult.AccessToken),
                EncryptedRefreshToken = _encryption.Encrypt(tokenResult.RefreshToken),
                TokenExpiresAt = tokenResult.ExpiresAt
            });
        }
        else
        {
            user.EncryptedAccessToken = _encryption.Encrypt(tokenResult.AccessToken);
            user.EncryptedRefreshToken = _encryption.Encrypt(tokenResult.RefreshToken);
            user.TokenExpiresAt = tokenResult.ExpiresAt;
            await _users.UpdateAsync(user);
        }

        var jwt = GenerateJwt(user.Id, user.Email);
        return Ok(new AuthResponse(jwt, user.Email, user.Name, user.Id));
    }

    private string GenerateJwt(Guid userId, string email)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: new[] {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Email, email)
            },
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}