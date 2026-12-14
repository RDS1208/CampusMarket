using CampusMarket.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Models
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider services, IConfigurationSection? demoUsers)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            await using var transaction = await db.Database.BeginTransactionAsync();

            foreach (var role in new[] { RoleNames.User, RoleNames.Seller, RoleNames.Admin })
            {
                if (await roles.RoleExistsAsync(role))
                    continue;

                var identityRole = new IdentityRole(role);
                EnsureSucceeded(await roles.CreateAsync(identityRole));

                if (role == RoleNames.User)
                {
                    // Accounts created before roles were enabled receive their initial role once.
                    var existingUserIds = await db.Users
                        .Where(user => !db.UserRoles.Any(membership => membership.UserId == user.Id))
                        .Select(user => user.Id)
                        .ToListAsync();
                    db.UserRoles.AddRange(existingUserIds.Select(userId => new IdentityUserRole<string>
                    {
                        UserId = userId,
                        RoleId = identityRole.Id
                    }));
                    await db.SaveChangesAsync();
                }
            }

            if (demoUsers != null)
            {
                await CreateDemoUserAsync(users, "user@campusmarket.test", RoleNames.User, demoUsers["UserPassword"]);
                await CreateDemoUserAsync(users, "seller@campusmarket.test", RoleNames.Seller, demoUsers["SellerPassword"]);
                await CreateDemoUserAsync(users, "admin@campusmarket.test", RoleNames.Admin, demoUsers["AdminPassword"]);
            }

            await transaction.CommitAsync();
        }

        private static async Task CreateDemoUserAsync(
            UserManager<ApplicationUser> users, string email, string role, string? password)
        {
            if (string.IsNullOrWhiteSpace(password) || await users.FindByNameAsync(email) != null)
                return;

            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            EnsureSucceeded(await users.CreateAsync(user, password));
            var roles = role == RoleNames.Seller
                ? new[] { RoleNames.User, RoleNames.Seller }
                : new[] { role };

            EnsureSucceeded(await users.AddToRolesAsync(user, roles));
        }

        private static void EnsureSucceeded(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
            }
        }
    }
}
