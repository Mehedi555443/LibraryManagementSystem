using LibraryManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Librarian")]
    public class FineController : Controller
    {
        private readonly ApplicationDbContext _context;
        public FineController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index(string? uniId = null, string? status = "Unpaid")
        {
            var query = _context.Fines.AsNoTracking()
                .Include(f => f.Loan).ThenInclude(l => l.User)
                .Include(f => f.Loan).ThenInclude(l => l.Book)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(uniId))
                query = query.Where(f => f.Loan.User.UniversityId.Contains(uniId));
            if (status == "Unpaid") query = query.Where(f => !f.IsPaid);
            if (status == "Paid") query = query.Where(f => f.IsPaid);

            ViewBag.UniId = uniId;
            ViewBag.Status = status;
            return View(await query.OrderBy(f => f.IsPaid).ThenByDescending(f => f.FineDate).ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Collect(int id, string? returnUniId = null, string? returnStatus = "Unpaid")
        {
            var fine = await _context.Fines.FindAsync(id);
            if (fine == null)
            {
                TempData["Error"] = "Fine record was not found.";
                return RedirectToAction(nameof(Index));
            }
            if (fine.IsPaid)
            {
                TempData["Error"] = "This fine has already been collected.";
                return RedirectToAction(nameof(Index), new { uniId = returnUniId, status = returnStatus });
            }

            fine.IsPaid = true;
            fine.PaidDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Fine of {fine.Amount:F2} BDT marked as paid.";
            return RedirectToAction(nameof(Index), new { uniId = returnUniId, status = returnStatus });
        }
    }
}
