using System.Security.Claims;
using System.Text.Encodings.Web;
using GameApi.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GameApi.Services;

/// <summary>
/// Đọc cookie gh_session, băm SHA-256 rồi tìm trong bảng Sessions.
/// Còn hạn thì dựng User với claim NameIdentifier (Id tài khoản) và Name (tên đăng nhập).
/// </summary>
public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AppDbContext db) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Session";
    public const string CookieName = "gh_session";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(CookieName, out var token) || string.IsNullOrWhiteSpace(token))
            return AuthenticateResult.NoResult();

        var hash = SessionTokens.Hash(token);
        var now = DateTime.UtcNow;
        var session = await db.Sessions
            .Where(item => item.TokenHash == hash && item.ExpiresAt > now)
            .Select(item => new { item.AccountId, Username = item.Account!.Username })
            .SingleOrDefaultAsync();

        if (session is null)
            return AuthenticateResult.Fail("Phiên đăng nhập không hợp lệ hoặc đã hết hạn.");

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, session.AccountId.ToString()),
                new Claim(ClaimTypes.Name, session.Username)
            ],
            SchemeName);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
