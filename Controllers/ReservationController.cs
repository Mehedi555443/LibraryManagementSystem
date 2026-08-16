using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    public class ReservationController : Controller
    {
        private readonly IReservationService _reservationService;
        private readonly IUserRepository _userRepository;
        private readonly IBookRepository _bookRepository;

        public ReservationController(
            IReservationService reservationService,
            IUserRepository userRepository,
            IBookRepository bookRepository)
        {
            _reservationService = reservationService;
            _userRepository = userRepository;
            _bookRepository = bookRepository;
        }

        // ── All Reservations — Admin/Librarian ──────────────────

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Index(string? uniId = null)
        {
            var reservations = await _reservationService.GetAllAsync();
            if (!string.IsNullOrWhiteSpace(uniId))
                reservations = reservations.Where(r =>
                    r.User?.UniversityId?.Contains(uniId, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();
            ViewBag.UniId = uniId;
            return View(reservations);
        }

        // ── Librarian creates reservation for a user (by Uni ID) ─

        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Create(int bookId)
        {
            var book = await _bookRepository.GetBookWithDetailsAsync(bookId);
            if (book == null) return NotFound();

            return View(new ReserveBookViewModel
            {
                BookId = book.BookId,
                BookTitle = book.Title
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Create(ReserveBookViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userRepository.GetUserByUniversityIdAsync(model.UniversityId);
            if (user == null)
            {
                ModelState.AddModelError("UniversityId", "No active user found with this University ID.");
                return View(model);
            }

            var librarianId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var (success, message) = await _reservationService
                .ReserveBookAsync(user.UserId, model.BookId, librarianId);

            if (!success)
            {
                ModelState.AddModelError("", message);
                return View(model);
            }

            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }

        // ── User self-reserve from Browse Books ─────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> SelfReserve(int bookId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var (success, message) = await _reservationService
                .ReserveBookAsync(userId, bookId, userId);

            if (success)
                TempData["Success"] = message;
            else
                TempData["Error"] = message;

            return RedirectToAction("Browse", "Book");
        }

        // ── Cancel — Admin/Librarian ────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Cancel(int id)
        {
            var (success, message) = await _reservationService.CancelAsync(id);

            if (success)
                TempData["Success"] = message;
            else
                TempData["Error"] = message;

            return RedirectToAction(nameof(Index));
        }

        // ── User cancels their own reservation ──────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> UserCancel(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var reservation = await _reservationService.GetByIdAsync(id);
            if (reservation == null || reservation.UserId != userId)
            {
                TempData["Error"] = "Reservation not found.";
                return RedirectToAction(nameof(MyReservations));
            }

            var (success, message) = await _reservationService.CancelAsync(id, userId);

            if (success)
                TempData["Success"] = message;
            else
                TempData["Error"] = message;

            return RedirectToAction(nameof(MyReservations));
        }

        // ── My Reservations — User ──────────────────────────────

        [Authorize(Roles = "User")]
        public async Task<IActionResult> MyReservations()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var reservations = await _reservationService.GetMyReservationsAsync(userId);
            return View(reservations);
        }
    }
}