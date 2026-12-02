using System.Security.Claims;
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

        public ProductsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Products (Catalog public — doar anunțurile aprobate)
        [AllowAnonymous]
        public async Task<IActionResult> Index(int? categoryId)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status == ProductStatus.Approved)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
                var selectedCategory = await _context.Categories.FindAsync(categoryId.Value);
                ViewBag.SelectedCategoryName = selectedCategory?.Name;
            }

            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(products);
        }

        // GET: /Products/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isOwnerOrAdmin = User.IsInRole("Admin") || (!string.IsNullOrEmpty(currentUserId) && product.SellerId == currentUserId);

            if (product.Status != ProductStatus.Approved && !isOwnerOrAdmin)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: /Products/Create (doar Vânzător)
        [Authorize(Roles = "Seller")]
        public async Task<IActionResult> Create()
        {
            await PopulateCategoriesAsync();
            return View(new CreateProductViewModel());
        }

        // POST: /Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Seller")]
        public async Task<IActionResult> Create(CreateProductViewModel model)
        {
            if (model.ImageFile == null || model.ImageFile.Length == 0)
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Imaginea produsului este obligatorie.");
            }
            else
            {
                var ext = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError(nameof(model.ImageFile), "Sunt permise doar imagini .jpg, .jpeg, .png sau .webp.");
                }
            }

            if (!await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
            {
                ModelState.AddModelError(nameof(model.CategoryId), "Selectează o categorie validă.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateCategoriesAsync(model.CategoryId);
                return View(model);
            }

            // Salvarea imaginii în wwwroot/images/products/
            var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(uploadsFolder);

            var extension = Path.GetExtension(model.ImageFile!.FileName).ToLowerInvariant();
            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await model.ImageFile.CopyToAsync(stream);
            }

            var sellerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(sellerId))
            {
                return Challenge();
            }

            var product = new Product
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                ImagePath = $"/images/products/{uniqueFileName}",
                Price = model.Price,
                Stock = model.Stock,
                Condition = model.Condition,
                CategoryId = model.CategoryId,
                SellerId = sellerId,
                Status = ProductStatus.Pending, // Intră automat "În așteptare" pentru aprobarea Adminului
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Anunțul a fost propus și se află în starea \"În așteptare\" până la aprobarea administratorului.";
            return RedirectToAction(nameof(Details), new { id = product.Id });
        }

        private async Task PopulateCategoriesAsync(int? selectedId = null)
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedId);
        }
    }
}