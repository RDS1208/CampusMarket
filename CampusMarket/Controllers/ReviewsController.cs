using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize(Roles = RoleNames.User)]
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Write(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null || product.Status != ProductStatus.Approved)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            var review = await _context.Reviews
                .SingleOrDefaultAsync(item => item.ProductId == productId && item.UserId == userId);

            return View(new ReviewInputViewModel
            {
                ProductId = productId,
                Rating = review?.Rating,
                Comment = review?.Comment
            });
        }

        [HttpPost]
        public async Task<IActionResult> Save(ReviewInputViewModel model)
        {
            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null || product.Status != ProductStatus.Approved)
            {
                return NotFound();
            }

            if (model.Rating == null && string.IsNullOrWhiteSpace(model.Comment))
            {
                ModelState.AddModelError(string.Empty, "Introdu un rating, un comentariu sau ambele.");
            }

            if (!ModelState.IsValid)
            {
                return View("Write", model);
            }

            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Challenge();
            }

            var review = await _context.Reviews
                .SingleOrDefaultAsync(item => item.ProductId == model.ProductId && item.UserId == userId);

            if (review == null)
            {
                review = new Review
                {
                    ProductId = model.ProductId,
                    UserId = userId
                };
                _context.Reviews.Add(review);
            }

            review.Rating = model.Rating;
            review.Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Review-ul a fost salvat.";
            return RedirectToAction("Details", "Products", new { id = product.Id });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRating(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null || review.UserId != _userManager.GetUserId(User))
            {
                return NotFound();
            }

            review.Rating = null;
            if (review.Comment == null)
            {
                _context.Reviews.Remove(review);
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = "Ratingul a fost șters.";
            return RedirectToAction("Details", "Products", new { id = review.ProductId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null || review.UserId != _userManager.GetUserId(User))
            {
                return NotFound();
            }

            review.Comment = null;
            if (review.Rating == null)
            {
                _context.Reviews.Remove(review);
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = "Comentariul a fost șters.";
            return RedirectToAction("Details", "Products", new { id = review.ProductId });
        }
    }
}
