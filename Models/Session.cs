namespace GameApi.Models;

/// <summary>
/// Một phiên đăng nhập. Mã phiên gốc CHỈ nằm trong cookie của trình duyệt;
/// database chỉ lưu TokenHash = SHA-256(mã phiên) nên lộ database cũng không dùng lại được phiên.
/// </summary>
public sealed class Session
{
    public int Id { get; set; }
    public required string TokenHash { get; set; }
    public int AccountId { get; set; }
    public Account? Account { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
}
