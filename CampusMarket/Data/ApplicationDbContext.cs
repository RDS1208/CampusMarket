using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CampusMarket.Models;

namespace CampusMarket.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<SellerRequest> SellerRequests { get; set; }
        public DbSet<Review> Reviews => Set<Review>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Category>(entity =>
            {
                entity.HasIndex(category => category.Name).IsUnique();
            });

            builder.Entity<SellerRequest>(entity =>
            {
                entity.HasOne(request => request.User)
                    .WithMany()
                    .HasForeignKey(request => request.UserId);
                entity.Property(request => request.Status).IsConcurrencyToken();
                entity.HasIndex(request => request.UserId)
                    .IsUnique()
                    .HasFilter($"[Status] = {(int)SellerRequestStatus.Pending}");
            });

            builder.Entity<Product>(entity =>
            {
                // La ștergerea unei categorii se șterg automat toate anunțurile din ea (0.2p)
                entity.HasOne(p => p.Category)
                      .WithMany(c => c.Products)
                      .HasForeignKey(p => p.CategoryId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Review>(entity =>
            {
                entity.HasOne(review => review.Product)
                    .WithMany(product => product.Reviews)
                    .HasForeignKey(review => review.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(review => review.User)
                    .WithMany(user => user.Reviews)
                    .HasForeignKey(review => review.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(review => new { review.ProductId, review.UserId })
                    .IsUnique();
            });
        }
    }
}
