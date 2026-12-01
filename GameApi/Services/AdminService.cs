using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public enum AdminTopupActionStatus
{
    Ok,
    NotFound,
    AlreadyProcessed
}

public sealed record AdminTopupActionResult(AdminTopupActionStatus Status, AdminTopupResponse? Order);

public sealed class AdminService(AppDbContext db)
{
    public async Task<List<AdminTopupResponse>> GetTopupsAsync(TopupStatus? status)
    {
        var query = db.TopupOrders
            .AsNoTracking()
            .Include(order => order.Account)
            .Include(order => order.Package)
            .AsQueryable();

        if (status is not null)
            query = query.Where(order => order.Status == status.Value);

        query = status == TopupStatus.Pending
            ? query.OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
            : query.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id);

        var orders = await query.ToListAsync();
        return orders.Select(ToResponse).ToList();
    }

    public async Task<AdminTopupActionResult> ApproveAsync(int orderId, int adminId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var order = await db.TopupOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == orderId);
        if (order is null)
            return new AdminTopupActionResult(AdminTopupActionStatus.NotFound, null);

        var now = DateTime.UtcNow;
        var updatedRows = await db.TopupOrders
            .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Approved)
                .SetProperty(item => item.ProcessedAt, now)
                .SetProperty(item => item.ProcessedById, adminId));
        if (updatedRows == 0)
            return new AdminTopupActionResult(AdminTopupActionStatus.AlreadyProcessed, null);

        await db.Accounts
            .Where(account => account.Id == order.AccountId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(account => account.Balance, account => account.Balance + order.XuReceived));

        await transaction.CommitAsync();

        var approved = await LoadTopupAsync(orderId);
        return new AdminTopupActionResult(AdminTopupActionStatus.Ok, ToResponse(approved));
    }

    public async Task<AdminTopupActionResult> RejectAsync(int orderId, int adminId, string note)
    {
        var exists = await db.TopupOrders.AsNoTracking().AnyAsync(item => item.Id == orderId);
        if (!exists)
            return new AdminTopupActionResult(AdminTopupActionStatus.NotFound, null);

        var now = DateTime.UtcNow;
        var updatedRows = await db.TopupOrders
            .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Rejected)
                .SetProperty(item => item.Note, note)
                .SetProperty(item => item.ProcessedAt, now)
                .SetProperty(item => item.ProcessedById, adminId));
        if (updatedRows == 0)
            return new AdminTopupActionResult(AdminTopupActionStatus.AlreadyProcessed, null);

        var rejected = await LoadTopupAsync(orderId);
        return new AdminTopupActionResult(AdminTopupActionStatus.Ok, ToResponse(rejected));
    }

    public async Task<List<AdminAccountResponse>> GetAccountsAsync()
    {
        var rows = await db.Accounts
            .AsNoTracking()
            .OrderBy(account => account.Id)
            .Select(account => new
            {
                account.Id,
                account.Username,
                Role = account.Role!.Name,
                account.AccountCode,
                account.Balance,
                CharacterCount = account.Characters.Count,
                account.CreatedAt
            })
            .ToListAsync();

        return rows.Select(row => new AdminAccountResponse(
            row.Id,
            row.Username,
            row.Role,
            row.AccountCode,
            row.Balance,
            row.CharacterCount,
            DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc))).ToList();
    }

    public async Task<List<AdminCharacterResponse>> GetCharactersAsync()
    {
        var characters = await db.Characters
            .AsNoTracking()
            .Include(character => character.Class)
            .Include(character => character.Account)
            .OrderBy(character => character.Id)
            .ToListAsync();

        return characters.Select(character => new AdminCharacterResponse(
            character.Id,
            character.Name,
            character.ClassId,
            character.Class!.Name,
            character.Level,
            character.Hp,
            character.Attack,
            character.Defense,
            character.AccountId,
            character.Account!.Username)).ToList();
    }

    public async Task<bool> DeleteCharacterAsync(int characterId)
    {
        var character = await db.Characters.FindAsync(characterId);
        if (character is null)
            return false;

        db.Characters.Remove(character);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task<TopupOrder> LoadTopupAsync(int orderId) =>
        await db.TopupOrders
            .AsNoTracking()
            .Include(order => order.Account)
            .Include(order => order.Package)
            .SingleAsync(order => order.Id == orderId);

    private static AdminTopupResponse ToResponse(TopupOrder order) =>
        new(order.Id,
            order.AccountId,
            order.Account!.Username,
            order.Account.AccountCode,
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
