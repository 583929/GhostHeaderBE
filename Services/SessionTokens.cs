using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace GameApi.Services;

public static class SessionTokens
{
    // 32 byte ngẫu nhiên từ bộ sinh số an toàn (256 bit), mã hóa base64url để đặt vào cookie.
    public static string Generate() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    // Băm 1 chiều SHA-256 → 64 ký tự hex. Mã đã đủ ngẫu nhiên nên không cần salt hay băm chậm.
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
