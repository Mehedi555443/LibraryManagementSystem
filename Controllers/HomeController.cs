using LibraryManagementSystem.Services;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "User")]
    public class HomeController : Controller
    {
        private readonly UserService _userService;
        private readonly RecommendationService _recommendationService;
        private readonly ILoanService _loanService;
        private readonly IReservationService _reservationService;

        public HomeController(
            UserService userService,
            RecommendationService recommendationService,
            ILoanService loanService,
            IReservationService reservationService)
        {
            _userService = userService;
            _recommendationService = recommendationService;
            _loanService = loanService;
            _reservationService = reservationService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var model = new UserDashboardViewModel
            {
                Loans = (await _loanService.GetMyLoansAsync(userId)).ToList(),
                Reservations = (await _reservationService.GetMyReservationsAsync(userId)).ToList(),
                Fines = await _userService.GetMyFinesAsync(userId),
                RecommendedBooks = await _recommendationService.GetRecommendationsAsync(userId)
            };

            return View(model);
        }
    }
}