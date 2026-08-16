using LibraryManagementSystem.Services;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportController : Controller
    {
        private readonly ReportService _reportService;
        private readonly ILoanService _loanService;
        private readonly IReservationService _reservationService;

        public ReportController(
            ReportService reportService,
            ILoanService loanService,
            IReservationService reservationService)
        {
            _reportService = reportService;
            _loanService = loanService;
            _reservationService = reservationService;
        }

        public async Task<IActionResult> Index()
            => View(await _reportService.GetReportAsync());

        public async Task<IActionResult> LoanReport(string? uniId = null)
        {
            var loanList = await _reportService.GetLoanReportAsync();
            if (!string.IsNullOrWhiteSpace(uniId))
                loanList = loanList.Where(l =>
                    l.User?.UniversityId?.Contains(uniId, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();

            ViewBag.UniId = uniId;
            ViewBag.TopBooks = await _reportService.GetMostBorrowedBooksAsync();
            return View(loanList);
        }

        public async Task<IActionResult> FineReport(string? uniId = null)
        {
            var fines = await _reportService.GetFineReportAsync();
            if (!string.IsNullOrWhiteSpace(uniId))
                fines = fines.Where(f =>
                    f.Loan?.User?.UniversityId?.Contains(uniId, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();

            ViewBag.UniId = uniId;
            return View(fines);
        }

        public async Task<IActionResult> ReservationReport(string? uniId = null)
        {
            var reservations = await _reservationService.GetAllAsync();
            if (!string.IsNullOrWhiteSpace(uniId))
                reservations = reservations.Where(r =>
                    r.User?.UniversityId?.Contains(uniId, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();
            ViewBag.UniId = uniId;
            return View(reservations);
        }

        public async Task<IActionResult> MostBorrowedBooks()
            => View(await _reportService.GetMostBorrowedBooksAsync());

        public async Task<IActionResult> ActiveReaders()
            => View(await _reportService.GetUserActivityAsync());

        public async Task<IActionResult> DepartmentStatistics()
            => View(await _reportService.GetMemberSummariesAsync());
    }
}
