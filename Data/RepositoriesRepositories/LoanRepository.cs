using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using System.Data;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// Loan repository implementation with raw SQL and stored procedures
    /// </summary>
    public class LoanRepository : BaseRepository<Loan>, ILoanRepository
    {
        public LoanRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Loan>> GetAllWithDetailsAsync()
        {
            const string sql = @"
                SELECT 
                    l.LoanId, l.UserId, l.BookId, l.IssuedBy, l.ReturnedBy,
                    l.BorrowType, l.IssueDate, l.DueDate, l.ReturnDate,
                    l.Status, l.CreatedAt, l.UpdatedAt,
                    u.UserId AS User_UserId,
                    u.Name AS User_Name,
                    u.UniversityId AS User_UniversityId,
                    u.Email AS User_Email,
                    b.BookId AS Book_BookId,
                    b.Title AS Book_Title,
                    b.ISBN AS Book_ISBN,
                    issuer.UserId AS Issuer_UserId,
                    issuer.Name AS Issuer_Name,
                    returner.UserId AS Returner_UserId,
                    returner.Name AS Returner_Name
                FROM Loans l
                LEFT JOIN Users u ON l.UserId = u.UserId
                LEFT JOIN Books b ON l.BookId = b.BookId
                LEFT JOIN Users issuer ON l.IssuedBy = issuer.UserId
                LEFT JOIN Users returner ON l.ReturnedBy = returner.UserId
                ORDER BY l.IssueDate DESC";

            return await ExecuteRawSqlAsync(sql);
        }

        public async Task<Loan?> GetLoanWithDetailsAsync(int id)
        {
            const string sql = @"
                SELECT 
                    l.LoanId, l.UserId, l.BookId, l.IssuedBy, l.ReturnedBy,
                    l.BorrowType, l.IssueDate, l.DueDate, l.ReturnDate,
                    l.Status, l.CreatedAt, l.UpdatedAt,
                    u.UserId AS User_UserId,
                    u.Name AS User_Name,
                    u.UniversityId AS User_UniversityId,
                    u.Email AS User_Email,
                    b.BookId AS Book_BookId,
                    b.Title AS Book_Title,
                    b.ISBN AS Book_ISBN,
                    issuer.UserId AS Issuer_UserId,
                    issuer.Name AS Issuer_Name,
                    returner.UserId AS Returner_UserId,
                    returner.Name AS Returner_Name
                FROM Loans l
                LEFT JOIN Users u ON l.UserId = u.UserId
                LEFT JOIN Books b ON l.BookId = b.BookId
                LEFT JOIN Users issuer ON l.IssuedBy = issuer.UserId
                LEFT JOIN Users returner ON l.ReturnedBy = returner.UserId
                WHERE l.LoanId = :p_LoanId";

            var result = await ExecuteRawSqlAsync(sql, new OracleParameter("p_LoanId", id));
            return result.FirstOrDefault();
        }

        public async Task<IEnumerable<Loan>> GetLoansByUserAsync(int userId)
        {
            const string sql = @"
                SELECT 
                    l.LoanId, l.UserId, l.BookId, l.IssuedBy, l.ReturnedBy,
                    l.BorrowType, l.IssueDate, l.DueDate, l.ReturnDate,
                    l.Status, l.CreatedAt, l.UpdatedAt,
                    b.Title AS Book_Title,
                    b.ISBN AS Book_ISBN
                FROM Loans l
                LEFT JOIN Books b ON l.BookId = b.BookId
                WHERE l.UserId = :p_UserId
                ORDER BY l.IssueDate DESC";

            return await ExecuteRawSqlAsync(sql, new OracleParameter("p_UserId", userId));
        }

        public async Task<IEnumerable<Loan>> GetActiveLoansByUserAsync(int userId)
        {
            const string sql = @"
                SELECT 
                    l.LoanId, l.UserId, l.BookId, l.IssuedBy, l.ReturnedBy,
                    l.BorrowType, l.IssueDate, l.DueDate, l.ReturnDate,
                    l.Status, l.CreatedAt, l.UpdatedAt,
                    b.Title AS Book_Title,
                    b.ISBN AS Book_ISBN,
                    a.AuthorName
                FROM Loans l
                LEFT JOIN Books b ON l.BookId = b.BookId
                LEFT JOIN Authors a ON b.AuthorId = a.AuthorId
                WHERE l.UserId = :p_UserId AND l.Status = 'Borrowed'
                ORDER BY l.IssueDate DESC";

            return await ExecuteRawSqlAsync(sql, new OracleParameter("p_UserId", userId));
        }

        public async Task<IEnumerable<Loan>> GetLoansByBookAsync(int bookId)
        {
            const string sql = @"
                SELECT 
                    l.LoanId, l.UserId, l.BookId, l.IssuedBy, l.ReturnedBy,
                    l.BorrowType, l.IssueDate, l.DueDate, l.ReturnDate,
                    l.Status, l.CreatedAt, l.UpdatedAt,
                    u.Name AS User_Name,
                    u.UniversityId AS User_UniversityId
                FROM Loans l
                LEFT JOIN Users u ON l.UserId = u.UserId
                WHERE l.BookId = :p_BookId
                ORDER BY l.IssueDate DESC";

            return await ExecuteRawSqlAsync(sql, new OracleParameter("p_BookId", bookId));
        }

        public async Task<IEnumerable<OverdueLoanDto>> GetOverdueLoansAsync()
        {
            var cursor = new OracleParameter("p_Cursor", OracleDbType.RefCursor, ParameterDirection.Output);

            await _context.Database.ExecuteSqlRawAsync(
                "BEGIN usp_GetOverdueLoans(:p_Cursor); END;",
                cursor);

            // Simplified approach using raw SQL
            const string sql = @"
                SELECT 
                    l.LoanId,
                    u.Name AS MemberName,
                    u.UniversityId,
                    b.Title AS BookTitle,
                    b.ISBN,
                    l.IssueDate,
                    l.DueDate,
                    CEIL(EXTRACT(DAY FROM (CURRENT_TIMESTAMP - l.DueDate))) AS DaysOverdue
                FROM Loans l
                JOIN Users u ON l.UserId = u.UserId
                JOIN Books b ON l.BookId = b.BookId
                WHERE l.Status = 'Borrowed'
                  AND l.DueDate < CURRENT_TIMESTAMP
                ORDER BY DaysOverdue DESC";

            return await _context.Database
                .SqlQueryRaw<OverdueLoanDto>(sql)
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> BorrowBookAsync(int userId, int bookId, int issuedBy, DateTime dueDate)
        {
            var result = new OracleParameter("p_Result", OracleDbType.Varchar2, 20, ParameterDirection.Output);
            var message = new OracleParameter("p_Message", OracleDbType.Varchar2, 200, ParameterDirection.Output);

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "BEGIN usp_BorrowBook(:p_UserId, :p_BookId, :p_IssuedBy, :p_DueDate, :p_Result, :p_Message); END;",
                    new OracleParameter("p_UserId", userId),
                    new OracleParameter("p_BookId", bookId),
                    new OracleParameter("p_IssuedBy", issuedBy),
                    new OracleParameter("p_DueDate", dueDate),
                    result,
                    message
                );

                var success = result.Value?.ToString() == "SUCCESS";
                var msg = message.Value?.ToString() ?? "Unknown error";

                return (success, msg);
            }
            catch (Exception ex)
            {
                return (false, $"Error borrowing book: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message, decimal FineAmount)> ReturnBookAsync(int loanId, int returnedBy)
        {
            var fineAmount = new OracleParameter("p_FineAmount", OracleDbType.Decimal, ParameterDirection.Output);
            var result = new OracleParameter("p_Result", OracleDbType.Varchar2, 20, ParameterDirection.Output);
            var message = new OracleParameter("p_Message", OracleDbType.Varchar2, 200, ParameterDirection.Output);

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "BEGIN usp_ReturnBook(:p_LoanId, :p_ReturnedBy, :p_FineAmount, :p_Result, :p_Message); END;",
                    new OracleParameter("p_LoanId", loanId),
                    new OracleParameter("p_ReturnedBy", returnedBy),
                    fineAmount,
                    result,
                    message
                );

                var success = result.Value?.ToString() == "SUCCESS";
                var msg = message.Value?.ToString() ?? "Unknown error";
                var fine = fineAmount.Value != DBNull.Value ? Convert.ToDecimal(fineAmount.Value) : 0;

                return (success, msg, fine);
            }
            catch (Exception ex)
            {
                return (false, $"Error returning book: {ex.Message}", 0);
            }
        }

        public async Task<IEnumerable<LoanReportDto>> GetLoanReportAsync(DateTime? startDate = null, DateTime? endDate = null, string? universityId = null, string? status = null)
        {
            const string sql = @"
                SELECT 
                    l.LoanId,
                    b.Title AS BookTitle,
                    b.ISBN,
                    u.Name AS MemberName,
                    u.UniversityId,
                    issuer.Name AS IssuedByName,
                    returner.Name AS ReturnedByName,
                    l.IssueDate,
                    l.DueDate,
                    l.ReturnDate,
                    l.Status,
                    f.FineId,
                    f.Amount AS FineAmount,
                    CASE WHEN f.IsPaid = 1 THEN 1 ELSE 0 END AS FinePaid,
                    CASE 
                        WHEN l.Status = 'Borrowed' AND l.DueDate < CURRENT_TIMESTAMP 
                        THEN 'Overdue'
                        WHEN l.Status = 'Returned' AND l.ReturnDate > l.DueDate
                        THEN 'Returned Late'
                        ELSE l.Status
                    END AS DisplayStatus
                FROM Loans l
                LEFT JOIN Books b ON l.BookId = b.BookId
                LEFT JOIN Users u ON l.UserId = u.UserId
                LEFT JOIN Users issuer ON l.IssuedBy = issuer.UserId
                LEFT JOIN Users returner ON l.ReturnedBy = returner.UserId
                LEFT JOIN Fines f ON l.LoanId = f.LoanId
                WHERE (:p_StartDate IS NULL OR l.IssueDate >= :p_StartDate)
                  AND (:p_EndDate IS NULL OR l.IssueDate <= :p_EndDate)
                  AND (:p_UniversityId IS NULL OR UPPER(u.UniversityId) LIKE '%' || UPPER(:p_UniversityId) || '%')
                  AND (:p_Status IS NULL OR l.Status = :p_Status)
                ORDER BY l.IssueDate DESC";

            var parameters = new[]
            {
                new OracleParameter("p_StartDate", (object?)startDate ?? DBNull.Value),
                new OracleParameter("p_EndDate", (object?)endDate ?? DBNull.Value),
                new OracleParameter("p_UniversityId", (object?)universityId ?? DBNull.Value),
                new OracleParameter("p_Status", (object?)status ?? DBNull.Value)
            };

            return await _context.Database
                .SqlQueryRaw<LoanReportDto>(sql, parameters)
                .ToListAsync();
        }

        public async Task<bool> HasActiveLoanForBookAsync(int userId, int bookId)
        {
            return await _context.Loans.AnyAsync(l =>
                l.UserId == userId && l.BookId == bookId && l.Status == "Borrowed");
        }

        public async Task<int> CountActiveLoansForUserAsync(int userId)
        {
            return await _context.Loans.CountAsync(l => l.UserId == userId && l.Status == "Borrowed");
        }

        public async Task<UserLoanStatusDto> GetUserLoanStatusAsync(int userId)
        {
            const string sql = @"
                SELECT 
                    u.UserId,
                    u.Name,
                    (SELECT COUNT(*) FROM Loans WHERE UserId = u.UserId) AS TotalLoans,
                    (SELECT COUNT(*) FROM Loans WHERE UserId = u.UserId AND Status = 'Borrowed') AS ActiveLoans,
                    (SELECT COUNT(*) FROM Loans WHERE UserId = u.UserId AND Status = 'Borrowed' AND DueDate < CURRENT_TIMESTAMP) AS OverdueLoans,
                    (SELECT NVL(MaxBooksPerUser, 3) FROM LibrarySettings WHERE Id = 1) AS MaxBooksAllowed,
                    CASE 
                        WHEN (SELECT COUNT(*) FROM Loans WHERE UserId = u.UserId AND Status = 'Borrowed') < 
                             (SELECT NVL(MaxBooksPerUser, 3) FROM LibrarySettings WHERE Id = 1)
                        THEN 1 ELSE 0 
                    END AS CanBorrowMore,
                    (SELECT NVL(SUM(f.Amount), 0) FROM Fines f JOIN Loans l ON f.LoanId = l.LoanId WHERE l.UserId = u.UserId AND f.IsPaid = 0) AS UnpaidFines,
                    CASE 
                        WHEN u.IsActive = 0 THEN 1
                        WHEN (SELECT NVL(SUM(f.Amount), 0) FROM Fines f JOIN Loans l ON f.LoanId = l.LoanId WHERE l.UserId = u.UserId AND f.IsPaid = 0) > 0 THEN 1
                        ELSE 0
                    END AS HasRestrictions,
                    CASE 
                        WHEN u.IsActive = 0 THEN 'Inactive'
                        WHEN (SELECT NVL(SUM(f.Amount), 0) FROM Fines f JOIN Loans l ON f.LoanId = l.LoanId WHERE l.UserId = u.UserId AND f.IsPaid = 0) > 0 THEN 'Restricted'
                        WHEN (SELECT COUNT(*) FROM Loans WHERE UserId = u.UserId AND Status = 'Borrowed' AND DueDate < CURRENT_TIMESTAMP) > 0 THEN 'Has Overdue'
                        WHEN (SELECT COUNT(*) FROM Loans WHERE UserId = u.UserId AND Status = 'Borrowed') > 0 THEN 'Active Borrower'
                        ELSE 'Active'
                    END AS Status
                FROM Users u
                WHERE u.UserId = :p_UserId";

            var parameters = new[] { new OracleParameter("p_UserId", userId) };

            return await _context.Database
                .SqlQueryRaw<UserLoanStatusDto>(sql, parameters)
                .FirstOrDefaultAsync() ?? new UserLoanStatusDto();
        }
    }
}
