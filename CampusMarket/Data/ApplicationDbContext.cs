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

        public DbSet<SellerRequest> SellerRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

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
        }
    }
}
