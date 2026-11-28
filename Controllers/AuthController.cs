using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var account = await authService.RegisterAsync(request);
        return account is null
            ? Conflict(new { message = "Tên đăng nhập đã tồn tại" })
            : StatusCode(StatusCodes.Status201Created, account);
    }

    // Đăng nhập đúng: mã phiên đi vào cookie HttpOnly (JavaScript của web không đọc được), body chỉ có username.
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result is null)
            return Unauthorized(new { message = "Sai tên đăng nhập hoặc mật khẩu" });

        Response.Cookies.Append(SessionAuthenticationHandler.CookieName, result.SessionToken, CookieSettings(result.ExpiresAt));
        return Ok(new LoginResponse(result.Username));
    }

    // Cho web biết "tôi đang là ai": JavaScript không đọc được cookie nên phải hỏi API. 401 = chưa đăng nhập / hết hạn.
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Me()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        return Ok(new AccountResponse(accountId, User.FindFirstValue(ClaimTypes.Name) ?? string.Empty));
    }

    // Xóa phiên trong database rồi xóa cookie. Không cần đăng nhập để gọi (cookie cũ hỏng vẫn dọn được).
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        Request.Cookies.TryGetValue(SessionAuthenticationHandler.CookieName, out var token);
        await authService.LogoutAsync(token);

        Response.Cookies.Delete(SessionAuthenticationHandler.CookieName, CookieSettings(null));
        return NoContent();
    }

    // HttpOnly: JavaScript không đọc được. Lax: không bị gửi kèm khi trang web khác (khác "site") gọi tới.
    // Secure chỉ bật khi API chạy HTTPS (localhost dùng http nên phải tắt).
    private CookieOptions CookieSettings(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        IsEssential = true,
        Expires = expires
    };
}
