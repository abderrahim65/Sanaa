using Microsoft.AspNetCore.Identity;
using SANAA.Api.Domain;

namespace SANAA.Api.Infrastructure;

public static class IdentitySeeder
{
    private static readonly (string Role, string Email, string DisplayName, string Password)[] DemoUsers =
    [
        ("Client", "client@sanaa.local", "Client SANAA", "Client!123"),
        ("Artisan", "artisan@sanaa.local", "Artisan SANAA", "Artisan!123"),
        ("Admin", "admin@sanaa.local", "Admin SANAA", "Admin!123")
    ];

    public static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        foreach (var roleName in new[] { "Client", "Artisan", "Admin" })
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            EnsureSucceeded(roleResult, $"Could not create the '{roleName}' role.");
        }
    }

    public static async Task SeedDevelopmentUsersAsync(
        UserManager<AppUser> userManager)
    {
        foreach (var (role, email, displayName, password) in DemoUsers)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
            {
                continue;
            }

            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, $"Could not seed the '{role}' demo user.");

            var roleResult = await userManager.AddToRoleAsync(user, role);
            EnsureSucceeded(roleResult, $"Could not assign the '{role}' demo role.");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
