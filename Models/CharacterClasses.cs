namespace GameApi.Models;

/// <summary>
/// Danh sách lớp nhân vật mà người chơi được chọn khi tạo nhân vật.
/// Cột Class trong database vẫn là chuỗi (tối đa 30 ký tự) nên không cần migration mới.
/// </summary>
public static class CharacterClasses
{
    public const string Warrior = "Warrior";
    public const string Mage = "Mage";
    public const string Archer = "Archer";

    /// <summary>Lớp mặc định khi client không gửi Class (giữ hành vi của ASM 1).</summary>
    public const string Default = "Adventurer";

    public static IReadOnlyList<string> Playable { get; } = [Warrior, Mage, Archer];

    /// <summary>
    /// Trả về tên lớp chuẩn (đúng chữ hoa / thường) nếu hợp lệ, ngược lại trả về null.
    /// Ví dụ: "mage" hoặc " Mage " đều thành "Mage".
    /// </summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return Playable.FirstOrDefault(name => string.Equals(name, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
