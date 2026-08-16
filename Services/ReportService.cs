using LibraryManagementSystem.Data;
using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services.Interfaces;
using LibraryManagementSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    /// <summary>
    /// Report service implementation using database views
    /// </summary>
    public class ReportService
    {
        private readonly IReportRepository _reportRepository;
        private readonly ILoanRepository _loanRepository;
        private readonly IBookRepository _bookRepository;
        private readonly ApplicationDbContext _context;

        public ReportService(
            IReportRepository reportRepository,
            ILoanRepository loanRepository,
            IBookRepository bookRepository,
            ApplicationDbContext context)
        {
            _reportRepository = reportRepository;
            _loanRepository = loanRepository;
            _bookRepository = bookRepository;
            _context = context;
        }

        public async Task<ReportViewModel> GetReportAsync()
        {
            var stats = await _reportRepository.GetLibraryStatisticsAsync();

            return new ReportViewModel
            {
                TotalBooks = stats.TotalBooks,
                TotalLoans = stats.TotalLoans,
                BorrowedBooks = stats.ActiveLoans,
                ReturnedBooks = stats.CompletedLoans,
                TotalReservations = stats.PendingReservations + stats.ReadyReservations + stats.ClaimedReservations,
                PendingReservations = stats.PendingReservations,
                TotalFines = stats.TotalFines,
                TotalFineAmount = stats.UnpaidFineAmount
            };
        }

        public async Task<List<Loan>> GetLoanReportAsync()
        {
            return await _context.Loans
                .AsNoTracking()
                .Include(l => l.User)
                .Include(l => l.Book)
                .Include(l => l.Issuer)
                .Include(l => l.Returner)
                .Include(l => l.Fine)
                .OrderByDescending(l => l.IssueDate)
                .ToListAsync();
        }

        public async Task<List<Fine>> GetFineReportAsync()
        {
            return await _context.Fines
                .AsNoTracking()
                .Include(f => f.Loan)
                    .ThenInclude(l => l.Book)
                .Include(f => f.Loan)
                    .ThenInclude(l => l.User)
                .OrderByDescending(f => f.FineDate)
                .ToListAsync();
        }

        public async Task<List<Reservation>> GetReservationReportAsync()
        {
            return await _context.Reservations
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();
        }

        public async Task<List<Book>> GetMostBorrowedBooksAsync()
        {
            return await _context.Books
                .AsNoTracking()
                .Include(b => b.Author)
                .Include(b => b.Category)
                .Include(b => b.Loans)
                .OrderByDescending(b => b.Loans.Count)
                .ThenBy(b => b.Title)
                .Take(20)
                .ToListAsync();
        }

        public async Task<LibraryStatisticsDto> GetLibraryStatisticsAsync()
        {
            return await _reportRepository.GetLibraryStatisticsAsync();
        }

        public async Task<IEnumerable<ActiveLoanViewDto>> GetActiveLoansAsync()
        {
            return await _reportRepository.GetActiveLoansAsync();
        }

        public async Task<IEnumerable<MemberSummaryViewDto>> GetMemberSummariesAsync()
        {
            return await _reportRepository.GetMemberSummariesAsync();
        }

        public async Task<IEnumerable<BookAvailabilityViewDto>> GetBookAvailabilityAsync()
        {
            return await _reportRepository.GetBookAvailabilityAsync();
        }

        public async Task<IEnumerable<OverdueLoanViewDto>> GetOverdueLoanViewAsync()
        {
            return await _reportRepository.GetOverdueLoanViewAsync();
        }

        public async Task<IEnumerable<ReservationStatusViewDto>> GetReservationStatusAsync()
        {
            return await _reportRepository.GetReservationStatusAsync();
        }

        public async Task<IEnumerable<DailyTransactionViewDto>> GetDailyTransactionSummaryAsync()
        {
            return await _reportRepository.GetDailyTransactionSummaryAsync();
        }

        public async Task<IEnumerable<CategoryPopularityViewDto>> GetCategoryPopularityAsync()
        {
            return await _reportRepository.GetCategoryPopularityAsync();
        }

        public async Task<IEnumerable<AuthorProductivityViewDto>> GetAuthorProductivityAsync()
        {
            return await _reportRepository.GetAuthorProductivityAsync();
        }

        public async Task<IEnumerable<UserActivityViewDto>> GetUserActivityAsync()
        {
            return await _reportRepository.GetUserActivityAsync();
        }

    }
}
