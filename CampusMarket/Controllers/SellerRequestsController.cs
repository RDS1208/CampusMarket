using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers;

[Authorize]
public class SellerRequestsController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    [Authorize(Roles = RoleNames.User)]
    public async Task<IActionResult> Index()
    {
        var userId = users.GetUserId(User);
        var requests = await db.SellerRequests
            .Where(request => request.UserId == userId)
            .OrderByDescending(request => request.CreatedAt)
            .ToListAsync();
        return View(requests);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.User)]
    public async Task<IActionResult> Create()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();
        if (await users.IsInRoleAsync(user, RoleNames.Seller))
        {
            TempData["SellerRequestMessage"] = "Ai deja rolul de vânzător.";
            return RedirectToAction(nameof(Index));
        }

        var pendingRequest = await db.SellerRequests.AnyAsync(request =>
            request.UserId == user.Id && request.Status == SellerRequestStatus.Pending);
        if (pendingRequest)
        {
            TempData["SellerRequestMessage"] = "Ai deja o cerere în așteptare.";
            return RedirectToAction(nameof(Index));
        }

        db.SellerRequests.Add(new SellerRequest
        {
            UserId = user.Id,
            Status = SellerRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync();
            TempData["SellerRequestMessage"] = "Cererea a fost trimisă.";
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 })
        {
            TempData["SellerRequestMessage"] = "Ai deja o cerere în așteptare.";
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Manage()
    {
        var requests = await db.SellerRequests
            .Include(request => request.User)
            .Where(request => request.Status == SellerRequestStatus.Pending)
            .OrderBy(request => request.CreatedAt)
            .ToListAsync();
        return View(requests);
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> ActiveSellers()
    {
        var sellers = await users.GetUsersInRoleAsync(RoleNames.Seller);
        var accounts = sellers
            .Select(seller => seller.Email ?? seller.UserName ?? seller.Id)
            .OrderBy(account => account, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return View(accounts);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<IActionResult> Approve(int id) => DecideAsync(id, SellerRequestStatus.Approved);

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<IActionResult> Reject(int id) => DecideAsync(id, SellerRequestStatus.Rejected);

    private async Task<IActionResult> DecideAsync(int id, SellerRequestStatus status)
    {
        var request = await db.SellerRequests.Include(item => item.User)
            .SingleOrDefaultAsync(item => item.Id == id && item.Status == SellerRequestStatus.Pending);
        if (request is null || request.User is not ApplicationUser requester)
            return NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync();
        request.Status = status;
        request.DecidedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync();

            if (status == SellerRequestStatus.Approved && !await users.IsInRoleAsync(requester, RoleNames.Seller))
            {
                var result = await users.AddToRoleAsync(requester, RoleNames.Seller);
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
