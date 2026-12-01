using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Models;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminController(AdminService adminService) : ControllerBase
{
    [HttpGet("topups")]
    [ProducesResponseType<List<AdminTopupResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTopups([FromQuery] TopupStatus? status) =>
        Ok(await adminService.GetTopupsAsync(status));

    [HttpPut("topups/{id:int}/approve")]
    [ProducesResponseType<AdminTopupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
            return Unauthorized();

        var result = await adminService.ApproveAsync(id, adminId);
        return result.Status switch
        {
            AdminTopupActionStatus.NotFound => NotFound(new { message = "Không tìm thấy đơn nạp" }),
            AdminTopupActionStatus.AlreadyProcessed => Conflict(new { message = "Đơn đã được xử lý trước đó" }),
            _ => Ok(result.Order)
        };
    }

    [HttpPut("topups/{id:int}/reject")]
    [ProducesResponseType<AdminTopupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(int id, RejectTopupRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
            return Unauthorized();

        var result = await adminService.RejectAsync(id, adminId, request.Note);
        return result.Status switch
        {
            AdminTopupActionStatus.NotFound => NotFound(new { message = "Không tìm thấy đơn nạp" }),
            AdminTopupActionStatus.AlreadyProcessed => Conflict(new { message = "Đơn đã được xử lý trước đó" }),
            _ => Ok(result.Order)
        };
    }

    [HttpGet("accounts")]
    [ProducesResponseType<List<AdminAccountResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAccounts() => Ok(await adminService.GetAccountsAsync());

    [HttpGet("characters")]
    [ProducesResponseType<List<AdminCharacterResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCharacters() => Ok(await adminService.GetCharactersAsync());

    [HttpDelete("characters/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCharacter(int id)
    {
        var deleted = await adminService.DeleteCharacterAsync(id);
        return deleted
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy nhân vật" });
    }
}
