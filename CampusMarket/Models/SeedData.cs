using CampusMarket.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Models
{
    public static class SeedData
    {
        // Imagine PNG validă minimală pentru anunțurile de seed (poți înlocui fișierele în App_Data/ProductImages cu poze reale)
        private static readonly byte[] PlaceholderPngBytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        public static async Task InitializeAsync(IServiceProvider services, IConfigurationSection? demoUsers)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var env = services.GetRequiredService<IWebHostEnvironment>();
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

            // 1. Seed minim 3 categorii realiste (fără duplicate la repornire)
            var defaultCategories = new[]
            {
                "Manuale și cursuri",
                "Electronice",
                "Mobilier de cămin"
            };

            foreach (var categoryName in defaultCategories)
            {
                if (!await db.Categories.AnyAsync(c => c.Name == categoryName))
                {
                    db.Categories.Add(new Category { Name = categoryName });
                }
            }
            await db.SaveChangesAsync();

            // 2. Seed minim 5 anunțuri realiste aprobate (dacă nu există încă niciun anunț)
            var seller = await users.FindByNameAsync("seller@campusmarket.test");
            if (seller != null && !await db.Products.AnyAsync())
            {
                var manuale = await db.Categories.FirstAsync(c => c.Name == "Manuale și cursuri");
                var electronice = await db.Categories.FirstAsync(c => c.Name == "Electronice");
                var mobilier = await db.Categories.FirstAsync(c => c.Name == "Mobilier de cămin");

                var seedProducts = new List<Product>
                {
                    new()
                    {
                        Title = "Calculator științific Casio fx-991EX",
                        Description = "Calculator științific ideal pentru examenele de matematică, fizică și inginerie. Funcționează impecabil, are capac de protecție inclus.",
                        ImagePath = EnsureSeedImage(env, "seed-calculator.png"),
                        Price = 95.00m,
                        Stock = 2,
                        Condition = ProductCondition.CaNou,
                        Status = ProductStatus.Approved,
                        CategoryId = electronice.Id,
                        SellerId = seller.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-5)
                    },
                    new()
                    {
                        Title = "Manual Algoritmi și Structuri de Date",
                        Description = "Manual universitar complet cu exerciții rezolvate în C++ și C#. Fără pagini rupte, câteva notițe discrete cu creionul.",
                        ImagePath = EnsureSeedImage(env, "seed-manual-asd.png"),
                        Price = 45.00m,
                        Stock = 3,
                        Condition = ProductCondition.Folosit,
                        Status = ProductStatus.Approved,
                        CategoryId = manuale.Id,
                        SellerId = seller.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-4)
                    },
                    new()
                    {
                        Title = "Lampă de birou LED cu reglaj de intensitate",
                        Description = "Lampă modernă pentru biroul de cămin, 3 trepte de lumină caldă/rece, alimentare USB. Nouă, în cutie.",
                        ImagePath = EnsureSeedImage(env, "seed-lampa.png"),
                        Price = 75.00m,
                        Stock = 4,
                        Condition = ProductCondition.Nou,
                        Status = ProductStatus.Approved,
                        CategoryId = mobilier.Id,
                        SellerId = seller.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    },
                    new()
                    {
                        Title = "Culegere Baze de Date și SQL",
                        Description = "Culegere cu subiecte de examen, scheme ER și interogări SQL Server explicate pas cu pas. Stare excelentă.",
                        ImagePath = EnsureSeedImage(env, "seed-culegere-bd.png"),
                        Price = 35.00m,
                        Stock = 1,
                        Condition = ProductCondition.CaNou,
                        Status = ProductStatus.Approved,
                        CategoryId = manuale.Id,
                        SellerId = seller.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    },
                    new()
                    {
                        Title = "Mouse wireless ergonomic Logitech",
                        Description = "Mouse wireless silențios, perfect pentru bibliotecă și proiecte. Include receptor USB și baterie nouă.",
                        ImagePath = EnsureSeedImage(env, "seed-mouse.png"),
                        Price = 120.00m,
                        Stock = 2,
                        Condition = ProductCondition.Nou,
                        Status = ProductStatus.Approved,
                        CategoryId = electronice.Id,
                        SellerId = seller.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-1)
                    }
                };

                db.Products.AddRange(seedProducts);
                await db.SaveChangesAsync();
            }

            await transaction.CommitAsync();
        }

        private static string EnsureSeedImage(IWebHostEnvironment env, string fileName)
        {
            var uploadsFolder = Path.Combine(env.ContentRootPath, "App_Data", "ProductImages");
            Directory.CreateDirectory(uploadsFolder);

            var fullPath = Path.Combine(uploadsFolder, fileName);
            if (!File.Exists(fullPath))
            {
                File.WriteAllBytes(fullPath, PlaceholderPngBytes);
            }

            return $"/images/products/{fileName}";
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