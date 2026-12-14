using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public enum ProductCondition
    {
        [Display(Name = "Nou")]
        Nou = 0,

        [Display(Name = "Ca nou")]
        CaNou = 1,

        [Display(Name = "Folosit")]
        Folosit = 2
    }

    public enum ProductStatus
    {
        [Display(Name = "În așteptare")]
        Pending = 0,

        [Display(Name = "Aprobat")]
        Approved = 1,

        [Display(Name = "Respins")]
        Rejected = 2
    }

    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Titlul este obligatoriu.")]
        [StringLength(150, ErrorMessage = "Titlul poate avea maxim 150 de caractere.")]
        [Display(Name = "Titlu")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea este obligatorie.")]
        [StringLength(2000, ErrorMessage = "Descrierea poate avea maxim 2000 de caractere.")]
        [Display(Name = "Descriere")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Imagine")]
        public string ImagePath { get; set; } = string.Empty;

        [Required(ErrorMessage = "Prețul este obligatoriu.")]
        [Range(0.01, 1000000, ErrorMessage = "Prețul trebuie să fie mai mare decât 0.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Preț (RON)")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Stocul este obligatoriu.")]
        [Range(0, 100000, ErrorMessage = "Stocul trebuie să fie mai mare sau egal cu 0.")]
        [Display(Name = "Stoc disponibil")]
        public int Stock { get; set; }

        [Required(ErrorMessage = "Starea produsului este obligatorie.")]
        [Display(Name = "Starea produsului")]
        public ProductCondition Condition { get; set; }

        // Flux aprobare (pentru Cerința 3 & 4 a colegului)
        public ProductStatus Status { get; set; } = ProductStatus.Pending;

        [StringLength(500)]
        public string? AdminFeedback { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = [];

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Relația 1-la-M cu Category (ștergere în cascadă!)
        [Required(ErrorMessage = "Categoria este obligatorie.")]
        [Display(Name = "Categorie")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Cheia străină către Vânzător (AspNetUsers / ApplicationUser)
        [Required]
        public string SellerId { get; set; } = string.Empty;
        // Utilizatorul care a propus anunțul.
        // public ApplicationUser? Seller { get; set; }

        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
