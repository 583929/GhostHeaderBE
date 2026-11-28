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
    private const string NotFoundMessage = "Không tìm thấy nhân vật của bạn";

    // Lab 5 – Bước 1: xem danh sách nhân vật của mình. Chưa có nhân vật thì vẫn 200 + [].
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CharacterResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine()
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(await characterService.GetMineAsync(accountId));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var character = await characterService.GetByIdAsync(accountId, id);
        return character is null ? NotFound(new { message = NotFoundMessage }) : Ok(character);
    }

    [HttpPost]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(CreateCharacterRequest request)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var character = await characterService.CreateAsync(accountId, request);
        return StatusCode(StatusCodes.Status201Created, character);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<CharacterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, UpdateCharacterRequest request)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var character = await characterService.UpdateAsync(accountId, id, request);
        return character is null
            ? NotFound(new { message = NotFoundMessage })
            : Ok(character);
    }

    // Lab 5 – Bước 2: xóa nhân vật. 204 không có body; sai Id hoặc nhân vật của người khác đều 404.
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var deleted = await characterService.DeleteAsync(accountId, id);
        return deleted
            ? NoContent()
            : NotFound(new { message = NotFoundMessage });
    }

    // Id tài khoản luôn lấy từ token (claim NameIdentifier), không bao giờ nhận từ query/body.
    private bool TryGetAccountId(out int accountId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId);
}
