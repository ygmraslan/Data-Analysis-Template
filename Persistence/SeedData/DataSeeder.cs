using DataAnalysis.Domain.Entities.Identity;
using DataAnalysis.Domain.Entities.Permission;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Persistence.SeedData;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            await context.Database.MigrateAsync();

            if (!await context.Users.AnyAsync())
            {
                var adminUser = new User
                {
                    FirstName = configuration["SeedData:AdminFirstName"]!,
                    LastName = configuration["SeedData:AdminLastName"]!,
                    Email = configuration["SeedData:AdminEmail"]!,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(configuration["SeedData:AdminPassword"]!),
                    IsActive = true,
                    IsPasswordChangeRequired = false,
                    RoleId = RoleSeed.SuperAdminId,
                };

                await context.Users.AddAsync(adminUser);
                await context.SaveChangesAsync();
                logger.LogInformation("Admin user created successfully.");
            }

            // Yapılandırmadaki kurucu hesap her açılışta Süper Admin'e döndürülür;
            // böylece rol yanlışlıkla düşürülse bile panel sahipsiz kalmaz.
            var adminEmail = configuration["SeedData:AdminEmail"]!;
            var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == adminEmail);

            if (admin is not null && admin.RoleId != RoleSeed.SuperAdminId)
            {
                admin.RoleId = RoleSeed.SuperAdminId;
                await context.SaveChangesAsync();
                logger.LogInformation("Super admin role restored for {Email}.", adminEmail);
            }

            // Sıra önemli: ilk varsayılanlar "rolün hiç varsayılanı yoksa" yazılır.
            // Önce sistem izinleri oluşturulursa GrantToRoleIds ile verilen izin
            // (ör. Karlılık → Admin) rolü "varsayılanı var" gösterir ve Admin'in
            // Dashboard.*, Conversion.* gibi bütün ilk varsayılanları atlanırdı.
            await SeedInitialRoleDefaultsAsync(context, logger);
            await SeedSystemPermissionsAsync(context, logger);
            await ReportingSeed.SeedAsync(context, logger);
            await LogBackfill.RunAsync(context, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
        }
    }

    /// <summary>
    /// Kodun tanımladığı izinler yoksa oluşturulur. Yeni oluşan izin, tanımındaki
    /// rollerin varsayılanlarına da eklenir; var olan izinlere dokunulmaz.
    /// </summary>
    private static async Task SeedSystemPermissionsAsync(AppDbContext context, ILogger logger)
    {
        foreach (var def in PermissionSeed.SystemPermissions)
        {
            if (await context.Permissions.AnyAsync(p => p.Name == def.Name))
                continue;

            var module = await ResolveModuleAsync(context, def);

            var permission = new Permission
            {
                Module = module,
                Name = def.Name,
                Description = def.Description,
                Route = def.Route,
                IsActive = true,
                MinimumRoleId = def.MinimumRoleId,
                CreatedDate = DateTime.UtcNow,
            };
            await context.Permissions.AddAsync(permission);

            foreach (var roleId in def.GrantToRoleIds ?? Array.Empty<int>())
                await context.RolePermissions.AddAsync(new RolePermission
                {
                    RoleId = roleId,
                    Permission = permission,
                    CreatedDate = DateTime.UtcNow,
                });

            await context.SaveChangesAsync();
            logger.LogInformation("Permission {Permission} created.", def.Name);
        }
    }

    private static async Task<Module> ResolveModuleAsync(AppDbContext context, PermissionSeed.Definition def)
    {
        if (def.SameModuleAs is not null)
        {
            var sibling = await context.Permissions
                .Include(p => p.Module)
                .FirstOrDefaultAsync(p => p.Name == def.SameModuleAs);
            if (sibling is not null)
                return sibling.Module;
        }

        return await context.Modules.FirstOrDefaultAsync(m => m.Name == def.ModuleName)
            ?? (await context.Modules.AddAsync(new Module { Name = def.ModuleName })).Entity;
    }

    /// <summary>
    /// Rolün hiç varsayılan yetkisi yoksa ilk varsayılanlar bir kez yazılır.
    /// Rolün seviyesini aşan (MinimumRole'ü daha yüksek) izinler atlanır.
    /// </summary>
    private static async Task SeedInitialRoleDefaultsAsync(AppDbContext context, ILogger logger)
    {
        foreach (var (roleId, patterns) in PermissionSeed.InitialRoleDefaults)
        {
            if (await context.RolePermissions.AnyAsync(rp => rp.RoleId == roleId))
                continue;

            var role = await context.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role is null)
                continue;

            var candidates = await context.Permissions
                .Where(p => p.IsActive && p.MinimumRole.Level <= role.Level)
                .Select(p => new { p.Id, p.Name })
                .ToListAsync();

            var toGrant = candidates
                .Where(p => PermissionSeed.Matches(p.Name, patterns))
                .Select(p => new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = p.Id,
                    CreatedDate = DateTime.UtcNow,
                })
                .ToList();

            if (toGrant.Count == 0)
                continue;

            await context.RolePermissions.AddRangeAsync(toGrant);
            await context.SaveChangesAsync();
            logger.LogInformation("Initial default permissions seeded for role {Role}: {Count}.", role.Code, toGrant.Count);
        }
    }
}
