using LibraryManagementSystem.Data;
using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    public class LoanService : ILoanService
    {
        private readonly ApplicationDbContext _context;
        private readonly IReservationService _reservationService;
        private readonly ILoanRepository _loanRepository;

        public LoanService(
            ApplicationDbContext context,
            IReservationService reservationService,
            ILoanRepository loanRepository)
        {
            _context = context;
            _reservationService = reservationService;
            _loanRepository = loanRepository;
        }

        // ── Settings helper ────────────────────────────────────
        public async Task<LibrarySettings> GetSettingsAsync()
        {
            return await _context.LibrarySettings.FirstOrDefaultAsync()
                   ?? new LibrarySettings { FinePerDay = 5.00m, MaxHoldingDays = 14, MaxBooksPerUser = 3 };
        }

        // ── Queries ────────────────────────────────────────────

        public async Task<IEnumerable<Loan>> GetAllLoansAsync()
        {
            return await _context.Loans
                .Include(x => x.User)
                .Include(x => x.Book)
                .Include(x => x.Issuer)
                .OrderByDescending(x => x.IssueDate)
                .ToListAsync();
        }

        public async Task<Loan?> GetLoanByIdAsync(int id)
        {
            return await _context.Loans
                .Include(x => x.User)
                .Include(x => x.Book)
                .Include(x => x.Fine)
                .FirstOrDefaultAsync(x => x.LoanId == id);
        }

        public async Task<IEnumerable<Loan>> GetMyLoansAsync(int userId)
        {
            return await _context.Loans
                .Include(x => x.Book)
                    .ThenInclude(x => x.Author)
                .Include(x => x.Book)
                    .ThenInclude(x => x.Category)
                .Include(x => x.Fine)
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.IssueDate)
                .ToListAsync();
        }

        // ── Borrow ─────────────────────────────────────────────

        public async Task<(bool Success, string Message)> BorrowBookAsync(
            int userId, int bookId, int issuedBy, DateTime dueDate)
        {
            var settings = await GetSettingsAsync();

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return (false, "User not found.");

            var book = await _context.Books.FindAsync(bookId);
            if (book == null)
                return (false, "Book not found.");

            // Max books per user check
            var activeLoanCount = await _context.Loans
                .CountAsync(x => x.UserId == userId && x.Status == "Borrowed");
            if (activeLoanCount >= settings.MaxBooksPerUser)
                return (false, $"Member has reached the maximum loan limit of {settings.MaxBooksPerUser} book(s).");

            var alreadyBorrowed = await _context.Loans.AnyAsync(x =>
                x.UserId == userId && x.BookId == bookId && x.Status == "Borrowed");
            if (alreadyBorrowed)
                return (false, "Member already has this book on active loan.");

            // Check for a "Ready" reservation (copy already held for this user)
            var readyReservation = await _reservationService.GetReadyReservationAsync(userId, bookId);

            if (readyReservation != null)
            {
                await _reservationService.ClaimReservationAsync(readyReservation.ReservationId);
            }
            else
            {
                if (book.AvailableCopies <= 0)
                    return (false, "No copies available. Create a reservation for this member first.");

                book.AvailableCopies--;
            }

            _context.Loans.Add(new Loan
            {
                UserId     = userId,
                BookId     = bookId,
                IssuedBy   = issuedBy,
                BorrowType = "Normal",
                IssueDate  = DateTime.UtcNow,
                DueDate    = dueDate,
                Status     = "Borrowed",
                CreatedAt  = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return (true, "Loan issued successfully.");
        }

        // ── Return ─────────────────────────────────────────────

        public async Task<(bool Success, string Message, decimal FineAmount)> ReturnBookAsync(
            int loanId, int returnedBy)
        {
            var settings = await GetSettingsAsync();

            var loan = await _context.Loans
                .Include(x => x.Book)
                .FirstOrDefaultAsync(x => x.LoanId == loanId);

            if (loan == null)
                return (false, "Loan not found.", 0);
            if (loan.Status == "Returned")
                return (false, "Book has already been returned.", 0);

            var returnDate = DateTime.UtcNow;
            loan.Status      = "Returned";
            loan.ReturnDate  = returnDate;
            loan.ReturnedBy  = returnedBy;
            loan.UpdatedAt   = returnDate;

            // Fine calculation using admin-configured rate
            decimal fineAmount = 0;
            if (returnDate > loan.DueDate)
            {
                var overdueDays = (int)Math.Ceiling((returnDate - loan.DueDate).TotalDays);
                fineAmount = overdueDays * settings.FinePerDay;

                _context.Fines.Add(new Fine
                {
                    LoanId   = loan.LoanId,
                    Amount   = fineAmount,
                    FineDate = returnDate,
                    IsPaid   = false,
                    Remarks  = $"Overdue by {overdueDays} day(s) at {settings.FinePerDay} BDT/day."
                });
            }

            // Reservation promotion: if promoted, held copy stays reserved → don't increment
            var reserved = await _reservationService.PromoteNextPendingAsync(loan.BookId);
            if (!reserved && loan.Book != null)
                loan.Book.AvailableCopies++;

            await _context.SaveChangesAsync();

            var message = fineAmount > 0
                ? $"Book returned with a late fine of {fineAmount:F2} BDT."
                : "Book returned successfully.";

            return (true, message, fineAmount);
        }

        // ── Repository-backed queries (stored procedures / raw SQL) ──

        public async Task<IEnumerable<Loan>> GetActiveLoansByUserAsync(int userId)
            => await _loanRepository.GetActiveLoansByUserAsync(userId);

        public async Task<IEnumerable<OverdueLoanDto>> GetOverdueLoansAsync()
            => await _loanRepository.GetOverdueLoansAsync();

        public async Task<IEnumerable<LoanReportDto>> GetLoanReportAsync(
            DateTime? startDate = null, DateTime? endDate = null,
            string? universityId = null, string? status = null)
            => await _loanRepository.GetLoanReportAsync(startDate, endDate, universityId, status);

        public async Task<UserLoanStatusDto> GetUserLoanStatusAsync(int userId)
            => await _loanRepository.GetUserLoanStatusAsync(userId);

        public async Task<int> GetActiveLoanCountAsync(int userId)
            => await _loanRepository.CountActiveLoansForUserAsync(userId);

        public async Task<bool> CanUserBorrowAsync(int userId)
        {
            var settings = await GetSettingsAsync();
            var activeLoans = await _loanRepository.CountActiveLoansForUserAsync(userId);
            return activeLoans < settings.MaxBooksPerUser;
        }
    }
}
