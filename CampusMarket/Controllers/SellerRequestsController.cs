using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class SellerRequestsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public SellerRequestsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [Authorize(Roles = RoleNames.User)]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var requests = await _context.SellerRequests
            .Where(request => request.UserId == userId)
            .OrderByDescending(request => request.CreatedAt)
            .ToListAsync();
        return View(requests);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.User)]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();
        if (await _userManager.IsInRoleAsync(user, RoleNames.Seller))
        {
            TempData["SellerRequestMessage"] = "Ai deja rolul de vânzător.";
            return RedirectToAction(nameof(Index));
        }

        var pendingRequest = await _context.SellerRequests.AnyAsync(request =>
            request.UserId == user.Id && request.Status == SellerRequestStatus.Pending);
        if (pendingRequest)
        {
            TempData["SellerRequestMessage"] = "Ai deja o cerere în așteptare.";
            return RedirectToAction(nameof(Index));
        }

        _context.SellerRequests.Add(new SellerRequest
        {
            UserId = user.Id,
            Status = SellerRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await _context.SaveChangesAsync();
            TempData["SellerRequestMessage"] = "Cererea a fost trimisă.";
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 })
        {
            TempData["SellerRequestMessage"] = "Ai deja o cerere în așteptare.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Manage()
    {
        if (!User.IsInRole(RoleNames.Admin))
        {
            return Forbid();
        }

        var requests = await _context.SellerRequests
            .Include(request => request.User)
            .Where(request => request.Status == SellerRequestStatus.Pending)
            .OrderBy(request => request.CreatedAt)
            .ToListAsync();
        return View(requests);
    }

    [HttpGet]
    public async Task<IActionResult> ActiveSellers()
    {
        if (!User.IsInRole(RoleNames.Admin))
        {
            return Forbid();
        }

        var sellers = await _userManager.GetUsersInRoleAsync(RoleNames.Seller);
        var accounts = sellers
            .Select(seller => seller.Email ?? seller.UserName ?? seller.Id)
            .OrderBy(account => account, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return View(accounts);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int id)
    {
        if (!User.IsInRole(RoleNames.Admin))
        {
            return Forbid();
        }

        return await DecideAsync(id, SellerRequestStatus.Approved);
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id)
    {
        if (!User.IsInRole(RoleNames.Admin))
        {
            return Forbid();
        }

        return await DecideAsync(id, SellerRequestStatus.Rejected);
    }

    private async Task<IActionResult> DecideAsync(int id, SellerRequestStatus status)
    {
        var request = await _context.SellerRequests.Include(item => item.User)
            .SingleOrDefaultAsync(item => item.Id == id && item.Status == SellerRequestStatus.Pending);
        if (request == null || request.User == null)
        {
            return NotFound();
        }

        var requester = request.User;

        await using var transaction = await _context.Database.BeginTransactionAsync();
        request.Status = status;
        request.DecidedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();

            if (status == SellerRequestStatus.Approved && !await _userManager.IsInRoleAsync(requester, RoleNames.Seller))
            {
                var result = await _userManager.AddToRoleAsync(requester, RoleNames.Seller);
                if (!result.Succeeded)
                {
                    TempData["SellerRequestMessage"] = "Rolul de vânzător nu a putut fi acordat.";
                    return RedirectToAction(nameof(Manage));
                }
            }

            await transaction.CommitAsync();
            TempData["SellerRequestMessage"] = status == SellerRequestStatus.Approved
                ? "Cererea a fost aprobată."
                : "Cererea a fost respinsă.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["SellerRequestMessage"] = "Cererea a fost deja procesată.";
        }

        return RedirectToAction(nameof(Manage));
    }
}
