using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class ReviewInputViewModel
    {
        public int ProductId { get; set; }

        [Range(1, 5, ErrorMessage = "Ratingul trebuie să fie între 1 și 5.")]
        [Display(Name = "Rating")]
        public int? Rating { get; set; }

        [StringLength(1000, ErrorMessage = "Comentariul poate avea cel mult 1000 de caractere.")]
        [Display(Name = "Comentariu")]
        public string? Comment { get; set; }
    }
}
