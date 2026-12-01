using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Authorize]
[Route("api/accounts")]
public sealed class AccountsController(AccountService accountService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var account = await accountService.GetMeAsync(accountId);
        return account is null
            ? NotFound(new { message = "Không tìm thấy tài khoản" })
            : Ok(account);
    }

    [HttpPut("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var status = await accountService.ChangePasswordAsync(accountId, request);
        return status switch
        {
            ChangePasswordStatus.Ok => NoContent(),
            ChangePasswordStatus.WrongPassword => BadRequest(new { message = "Mật khẩu hiện tại không đúng" }),
            _ => NotFound(new { message = "Không tìm thấy tài khoản" })
        };
    }
}
