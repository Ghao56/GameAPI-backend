using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

public sealed record TopupPackageResponse(
    int Id,
    string Name,
    int Price,
    int Xu,
    int BonusXu,
    int TotalXu);

public sealed record TopupOrderResponse(
    int Id,
    int PackageId,
    string PackageName,
    int Amount,
    int XuReceived,
    string TransferContent,
    string Status,
    string? Note,
    DateTime CreatedAt,
    DateTime? ProcessedAt);

public sealed record CreateTopupRequest([Required] int PackageId);
