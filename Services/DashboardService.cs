using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;

namespace LibraryManagementSystem.Services
{
    /// <summary>
    /// Dashboard service implementation using views and repositories
    /// </summary>
    public class DashboardService
    {
        private readonly IReportRepository _reportRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILoanRepository _loanRepository;
        private readonly IBookRepository _bookRepository;

        public DashboardService(
            IReportRepository reportRepository,
            IUserRepository userRepository,
            ILoanRepository loanRepository,
            IBookRepository bookRepository)
        {
            _reportRepository = reportRepository;
            _userRepository = userRepository;
            _loanRepository = loanRepository;
            _bookRepository = bookRepository;
        }

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            // Get statistics from database view
            var stats = await _reportRepository.GetLibraryStatisticsAsync();

            return new DashboardViewModel
            {
                TotalBooks = stats.TotalBooks,
                AvailableBooks = stats.TotalAvailableCopies,
                BorrowedBooks = stats.ActiveLoans,
                TotalUsers = stats.ActiveUsers,
                TotalLoans = stats.TotalLoans,
                TotalReservations = stats.PendingReservations + stats.ReadyReservations + stats.ClaimedReservations,
                PendingFines = stats.UnpaidFines,
                OverdueBooks = stats.OverdueLoans
            };
        }

        public async Task<DashboardViewModel> GetDashboardWithDetailsAsync()
        {
            var stats = await _reportRepository.GetLibraryStatisticsAsync();
            var activeLoans = await _reportRepository.GetActiveLoansAsync();
            var overdueLoans = await _reportRepository.GetOverdueLoanViewAsync();

            return new DashboardViewModel
            {
                TotalBooks = stats.TotalBooks,
                AvailableBooks = stats.TotalAvailableCopies,
                BorrowedBooks = stats.ActiveLoans,
                TotalUsers = stats.ActiveUsers,
                TotalLoans = stats.TotalLoans,
                TotalReservations = stats.PendingReservations + stats.ReadyReservations + stats.ClaimedReservations,
                PendingFines = stats.UnpaidFines,
                OverdueBooks = stats.OverdueLoans,
                // Additional details (would need to extend ViewModel)
                // ActiveLoanCount = activeLoans.Count(),
                // OverdueLoanCount = overdueLoans.Count()
            };
        }

        public async Task<IEnumerable<ActiveLoanViewDto>> GetRecentActiveLoansAsync(int limit = 10)
        {
            var loans = await _reportRepository.GetActiveLoansAsync();
            return loans.OrderByDescending(l => l.IssueDate).Take(limit);
        }

        public async Task<IEnumerable<OverdueLoanViewDto>> GetOverdueLoansForDashboardAsync(int limit = 10)
        {
            var overdue = await _reportRepository.GetOverdueLoanViewAsync();
            return overdue.OrderByDescending(o => o.DaysOverdue).Take(limit);
        }

        public async Task<IEnumerable<BookAvailabilityViewDto>> GetLowStockBooksAsync(int threshold = 2)
        {
            var books = await _reportRepository.GetBookAvailabilityAsync();
            return books.Where(b => b.AvailableCopies <= threshold && b.AvailableCopies > 0)
                       .OrderBy(b => b.AvailableCopies);
        }

        public async Task<IEnumerable<MemberSummaryViewDto>> GetActiveMembersAsync(int limit = 10)
        {
            var members = await _reportRepository.GetMemberSummariesAsync();
            return members.Where(m => m.IsActive == 1)
                         .OrderByDescending(m => m.ActiveLoans)
                         .Take(limit);
        }
    }
}