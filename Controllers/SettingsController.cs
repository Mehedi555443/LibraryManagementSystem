using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SettingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var s = await _context.LibrarySettings.FirstOrDefaultAsync()
                    ?? new LibrarySettings();
            return View(s);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(LibrarySettings model)
        {
            if (!ModelState.IsValid) return View("Index", model);

            var existing = await _context.LibrarySettings.FirstOrDefaultAsync();
            if (existing == null)
            {
                model.Id = 1;
                _context.LibrarySettings.Add(model);
            }
            else
            {
                existing.FinePerDay     = model.FinePerDay;
                existing.MaxHoldingDays = model.MaxHoldingDays;
                existing.MaxBooksPerUser = model.MaxBooksPerUser;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Settings saved successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
