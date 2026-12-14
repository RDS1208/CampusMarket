using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class Review
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Range(1, 5, ErrorMessage = "Ratingul trebuie să fie între 1 și 5.")]
        public int? Rating { get; set; }

        [StringLength(1000, ErrorMessage = "Comentariul poate avea cel mult 1000 de caractere.")]
        public string? Comment { get; set; }
    }
}
