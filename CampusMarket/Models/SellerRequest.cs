using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class SellerRequest
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser? User { get; set; }
        public SellerRequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DecidedAt { get; set; }
    }
}
