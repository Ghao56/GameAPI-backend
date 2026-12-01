using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/topup-packages")]
public sealed class TopupPackagesController(TopupService topupService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<TopupPackageResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await topupService.GetPackagesAsync());
}
