using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Application.Features.Permissions.Dtos;

/// <summary>Roles tablosundaki bir rol.</summary>
public class RoleDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public bool HasAllPermissions { get; set; }
    public bool IsDefault { get; set; }
    public string? Description { get; set; }

    public static RoleDto From(Role role) => new()
    {
        Id = role.Id,
        Code = role.Code,
        Name = role.Name,
        Level = role.Level,
        HasAllPermissions = role.HasAllPermissions,
        IsDefault = role.IsDefault,
        Description = role.Description,
    };
}
