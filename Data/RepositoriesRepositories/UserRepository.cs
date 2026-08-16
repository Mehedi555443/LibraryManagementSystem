using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using System.Data;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// User repository implementation with raw SQL
    /// </summary>
    public class UserRepository : BaseRepository<User>, IUserRepository
    {
        public UserRepository(ApplicationDbContext context) : base(context)
        {
        }

        private IQueryable<User> GetUserQuery()
        {
            return _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Include(u => u.Department);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            var normalizedEmail = (email ?? string.Empty).Trim();
            return await GetUserQuery()
                .FirstOrDefaultAsync(u => u.Email.ToUpper() == normalizedEmail.ToUpper());
        }

        public async Task<User?> GetUserByUniversityIdAsync(string universityId)
        {
            var normalizedUniversityId = (universityId ?? string.Empty).Trim();
            return await GetUserQuery()
                .FirstOrDefaultAsync(u => u.UniversityId.ToUpper() == normalizedUniversityId.ToUpper());
        }

        public async Task<User?> GetUserWithDetailsAsync(int userId)
        {
            return await GetUserQuery()
                .FirstOrDefaultAsync(u => u.UserId == userId);
        }

        public async Task<IEnumerable<User>> GetAllUsersWithDetailsAsync()
        {
            return await GetUserQuery()
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetUsersByRoleAsync(int roleId)
        {
            return await GetUserQuery()
                .Where(u => u.RoleId == roleId)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetUsersByDepartmentAsync(int departmentId)
        {
            return await GetUserQuery()
                .Where(u => u.DepartmentId == departmentId)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetActiveUsersAsync()
        {
            return await GetUserQuery()
                .Where(u => u.IsActive)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetUsersWithOverdueLoansAsync()
        {
            return await GetUserQuery()
                .Where(u => u.BorrowedLoans.Any(l => l.Status == "Borrowed" && l.DueDate < DateTime.UtcNow))
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetUsersWithUnpaidFinesAsync()
        {
            return await GetUserQuery()
                .Where(u => u.BorrowedLoans.Any(l => l.Fine != null && !l.Fine.IsPaid))
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<bool> EmailExistsAsync(string email, int excludeUserId = 0)
        {
            var normalizedEmail = email.Trim().ToUpper();
            return await _context.Users.AnyAsync(u =>
                u.UserId != excludeUserId && u.Email.ToUpper() == normalizedEmail);
        }

        public async Task<bool> UniversityIdExistsAsync(string universityId, int excludeUserId = 0)
        {
            var normalizedUniversityId = universityId.Trim().ToUpper();
            return await _context.Users.AnyAsync(u =>
                u.UserId != excludeUserId && u.UniversityId.ToUpper() == normalizedUniversityId);
        }

        public async Task<MemberSummaryDto> GetMemberSummaryAsync(int userId)
        {
            const string sql = @"
                SELECT *
                FROM vw_MemberSummary
                WHERE UserId = :p_UserId";

            var parameters = new[] { new OracleParameter("p_UserId", userId) };

            return await _context.Database
                .SqlQueryRaw<MemberSummaryDto>(sql, parameters)
                .FirstOrDefaultAsync() ?? new MemberSummaryDto();
        }

        public async Task<IEnumerable<MemberSummaryDto>> GetAllMemberSummariesAsync()
        {
            const string sql = "SELECT * FROM vw_MemberSummary ORDER BY MemberStatus, Name";

            return await _context.Database
                .SqlQueryRaw<MemberSummaryDto>(sql)
                .ToListAsync();
        }

        public async Task<UserDashboardDataDto> GetUserDashboardDataAsync(int userId)
        {
            var result = new UserDashboardDataDto();

            result.Loans = await _context.Loans
                .AsNoTracking()
                .Where(l => l.UserId == userId)
                .Include(l => l.Book)
                .Include(l => l.Issuer)
                .OrderByDescending(l => l.IssueDate)
                .ToListAsync();

            result.Reservations = await _context.Reservations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .Include(r => r.Book)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();

            result.Fines = await _context.Fines
                .AsNoTracking()
                .Where(f => f.Loan.UserId == userId)
                .Include(f => f.Loan)
                    .ThenInclude(l => l.Book)
                .OrderByDescending(f => f.FineDate)
                .ToListAsync();

            result.Stats = new UserSummaryStats
            {
                TotalLoans = await _context.Loans.CountAsync(l => l.UserId == userId),
                ActiveLoans = await _context.Loans.CountAsync(l => l.UserId == userId && l.Status == "Borrowed"),
                OverdueLoans = await _context.Loans.CountAsync(l => l.UserId == userId && l.Status == "Borrowed" && l.DueDate < DateTime.UtcNow),
                ActiveReservations = await _context.Reservations.CountAsync(r => r.UserId == userId && (r.Status == "Pending" || r.Status == "Ready")),
                UnpaidFines = await _context.Fines.Where(f => f.Loan.UserId == userId && !f.IsPaid).SumAsync(f => (decimal?)f.Amount) ?? 0m,
                TotalFines = await _context.Fines.Where(f => f.Loan.UserId == userId).SumAsync(f => (decimal?)f.Amount) ?? 0m
            };

            return result;
        }

        // Helper method for executing scalar queries
        private async Task<T> ExecuteScalarAsync<T>(string sql, OracleParameter[] parameters)
        {
            var connection = _context.Database.GetDbConnection();
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.AddRange(parameters);

            var result = await command.ExecuteScalarAsync();
            await connection.CloseAsync();

            return result is null or DBNull ? default! : (T)Convert.ChangeType(result, typeof(T))!;
        }
    }
}
