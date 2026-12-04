using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public enum CreateTopupStatus
{
    Ok,
    PackageNotFound,
    PendingExists
}

public enum CancelTopupStatus
{
    Ok,
    NotFound,
    NotPending
}

public sealed class TopupService(AppDbContext db)
{
    public async Task<List<TopupPackageResponse>> GetPackagesAsync() =>
        await db.TopupPackages
            .AsNoTracking()
            .Where(package => package.IsActive)
            .OrderBy(package => package.Price)
            .Select(package => new TopupPackageResponse(
                package.Id,
                package.Name,
                package.Price,
                package.Xu,
                package.BonusXu,
                package.Xu + package.BonusXu))
            .ToListAsync();

    public async Task<List<TopupOrderResponse>> GetMineAsync(int accountId)
    {
        var orders = await db.TopupOrders
            .AsNoTracking()
            .Include(order => order.Package)
            .Where(order => order.AccountId == accountId)
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .ToListAsync();
        return orders.Select(ToResponse).ToList();
    }

    public async Task<(CreateTopupStatus Status, TopupOrderResponse? Order)> CreateAsync(int accountId, CreateTopupRequest request)
    {
        var package = await db.TopupPackages
            .FirstOrDefaultAsync(item => item.Id == request.PackageId && item.IsActive);
        if (package is null)
            return (CreateTopupStatus.PackageNotFound, null);

        if (await db.TopupOrders.AnyAsync(order => order.AccountId == accountId && order.Status == TopupStatus.Pending))
            return (CreateTopupStatus.PendingExists, null);

        var accountCode = await db.Accounts
            .Where(account => account.Id == accountId)
            .Select(account => account.AccountCode)
            .SingleAsync();

        var order = new TopupOrder
        {
            AccountId = accountId,
            PackageId = package.Id,
            Package = package,
            Amount = package.Price,
            XuReceived = package.Xu + package.BonusXu,
            TransferContent = accountCode,
            Status = TopupStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.TopupOrders.Add(order);
        await db.SaveChangesAsync();
        return (CreateTopupStatus.Ok, ToResponse(order));
    }

    public async Task<(CancelTopupStatus Status, TopupOrderResponse? Order)> CancelAsync(int accountId, int orderId)
    {
        var exists = await db.TopupOrders
            .AsNoTracking()
            .AnyAsync(item => item.Id == orderId && item.AccountId == accountId);
        if (!exists)
            return (CancelTopupStatus.NotFound, null);

        var now = DateTime.UtcNow;
        var updatedRows = await db.TopupOrders
            .Where(item => item.Id == orderId && item.AccountId == accountId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Cancelled)
                .SetProperty(item => item.ProcessedAt, now));
        if (updatedRows == 0)
            return (CancelTopupStatus.NotPending, null);

        var order = await db.TopupOrders
            .AsNoTracking()
            .Include(item => item.Package)
            .SingleAsync(item => item.Id == orderId);
        return (CancelTopupStatus.Ok, ToResponse(order));
    }

    private static TopupOrderResponse ToResponse(TopupOrder order) =>
        new(order.Id,
            order.PackageId,
            order.Package!.Name,
            order.Amount,
            order.XuReceived,
            order.TransferContent,
            order.Status.ToString(),
            order.Note,
            DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
            order.ProcessedAt is null ? null : DateTime.SpecifyKind(order.ProcessedAt.Value, DateTimeKind.Utc));
}
