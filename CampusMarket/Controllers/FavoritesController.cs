using System.Data;
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class FavoritesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public FavoritesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var favorites = await _context.Favorites
            .Include(favorite => favorite.Product)
            .Where(favorite => favorite.UserId == userId)
            .OrderByDescending(favorite => favorite.CreatedAt)
            .ToListAsync();
        return View(favorites);
    }

    [HttpGet]
    public IActionResult Add(int? productId)
    {
        return productId.HasValue
            ? RedirectToAction("Details", "Products", new { id = productId.Value })
            : RedirectToAction("Index", "Products");
    }

    

    [HttpPost]
    public async Task<IActionResult> Add(int productId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var isApproved = await _context.Products.AnyAsync(product =>
            product.Id == productId && product.Status == ProductStatus.Approved);
        if (!isApproved)
            return NotFound();

        var exists = await _context.Favorites.AnyAsync(favorite =>
            favorite.UserId == userId && favorite.ProductId == productId);
        if (!exists)
        {
            _context.Favorites.Add(new Favorite { UserId = userId, ProductId = productId });
            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Produsul a fost adăugat la favorite.";
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                TempData["Success"] = "Produsul se află deja la favorite.";
            }
        }
        else
        {
            TempData["Success"] = "Produsul se află deja la favorite.";
        }

        return RedirectToAction("Details", "Products", new { id = productId });
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var favorite = await _context.Favorites.SingleOrDefaultAsync(item =>
            item.Id == id && item.UserId == userId);
        if (favorite == null)
            return NotFound();

        _context.Favorites.Remove(favorite);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Produsul a fost eliminat din favorite.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MoveToCart(int productId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var favorite = await _context.Favorites.SingleOrDefaultAsync(item =>
            item.UserId == userId && item.ProductId == productId);
        if (favorite == null)
            return NotFound();

        var product = await _context.Products.SingleOrDefaultAsync(item =>
            item.Id == productId && item.Status == ProductStatus.Approved);
        if (product == null)
        {
            TempData["Error"] = "Produsul nu mai este disponibil.";
            return RedirectToAction(nameof(Index));
        }
        if (product.SellerId == userId)
        {
            TempData["Error"] = "Nu poți rezerva propriile produse.";
            return RedirectToAction(nameof(Index));
        }
        if (product.Stock < 1)
        {
            TempData["Error"] = "Produsul nu mai este disponibil.";
            return RedirectToAction(nameof(Index));
        }

        var cartItem = await _context.CartItems.SingleOrDefaultAsync(item =>
            item.UserId == userId && item.ProductId == productId);
        if (cartItem == null)
        {
            _context.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = 1 });
        }
        else if (cartItem.Quantity >= product.Stock)
        {
            TempData["Error"] = "Cantitatea din coș atinge deja stocul disponibil.";
            return RedirectToAction(nameof(Index));
        }
        else
        {
            cartItem.Quantity++;
        }

        _context.Favorites.Remove(favorite);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Produsul a fost mutat din favorite în coș.";
        return RedirectToAction("Index", "Cart");
    }
}
