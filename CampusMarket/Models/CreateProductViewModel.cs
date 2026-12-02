using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class CreateProductViewModel
    {
        [Required(ErrorMessage = "Titlul este obligatoriu.")]
        [StringLength(150, ErrorMessage = "Titlul poate avea maxim 150 de caractere.")]
        [Display(Name = "Titlu")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea este obligatorie.")]
        [StringLength(2000, ErrorMessage = "Descrierea poate avea maxim 2000 de caractere.")]
        [Display(Name = "Descriere")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Imaginea produsului este obligatorie.")]
        [Display(Name = "Imagine produs")]
        public IFormFile? ImageFile { get; set; }

        [Required(ErrorMessage = "Prețul este obligatoriu.")]
        [Range(0.01, 1000000, ErrorMessage = "Prețul trebuie să fie mai mare decât 0.")]
        [Display(Name = "Preț (RON)")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Stocul este obligatoriu.")]
        [Range(0, 100000, ErrorMessage = "Stocul trebuie să fie mai mare sau egal cu 0.")]
        [Display(Name = "Stoc (bucăți)")]
        public int Stock { get; set; } = 1;

        [Required(ErrorMessage = "Starea produsului este obligatorie.")]
        [Display(Name = "Starea produsului")]
        public ProductCondition Condition { get; set; } = ProductCondition.Folosit;

        [Required(ErrorMessage = "Categoria este obligatorie.")]
        [Display(Name = "Categorie")]
        public int CategoryId { get; set; }
    }
}