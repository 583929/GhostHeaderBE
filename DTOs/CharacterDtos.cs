using System.ComponentModel.DataAnnotations;
using GameApi.Models;

namespace GameApi.DTOs;

// Lưu ý: request dùng class + thuộc tính (giống AuthDtos) thay vì record có tham số.
// Với record tham số, ASP.NET MVC chỉ đọc attribute đặt trên tham số constructor,
// nên các attribute dạng [property: StringLength(...)] bị bỏ qua khi validate.

public sealed class CreateCharacterRequest
{
    [Required(ErrorMessage = "Tên nhân vật là bắt buộc.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên nhân vật phải từ 2 đến 50 ký tự.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Warrior, Mage hoặc Archer (không phân biệt hoa / thường).
    /// Bỏ trống thì nhân vật nhận lớp mặc định Adventurer như ASM 1.
    /// </summary>
    [PlayableClass]
    public string? Class { get; set; }
}

public sealed class UpdateCharacterRequest
{
    [Required(ErrorMessage = "Tên nhân vật là bắt buộc.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên nhân vật phải từ 2 đến 50 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lớp nhân vật là bắt buộc.")]
    [StringLength(30, MinimumLength = 1, ErrorMessage = "Lớp nhân vật phải từ 1 đến 30 ký tự.")]
    public string Class { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cấp là bắt buộc.")]
    [Range(1, 100, ErrorMessage = "Cấp phải từ 1 đến 100.")]
    public int? Level { get; set; }

    [Required(ErrorMessage = "HP là bắt buộc.")]
    [Range(0, 100000, ErrorMessage = "HP phải từ 0 đến 100000.")]
    public int? Hp { get; set; }
}

public sealed record CharacterResponse(int Id, string Name, string Class, int Level, int Hp, int AccountId);

/// <summary>Chỉ chấp nhận null (không gửi) hoặc một lớp trong <see cref="CharacterClasses.Playable"/>.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PlayableClassAttribute : ValidationAttribute
{
    public PlayableClassAttribute()
        : base($"Lớp nhân vật phải là một trong: {string.Join(", ", CharacterClasses.Playable)}.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is string text && CharacterClasses.Normalize(text) is not null);
}
