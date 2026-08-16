using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class LoanController : Controller
    {
        private readonly ILoanService _loanService;
        private readonly IUserRepository _userRepository;
        private readonly IBookRepository _bookRepository;

        public LoanController(
            ILoanService loanService,
            IUserRepository userRepository,
            IBookRepository bookRepository)
        {
            _loanService = loanService;
            _userRepository = userRepository;
            _bookRepository = bookRepository;
        }

        // ── All Loans — Admin/Librarian ─────────────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Index(string? uniId = null)
        {
            var loans = await _loanService.GetAllLoansAsync();
            if (!string.IsNullOrWhiteSpace(uniId))
                loans = loans.Where(l =>
                    l.User?.UniversityId?.Contains(uniId, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();
            ViewBag.UniId = uniId;
            return View(loans);
        }

        // ── Issue Loan (Borrow) ─────────────────────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Borrow(int bookId, string? uniId = null)
        {
            var book = await _bookRepository.GetBookWithDetailsAsync(bookId);
            if (book == null) return NotFound();

            var settings = await _loanService.GetSettingsAsync();

            return View(new BorrowBookViewModel
            {
                BookId = book.BookId,
                BookTitle = book.Title,
                UniversityId = uniId ?? string.Empty,
                DueDate = DateTime.Today.AddDays(settings.MaxHoldingDays)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Borrow(BorrowBookViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.DueDate.Date <= DateTime.Today)
            {
                ModelState.AddModelError("DueDate", "Due date must be a future date.");
                return View(model);
            }

            var user = await _userRepository.GetUserByUniversityIdAsync(model.UniversityId);
            if (user == null)
            {
                ModelState.AddModelError("UniversityId", "No active user found with this University ID.");
                return View(model);
            }

            var librarianId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var (success, message) = await _loanService.BorrowBookAsync(
                user.UserId, model.BookId, librarianId, model.DueDate);

            if (!success)
            {
                ModelState.AddModelError("", message);
                return View(model);
            }

            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }

        // ── Return ──────────────────────────────────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Return(int id)
        {
            var loan = await _loanService.GetLoanByIdAsync(id);
            if (loan == null) return NotFound();

            if (loan.Status == "Returned")
            {
                TempData["Error"] = "This book has already been returned.";
                return RedirectToAction(nameof(Index));
            }

            return View(new ReturnBookViewModel { LoanId = id, ReturnDate = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Return(ReturnBookViewModel model)
        {
            var librarianId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var (success, message, fineAmount) = await _loanService.ReturnBookAsync(
                model.LoanId, librarianId);

            if (!success)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = message;
            if (fineAmount > 0)
                TempData["Fine"] = $"Late fine of {fineAmount:F2} BDT generated. Please collect from the member.";

            return RedirectToAction(nameof(Index));
        }

        // ── My Loans — User ─────────────────────────────────────

        [Authorize(Roles = "User")]
        public async Task<IActionResult> MyLoans()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var loans = await _loanService.GetMyLoansAsync(userId);
            return View(loans);
        }
    }
}