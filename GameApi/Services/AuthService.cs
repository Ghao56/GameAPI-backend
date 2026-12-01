using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GameApi.Services;

public sealed class AuthService(AppDbContext db, IConfiguration configuration)
{
    private const string AccountCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private readonly PasswordHasher<Account> passwordHasher = new();

    public async Task<AccountResponse?> RegisterAsync(RegisterRequest request)
    {
        if (await db.Accounts.AnyAsync(account => account.Username == request.Username))
            return null;

        var account = new Account
        {
            Username = request.Username,
            PasswordHash = string.Empty,
            AccountCode = await GenerateAccountCodeAsync(),
            RoleId = 2,
            Balance = 0
        };
        account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return new AccountResponse(account.Id, account.Username, account.AccountCode);
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var account = await db.Accounts
            .Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.Username == request.Username);
        if (account is null || passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return null;

        var role = account.Role!.Name;
        var keyText = configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Username),
                new Claim(ClaimTypes.Role, role)
            ],
            expires: DateTime.UtcNow.AddDays(1),
            signingCredentials: credentials);

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), account.Username, role);
    }

    public async Task EnsureAdminAsync()
    {
        if (await db.Accounts.AnyAsync(account => account.RoleId == 1))
            return;

        var username = configuration["SeedAdmin:Username"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return;

        if (await db.Accounts.AnyAsync(account => account.Username == username))
            return;

        var admin = new Account
        {
            Username = username,
            PasswordHash = string.Empty,
            AccountCode = await GenerateAccountCodeAsync(),
            RoleId = 1,
            Balance = 0
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);
        db.Accounts.Add(admin);
        await db.SaveChangesAsync();
    }

    private async Task<string> GenerateAccountCodeAsync()
    {
        while (true)
        {
            var code = "GA" + string.Concat(Enumerable.Range(0, 6)
                .Select(_ => AccountCodeAlphabet[RandomNumberGenerator.GetInt32(AccountCodeAlphabet.Length)]));
            if (!await db.Accounts.AnyAsync(account => account.AccountCode == code))
                return code;
        }
    }
}
