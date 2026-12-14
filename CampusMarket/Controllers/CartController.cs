using System.Data;
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CartController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var items = await _context.CartItems
            .Include(item => item.Product)
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync();
        return View(items);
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

        var product = await _context.Products.SingleOrDefaultAsync(item =>
            item.Id == productId && item.Status == ProductStatus.Approved);
        if (product == null)
            return NotFound();
        if (product.SellerId == userId)
        {
            TempData["Error"] = "Nu poți rezerva propriile produse.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        if (product.Stock < 1)
        {
            TempData["Error"] = "Produsul nu mai este disponibil.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }

        var cartItem = await _context.CartItems.SingleOrDefaultAsync(item =>
            item.UserId == userId && item.ProductId == productId);
        if (cartItem == null)
        {
            _context.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = 1 });
        }
        else if (cartItem.Quantity >= product.Stock)
        {
            TempData["Error"] = "Cantitatea din coș depășește stocul disponibil.";
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        else
        {
            cartItem.Quantity++;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Produsul a fost adăugat în coș.";
        return RedirectToAction("Details", "Products", new { id = productId });
    }

    [HttpPost]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var item = await _context.CartItems
            .Include(cartItem => cartItem.Product)
            .SingleOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == userId);
        if (item == null)
            return NotFound();
        if (item.Product == null || item.Product.Status != ProductStatus.Approved)
        {
            TempData["Error"] = "Produsul nu mai este disponibil pentru rezervare.";
            return RedirectToAction(nameof(Index));
        }
        if (item.Product.SellerId == userId)
        {
            TempData["Error"] = "Nu poți rezerva propriile produse.";
            return RedirectToAction(nameof(Index));
        }
        if (quantity < 1 || quantity > item.Product.Stock)
        {
            TempData["Error"] = $"Cantitatea trebuie să fie între 1 și stocul disponibil ({item.Product.Stock}).";
            return RedirectToAction(nameof(Index));
        }

        item.Quantity = quantity;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Cantitatea din coș a fost actualizată.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var item = await _context.CartItems.SingleOrDefaultAsync(cartItem =>
            cartItem.Id == id && cartItem.UserId == userId);
        if (item == null)
            return NotFound();

        _context.CartItems.Remove(item);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Produsul a fost eliminat din coș.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Checkout()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var items = await _context.CartItems
            .Include(item => item.Product)
            .Where(item => item.UserId == userId)
            .ToListAsync();
        if (items.Count == 0)
        {
            TempData["Error"] = "Coșul este gol.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var item in items)
        {
            if (item.Product == null || item.Product.Status != ProductStatus.Approved)
            {
                TempData["Error"] = "Un produs din coș nu mai este disponibil pentru rezervare.";
                return RedirectToAction(nameof(Index));
            }
            if (item.Product.SellerId == userId)
            {
                TempData["Error"] = "Nu poți rezerva propriile produse.";
                return RedirectToAction(nameof(Index));
            }
            if (item.Quantity < 1 || item.Quantity > item.Product.Stock)
            {
                TempData["Error"] = $"Stoc insuficient pentru «{item.Product.Title}». Stoc disponibil: {item.Product.Stock}.";
                return RedirectToAction(nameof(Index));
            }
        }

        var reservation = new Reservation { UserId = userId };
        foreach (var item in items)
        {
            var product = item.Product!;
            product.Stock -= item.Quantity;
            reservation.Items.Add(new ReservationItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
            reservation.TotalPrice += product.Price * item.Quantity;
        }

        _context.Reservations.Add(reservation);
        _context.CartItems.RemoveRange(items);
        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "Stocul s-a modificat în timpul rezervării. Verifică din nou coșul și încearcă iar.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Rezervarea a fost plasată cu succes.";
        return RedirectToAction(nameof(MyReservations));
    }

    public async Task<IActionResult> MyReservations()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Challenge();

        var reservations = await _context.Reservations
            .Include(reservation => reservation.Items)
                .ThenInclude(item => item.Product)
            .Where(reservation => reservation.UserId == userId)
            .OrderByDescending(reservation => reservation.CreatedAt)
            .ToListAsync();
        return View(reservations);
    }
}
