using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models;

public class ReservationItem
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }

    [Required]
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Range(1, 100000)]
    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
}
