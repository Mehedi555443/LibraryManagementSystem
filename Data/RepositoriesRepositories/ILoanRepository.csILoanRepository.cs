using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// Loan repository interface with specialized operations
    /// </summary>
    public interface ILoanRepository : IRepository<Loan>
    {
        /// <summary>
        /// Get all loans with related data
        /// </summary>
        Task<IEnumerable<Loan>> GetAllWithDetailsAsync();

        /// <summary>
        /// Get loan by ID with all related data
        /// </summary>
        Task<Loan?> GetLoanWithDetailsAsync(int id);

        /// <summary>
        /// Get loans for a specific user
        /// </summary>
        Task<IEnumerable<Loan>> GetLoansByUserAsync(int userId);

        /// <summary>
        /// Get active loans for a specific user
        /// </summary>
        Task<IEnumerable<Loan>> GetActiveLoansByUserAsync(int userId);

        /// <summary>
        /// Get loans for a specific book
        /// </summary>
        Task<IEnumerable<Loan>> GetLoansByBookAsync(int bookId);

        /// <summary>
        /// Get all overdue loans
        /// </summary>
        Task<IEnumerable<OverdueLoanDto>> GetOverdueLoansAsync();

        /// <summary>
        /// Borrow a book (uses stored procedure)
        /// </summary>
        Task<(bool Success, string Message)> BorrowBookAsync(int userId, int bookId, int issuedBy, DateTime dueDate);

        /// <summary>
        /// Return a book (uses stored procedure)
        /// </summary>
        Task<(bool Success, string Message, decimal FineAmount)> ReturnBookAsync(int loanId, int returnedBy);

        /// <summary>
        /// Get loan report with filters
        /// </summary>
        Task<IEnumerable<LoanReportDto>> GetLoanReportAsync(DateTime? startDate = null, DateTime? endDate = null, string? universityId = null, string? status = null);

        /// <summary>
        /// Check if user has active loan for a book
        /// </summary>
        Task<bool> HasActiveLoanForBookAsync(int userId, int bookId);

        /// <summary>
        /// Count active loans for a user
        /// </summary>
        Task<int> CountActiveLoansForUserAsync(int userId);

        /// <summary>
        /// Get user's current loan status
        /// </summary>
        Task<UserLoanStatusDto> GetUserLoanStatusAsync(int userId);
    }

    /// <summary>
    /// DTO for overdue loan information
    /// </summary>
    public class OverdueLoanDto
    {
        public int LoanId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string UniversityId { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public int DaysOverdue { get; set; }
    }

    /// <summary>
    /// DTO for loan report
    /// </summary>
    public class LoanReportDto
    {
        public int LoanId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string UniversityId { get; set; } = string.Empty;
        public string IssuedByName { get; set; } = string.Empty;
        public string? ReturnedByName { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? FineId { get; set; }
        public decimal? FineAmount { get; set; }
        public int? FinePaid { get; set; }
        public string DisplayStatus { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for user loan status
    /// </summary>
    public class UserLoanStatusDto
    {
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int OverdueLoans { get; set; }
        public int MaxBooksAllowed { get; set; }
        public bool CanBorrowMore { get; set; }
        public decimal UnpaidFines { get; set; }
        public bool HasRestrictions { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}