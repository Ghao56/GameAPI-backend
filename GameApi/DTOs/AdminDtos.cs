using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

public sealed record AdminTopupResponse(
    int Id,
    int AccountId,
    string Username,
    string AccountCode,
    int PackageId,
    string PackageName,
    int Amount,
    int XuReceived,
    string TransferContent,
    string Status,
    string? Note,
    DateTime CreatedAt,
    DateTime? ProcessedAt);

public sealed record AdminAccountResponse(
    int Id,
    string Username,
    string Role,
    string AccountCode,
    int Balance,
    int CharacterCount,
    DateTime CreatedAt);

public sealed record AdminCharacterResponse(
    int Id,
    string Name,
    int ClassId,
    string ClassName,
    int Level,
    int Hp,
    int Attack,
    int Defense,
    int AccountId,
    string OwnerUsername);

public sealed record RejectTopupRequest(
    [Required, StringLength(255, MinimumLength = 3)] string Note);
