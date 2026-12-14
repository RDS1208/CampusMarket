using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<ApplicationUser> _userManager;

        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

        public ProductsController(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _env = env;
            _userManager = userManager;
        }

        // GET: /Products (Catalog public — doar anunțurile aprobate, cu căutare, filtre și sortare)
        [AllowAnonymous]
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            ProductCondition? condition,
            string? sort)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => p.Status == ProductStatus.Approved);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.Title.Contains(term));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
                var selectedCategory = await _context.Categories.FindAsync(categoryId.Value);
                ViewBag.SelectedCategoryName = selectedCategory?.Name;
            }

            if (condition.HasValue)
            {
                query = query.Where(p => p.Condition == condition.Value);
            }

            query = sort switch
            {
                "price_asc" => query.OrderBy(p => p.Price).ThenByDescending(p => p.CreatedAt),
                "price_desc" => query.OrderByDescending(p => p.Price).ThenByDescending(p => p.CreatedAt),
                // Pregătit pentru CM-07 (când colegul adaugă Reviews, se sortează după media ratingurilor)
                "rating_desc" => query.OrderByDescending(p => p.CreatedAt),
                "rating_asc" => query.OrderBy(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            await PopulateCategoriesAsync(categoryId);
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Condition = condition;
            ViewBag.Sort = sort;

            var products = await query.ToListAsync();
            return View(products);
        }

        // GET: /Products/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Reviews)
                    .ThenInclude(review => review.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var canManage = CanViewPrivateProduct(product);
            if (product.Status != ProductStatus.Approved && !canManage)
            {
                return NotFound();
            }

            var ratings = product.Reviews
                .Where(review => review.Rating.HasValue)
                .Select(review => review.Rating!.Value)
                .ToList();
            ViewBag.AverageRating = ratings.Count == 0 ? (double?)null : ratings.Average();
            ViewBag.RatingCount = ratings.Count;
            ViewBag.CurrentUserId = _userManager.GetUserId(User);

            return View(product);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Image(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null || (product.Status != ProductStatus.Approved && !CanViewPrivateProduct(product)))
                return NotFound();

            var fileName = Path.GetFileName(product.ImagePath);
            var provider = new FileExtensionContentTypeProvider();
            if (!AllowedExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant()) ||
                !provider.TryGetContentType(fileName, out var contentType))
                return NotFound();

            var path = Path.Combine(_env.ContentRootPath, "App_Data", "ProductImages", fileName);
            if (!System.IO.File.Exists(path))
                path = Path.Combine(_env.WebRootPath, "images", "products", fileName);

            return System.IO.File.Exists(path) ? PhysicalFile(path, contentType) : NotFound();
        }

        // GET: /Products/Create (doar Vânzător)
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> Create()
        {
            await PopulateCategoriesAsync();
            return View(new CreateProductViewModel());
        }

        // POST: /Products/Create
        [HttpPost]
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> Create(CreateProductViewModel model)
        {
            await ValidateProductAsync(model, imageRequired: true);

            if (!ModelState.IsValid)
            {
                await PopulateCategoriesAsync(model.CategoryId);
                return View(model);
            }

            var sellerId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(sellerId))
            {
                return Challenge();
            }

            var product = new Product
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                ImagePath = await SaveImageAsync(model.ImageFile!),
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

        [HttpGet]
        public async Task<IActionResult> Moderation()
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            var pending = await _context.Products.Include(product => product.Category)
                .Where(product => product.Status == ProductStatus.Pending)
                .OrderBy(product => product.CreatedAt)
                .ToListAsync();
            return View(pending);
        }

        [HttpGet]
        public async Task<IActionResult> All()
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            var products = await _context.Products
                .Include(product => product.Category)
                .OrderByDescending(product => product.CreatedAt)
                .ToListAsync();

            return View(products);
        }

        [HttpPost]
        public async Task<IActionResult> Moderate(int id, ProductStatus decision, string? feedback, string? version)
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            feedback = feedback?.Trim();
            if ((decision != ProductStatus.Approved && decision != ProductStatus.Rejected) ||
                feedback?.Length > 500 || (decision == ProductStatus.Rejected && string.IsNullOrEmpty(feedback)))
            {
                TempData["Error"] = "La respingere, scrie un feedback de maximum 500 de caractere.";
                return RedirectToAction(nameof(Moderation));
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            if (product.Status != ProductStatus.Pending || version != Convert.ToBase64String(product.RowVersion))
            {
                TempData["Error"] = "Anunțul a fost modificat sau procesat. Verifică versiunea curentă.";
                return RedirectToAction(nameof(Moderation));
            }

            product.Status = decision;
            product.AdminFeedback = string.IsNullOrEmpty(feedback) ? "Anunțul a fost aprobat." : feedback;

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = decision == ProductStatus.Approved ? "Anunț aprobat." : "Anunț respins.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Anunțul a fost modificat sau procesat. Verifică versiunea curentă.";
            }

            return RedirectToAction(nameof(Moderation));
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> MyProducts()
        {
            var sellerId = _userManager.GetUserId(User);
            var products = await _context.Products.Where(product => product.SellerId == sellerId)
                .OrderByDescending(product => product.CreatedAt)
                .ToListAsync();
            return View(products);
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await FindOwnProductAsync(id);
            if (product == null)
                return NotFound();

            await PopulateCategoriesAsync(product.CategoryId);
            SetEditViewData(product);
            return View(new CreateProductViewModel
            {
                Title = product.Title,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                Condition = product.Condition,
                CategoryId = product.CategoryId
            });
        }

        [HttpPost]
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> Edit(int id, CreateProductViewModel model, string? version)
        {
            var product = await FindOwnProductAsync(id);
            if (product == null)
                return NotFound();

            if (version != Convert.ToBase64String(product.RowVersion))
            {
                TempData["Error"] = "Anunțul s-a schimbat. Verifică datele și reia editarea.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            await ValidateProductAsync(model, imageRequired: false);
            if (!ModelState.IsValid)
            {
                await PopulateCategoriesAsync(model.CategoryId);
                SetEditViewData(product);
                return View(model);
            }

            product.Title = model.Title.Trim();
            product.Description = model.Description.Trim();
            product.Price = model.Price;
            product.Stock = model.Stock;
            product.Condition = model.Condition;
            product.CategoryId = model.CategoryId;
            product.Status = ProductStatus.Pending;
            product.AdminFeedback = null;
            if (model.ImageFile != null)
                product.ImagePath = await SaveImageAsync(model.ImageFile);

            try
            {
                // Invalidate any moderation form opened before this edit, even if the submitted data is identical.
                _context.Entry(product).Property(item => item.Status).IsModified = true;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Anunțul a fost trimis din nou spre aprobare.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Anunțul s-a schimbat. Verifică datele și reia editarea.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            return RedirectToAction(nameof(MyProducts));
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await FindOwnProductAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        [HttpPost, ActionName(nameof(Delete))]
        [Authorize(Roles = RoleNames.Seller)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await FindOwnProductAsync(id);
            if (product == null)
                return NotFound();

            _context.Products.Remove(product);
            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Anunțul a fost șters.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Anunțul s-a schimbat. Verifică lista înainte să încerci din nou.";
            }

            return RedirectToAction(nameof(MyProducts));
        }

        private Task<Product?> FindOwnProductAsync(int id)
        {
            var sellerId = _userManager.GetUserId(User);
            return _context.Products.SingleOrDefaultAsync(product => product.Id == id && product.SellerId == sellerId);
        }

        private bool CanViewPrivateProduct(Product product) =>
            User.IsInRole(RoleNames.Admin) || _userManager.GetUserId(User) == product.SellerId;

        private void SetEditViewData(Product product)
        {
            ViewData["ProductId"] = product.Id;
            ViewData["Version"] = Convert.ToBase64String(product.RowVersion);
        }

        private async Task ValidateProductAsync(CreateProductViewModel model, bool imageRequired)
        {
            if (model.ImageFile == null)
            {
                if (imageRequired)
                    ModelState.AddModelError(nameof(model.ImageFile), "Imaginea produsului este obligatorie.");
            }
            else if (model.ImageFile.Length == 0 ||
                !AllowedExtensions.Contains(Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant()))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Încarcă o imagine .jpg, .jpeg, .png sau .webp.");
            }

            if (!await _context.Categories.AnyAsync(category => category.Id == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Selectează o categorie validă.");
        }

        private async Task<string> SaveImageAsync(IFormFile image)
        {
            var uploadsFolder = Path.Combine(_env.ContentRootPath, "App_Data", "ProductImages");
            Directory.CreateDirectory(uploadsFolder);
            var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid()}{extension}";
            await using var stream = new FileStream(Path.Combine(uploadsFolder, fileName), FileMode.CreateNew);
            await image.CopyToAsync(stream);
            return $"/images/products/{fileName}";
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
