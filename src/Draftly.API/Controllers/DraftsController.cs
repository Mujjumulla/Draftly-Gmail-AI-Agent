namespace Draftly.API.Controllers;

using Draftly.Application.DTOs;
using Draftly.Application.Services;
using Draftly.Core.Interfaces;
using Draftly.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

[ApiController]
[Route("api/drafts")]
[Authorize]
public class DraftsController : ControllerBase
{
    private readonly DraftService _draftService;
    private readonly IUserRepository _users;
    private readonly TokenEncryptionService _encryption;

    public DraftsController(DraftService draftService, IUserRepository users,
        TokenEncryptionService encryption)
    {
        _draftService = draftService;
        _users = users;
        _encryption = encryption;
    }

    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    /// <summary>Generate an AI draft reply for an email</summary>
    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GenerateDraftRequest req)
    {
        var draft = await _draftService.GenerateDraftAsync(UserId, req);
        return CreatedAtAction(nameof(GetById), new { id = draft.Id }, draft);
    }

    /// <summary>Get all drafts for the authenticated user</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var drafts = await _draftService.GetUserDraftsAsync(UserId);
        return Ok(drafts);
    }

    /// <summary>Get a specific draft by ID</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var drafts = await _draftService.GetUserDraftsAsync(UserId);
        var draft = drafts.FirstOrDefault(d => d.Id == id);
        return draft == null ? NotFound() : Ok(draft);
    }

    /// <summary>Approve, edit, or reject a draft</summary>
    [HttpPatch("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDraftRequest req)
    {
        var draft = await _draftService.UpdateDraftAsync(UserId, id, req);
        return Ok(draft);
    }

    /// <summary>Send an approved draft via Gmail</summary>
    [HttpPost("{id}/send")]
    public async Task<IActionResult> Send(Guid id)
    {
        var user = await _users.GetByIdAsync(UserId)!;
        var accessToken = _encryption.Decrypt(user!.EncryptedAccessToken);
        var draft = await _draftService.SendDraftAsync(UserId, id, accessToken);
        return Ok(draft);
    }

    /// <summary>Get audit history for a draft</summary>
    [HttpGet("{id}/history")]
    public async Task<IActionResult> GetHistory(Guid id)
    {
        // Inject IDraftRepository directly here for audit logs
        return Ok(new { message = "See DraftAuditLog table for full history", draftId = id });
    }
}