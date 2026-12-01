using GameApi.Data;
using GameApi.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public enum ChangePasswordStatus
{
    Ok,
    NotFound,
    WrongPassword
}

public sealed class AccountService(AppDbContext db)
{
    private readonly PasswordHasher<Models.Account> passwordHasher = new();

    public async Task<MeResponse?> GetMeAsync(int accountId)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Id == accountId);
        if (account is null)
            return null;

        return new MeResponse(
            account.Id,
            account.Username,
            account.Role!.Name,
            account.AccountCode,
            account.Balance,
            DateTime.SpecifyKind(account.CreatedAt, DateTimeKind.Utc));
    }

    public async Task<ChangePasswordStatus> ChangePasswordAsync(int accountId, ChangePasswordRequest request)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId);
        if (account is null)
            return ChangePasswordStatus.NotFound;

        if (passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return ChangePasswordStatus.WrongPassword;

        account.PasswordHash = passwordHasher.HashPassword(account, request.NewPassword);
        await db.SaveChangesAsync();
        return ChangePasswordStatus.Ok;
    }
}
