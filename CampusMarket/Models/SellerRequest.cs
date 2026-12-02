namespace CampusMarket.Models;

public class SellerRequest
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }
    public SellerRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
}
