using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Authorize]
[Route("api/topups")]
public sealed class TopupsController(TopupService topupService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<TopupOrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        return Ok(await topupService.GetMineAsync(accountId));
    }

    [HttpPost]
    [ProducesResponseType<TopupOrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateTopupRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var (status, order) = await topupService.CreateAsync(accountId, request);
        return status switch
        {
            CreateTopupStatus.PackageNotFound => BadRequest(new { message = "Gói nạp không tồn tại hoặc đã ngừng bán" }),
            CreateTopupStatus.PendingExists => Conflict(new { message = "Bạn đang có đơn nạp chờ duyệt. Hãy chờ admin xử lý hoặc hủy đơn đó." }),
            _ => StatusCode(StatusCodes.Status201Created, order)
        };
    }

    [HttpPut("{id:int}/cancel")]
    [ProducesResponseType<TopupOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var (status, order) = await topupService.CancelAsync(accountId, id);
        return status switch
        {
            CancelTopupStatus.NotFound => NotFound(new { message = "Không tìm thấy đơn nạp của bạn" }),
            CancelTopupStatus.NotPending => Conflict(new { message = "Đơn này đã được xử lý, không hủy được" }),
            _ => Ok(order)
        };
    }
}
