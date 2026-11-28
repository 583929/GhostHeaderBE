using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

/// <summary>Kết quả đăng nhập đúng: mã phiên gốc chỉ đi tới cookie, không bao giờ vào database hay body.</summary>
public sealed record LoginResult(string Username, string SessionToken, DateTimeOffset ExpiresAt);

public sealed class AuthService(AppDbContext db)
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(1);

    private readonly PasswordHasher<Account> passwordHasher = new();

    public async Task<AccountResponse?> RegisterAsync(RegisterRequest request)
    {
        if (await db.Accounts.AnyAsync(account => account.Username == request.Username))
            return null;

        var account = new Account { Username = request.Username, PasswordHash = string.Empty };
        account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return new AccountResponse(account.Id, account.Username);
    }

    public async Task<LoginResult?> LoginAsync(LoginRequest request)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Username == request.Username);
        if (account is null || passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return null;

        var now = DateTime.UtcNow;
        var expiresAt = now + SessionLifetime;

        // Dọn các phiên đã hết hạn của tài khoản này cho bảng không phình ra.
        var expired = await db.Sessions.Where(item => item.AccountId == account.Id && item.ExpiresAt <= now).ToListAsync();
        db.Sessions.RemoveRange(expired);

        var token = SessionTokens.Generate();
        db.Sessions.Add(new Session
        {
            TokenHash = SessionTokens.Hash(token),
            AccountId = account.Id,
            CreatedAt = now,
            ExpiresAt = expiresAt
        });
        await db.SaveChangesAsync();

        return new LoginResult(account.Username, token, new DateTimeOffset(expiresAt, TimeSpan.Zero));
    }

    /// <summary>Đăng xuất: xóa phiên khỏi database nên mã trong cookie (kể cả bị chép đi) hết tác dụng ngay.</summary>
    public async Task LogoutAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return;

        var hash = SessionTokens.Hash(token);
        var session = await db.Sessions.SingleOrDefaultAsync(item => item.TokenHash == hash);
        if (session is null) return;

        db.Sessions.Remove(session);
        await db.SaveChangesAsync();
    }
}
