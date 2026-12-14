using Microsoft.AspNetCore.Identity;

namespace CampusMarket.Models
{
    public class ApplicationUser : IdentityUser
    {
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
