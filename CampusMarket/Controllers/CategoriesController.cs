using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Categories
        public async Task<IActionResult> Index()
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        // GET: /Categories/Create
        public IActionResult Create()
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            return View();
        }

        // POST: /Categories/Create
        [HttpPost]
        public async Task<IActionResult> Create(Category category)
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            category.Name = category.Name?.Trim() ?? string.Empty;

            if (await _context.Categories.AnyAsync(c => c.Name.ToLower() == category.Name.ToLower()))
            {
                ModelState.AddModelError("Name", "Există deja o categorie cu acest nume.");
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Categoria \"{category.Name}\" a fost adăugată.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // POST: /Categories/Edit/5
        [HttpPost]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            if (id != category.Id)
            {
                return BadRequest();
            }

            category.Name = category.Name?.Trim() ?? string.Empty;

            if (await _context.Categories.AnyAsync(c => c.Id != id && c.Name.ToLower() == category.Name.ToLower()))
            {
                ModelState.AddModelError("Name", "Există deja o altă categorie cu acest nume.");
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            _context.Update(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Categoria a fost actualizată în \"{category.Name}\".";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Categories/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // POST: /Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!User.IsInRole(RoleNames.Admin))
            {
                return Forbid();
            }

            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Categoria \"{category.Name}\" a fost ștearsă.";
            return RedirectToAction(nameof(Index));
        }
    }
}
