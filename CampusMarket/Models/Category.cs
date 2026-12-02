using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Numele categoriei este obligatoriu.")]
        [StringLength(100, ErrorMessage = "Numele categoriei poate avea maxim 100 de caractere.")]
        [Display(Name = "Nume categorie")]
        public string Name { get; set; } = string.Empty;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}