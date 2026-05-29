using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using time_banking.Models;
using time_banking.Options;

namespace time_banking.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var options = services.GetRequiredService<IOptions<AdminSeedOptions>>().Value;

        var roles = new[] { "Admin", "Member" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminUser = await userManager.FindByEmailAsync(options.Email);
        if (adminUser is null)
        {
            adminUser = new AppUser
            {
                UserName = options.Email,
                Email = options.Email,
                EmailConfirmed = true,
                FirstName = options.FirstName,
                LastName = options.LastName,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(adminUser, options.Password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(x => x.Description));
                throw new InvalidOperationException($"Failed to create admin user: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        if (!await userManager.IsInRoleAsync(adminUser, "Member"))
        {
            await userManager.AddToRoleAsync(adminUser, "Member");
        }
    }
}
