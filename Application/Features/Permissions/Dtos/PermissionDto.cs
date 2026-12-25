namespace DataAnalysis.Application.Features.Permissions.Dtos;

public class PermissionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;

    /// <summary>Kişisel atama (kullanıcı görünümü) ya da rol varsayılanı (rol görünümü).</summary>
    public bool IsAssigned { get; set; }

    /// <summary>Kullanıcı görünümünde: izin rolünden geliyor (her yetkiye sahip rolde hepsi).</summary>
    public bool IsInherited { get; set; }

    /// <summary>Bu izne sahip olabilecek en düşük rol (Roles tablosu).</summary>
    public int MinimumRoleId { get; set; }
    public string MinimumRoleName { get; set; } = string.Empty;
    public int MinimumRoleLevel { get; set; }

    /// <summary>İsteği yapan kişi bu kutuyu değiştirebilir mi (rol uygunluğu ve kendi yetkisi).</summary>
    public bool CanChange { get; set; }
}
