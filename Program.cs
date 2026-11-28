using GameApi.Data;
using GameApi.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

// Tên chính sách CORS cho web Next.js (Lab 5 – Bước 3).
const string FrontendCorsPolicy = "fe";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Game API", Version = "v1" });
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured. Run .\\run-local.ps1 or set ConnectionStrings__Default in the API process environment.");
if (string.IsNullOrEmpty(new MySqlConnector.MySqlConnectionStringBuilder(connectionString).Password))
    throw new InvalidOperationException("MySQL password is missing. Run .\\run-local.ps1 or set ConnectionStrings__Default in the API process environment.");
var serverVersion = new MySqlServerVersion(new Version(8, 0, 0));
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, serverVersion));
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CharacterService>();

// Xác thực bằng cookie phiên: băm SHA-256 mã trong cookie rồi tra bảng Sessions (xem SessionAuthenticationHandler).
builder.Services
    .AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();

// CORS: chỉ cho đúng origin của web (mặc định http://localhost:3000), đọc từ appsettings.json
// mục "Cors:AllowedOrigins". Dấu "/" ở cuối bị bỏ đi vì origin không bao giờ có dấu này.
var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:3000"])
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Where(origin => origin.Length > 0)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
if (allowedOrigins.Length == 0 || allowedOrigins.Contains("*"))
    throw new InvalidOperationException("Cors:AllowedOrigins phải ghi đúng origin của web (ví dụ http://localhost:3000), không dùng \"*\".");

builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials())); // bắt buộc để trình duyệt gửi/nhận cookie giữa cổng 3000 và 5254

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();
// UseCors phải đứng trước UseAuthentication / UseAuthorization để request OPTIONS (preflight)
// được trả lời trước khi bị kiểm tra token.
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
