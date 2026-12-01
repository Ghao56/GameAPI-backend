using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

public sealed record CreateCharacterRequest(
    [Required, StringLength(50, MinimumLength = 2)] string Name,
    [Required] int ClassId);

public sealed record UpdateCharacterRequest(
    [Required, StringLength(50, MinimumLength = 2)] string Name);

public sealed record CharacterResponse(
    int Id,
    string Name,
    int ClassId,
    string ClassName,
    int Level,
    int Hp,
    int Attack,
    int Defense,
    int AccountId);
