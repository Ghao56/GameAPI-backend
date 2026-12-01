using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/classes")]
public sealed class ClassesController(ClassService classService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<ClassResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await classService.GetAllAsync());
}
