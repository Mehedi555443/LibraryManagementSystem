using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Services.Interfaces
{
    /// <summary>
    /// Service interface for loan operations
    /// </summary>
    public interface ILoanService
    {
        /// <summary>
        /// Get all loans with details
        /// </summary>
        Task<IEnumerable<Loan>> GetAllLoansAsync();

        /// <summary>
        /// Get loan by ID with details
        /// </summary>
        Task<Loan?> GetLoanByIdAsync(int id);

        /// <summary>
        /// Get user's loans
        /// </summary>
        Task<IEnumerable<Loan>> GetMyLoansAsync(int userId);

        /// <summary>
        /// Get user's active loans
        /// </summary>
        Task<IEnumerable<Loan>> GetActiveLoansByUserAsync(int userId);

        /// <summary>
        /// Borrow a book
        /// </summary>
        Task<(bool Success, string Message)> BorrowBookAsync(int userId, int bookId, int issuedBy, DateTime dueDate);

        /// <summary>
        /// Return a book
        /// </summary>
        Task<(bool Success, string Message, decimal FineAmount)> ReturnBookAsync(int loanId, int returnedBy);

        /// <summary>
        /// Get overdue loans
        /// </summary>
        Task<IEnumerable<OverdueLoanDto>> GetOverdueLoansAsync();

        /// <summary>
        /// Get loan report with filters
        /// </summary>
        Task<IEnumerable<LoanReportDto>> GetLoanReportAsync(DateTime? startDate = null, DateTime? endDate = null, string? universityId = null, string? status = null);

        /// <summary>
        /// Get library settings
        /// </summary>
        Task<LibrarySettings> GetSettingsAsync();

        /// <summary>
        /// Get user loan status
        /// </summary>
        Task<UserLoanStatusDto> GetUserLoanStatusAsync(int userId);

        /// <summary>
        /// Check if user can borrow more books
        /// </summary>
        Task<bool> CanUserBorrowAsync(int userId);

        /// <summary>
        /// Count active loans for user
        /// </summary>
        Task<int> GetActiveLoanCountAsync(int userId);
    }
}