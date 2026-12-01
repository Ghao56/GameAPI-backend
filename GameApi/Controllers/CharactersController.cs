using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Authorize]
[Route("api/characters")]
public sealed class CharactersController(CharacterService characterService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateCharacterRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var character = await characterService.CreateAsync(accountId, request);
        return character is null
            ? BadRequest(new { message = "Lớp nhân vật không tồn tại" })
            : StatusCode(StatusCodes.Status201Created, character);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, UpdateCharacterRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var character = await characterService.UpdateAsync(accountId, id, request);
        return character is null
            ? NotFound(new { message = "Không tìm thấy nhân vật của bạn" })
            : Ok(character);
    }

    [HttpGet]
    [ProducesResponseType<List<CharacterResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        return Ok(await characterService.GetMineAsync(accountId));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var deleted = await characterService.DeleteAsync(accountId, id);
        return deleted
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy nhân vật của bạn" });
    }

    [HttpPost("{id:int}/level-up")]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LevelUp(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var (status, character) = await characterService.LevelUpAsync(accountId, id);
        return status switch
        {
            LevelUpStatus.NotFound => NotFound(new { message = "Không tìm thấy nhân vật của bạn" }),
            LevelUpStatus.MaxLevel => Conflict(new { message = "Nhân vật đã đạt cấp tối đa (100)" }),
            _ => Ok(character)
        };
    }
}
