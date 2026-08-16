using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// User repository interface with specialized operations
    /// </summary>
    public interface IUserRepository : IRepository<User>
    {
        /// <summary>
        /// Get user by email
        /// </summary>
        Task<User?> GetUserByEmailAsync(string email);

        /// <summary>
        /// Get user by University ID
        /// </summary>
        Task<User?> GetUserByUniversityIdAsync(string universityId);

        /// <summary>
        /// Get user with role and department
        /// </summary>
        Task<User?> GetUserWithDetailsAsync(int userId);

        /// <summary>
        /// Get all users with role and department
        /// </summary>
        Task<IEnumerable<User>> GetAllUsersWithDetailsAsync();

        /// <summary>
        /// Get users by role
        /// </summary>
        Task<IEnumerable<User>> GetUsersByRoleAsync(int roleId);

        /// <summary>
        /// Get users by department
        /// </summary>
        Task<IEnumerable<User>> GetUsersByDepartmentAsync(int departmentId);

        /// <summary>
        /// Get active users
        /// </summary>
        Task<IEnumerable<User>> GetActiveUsersAsync();

        /// <summary>
        /// Get users with overdue loans
        /// </summary>
        Task<IEnumerable<User>> GetUsersWithOverdueLoansAsync();

        /// <summary>
        /// Get users with unpaid fines
        /// </summary>
        Task<IEnumerable<User>> GetUsersWithUnpaidFinesAsync();

        /// <summary>
        /// Check if email exists
        /// </summary>
        Task<bool> EmailExistsAsync(string email, int excludeUserId = 0);

        /// <summary>
        /// Check if University ID exists
        /// </summary>
        Task<bool> UniversityIdExistsAsync(string universityId, int excludeUserId = 0);

        /// <summary>
        /// Get member summary for a user
        /// </summary>
        Task<MemberSummaryDto> GetMemberSummaryAsync(int userId);

        /// <summary>
        /// Get all member summaries
        /// </summary>
        Task<IEnumerable<MemberSummaryDto>> GetAllMemberSummariesAsync();

        /// <summary>
        /// Get user dashboard data
        /// </summary>
        Task<UserDashboardDataDto> GetUserDashboardDataAsync(int userId);
    }

    /// <summary>
    /// DTO for member summary
    /// </summary>
    public class MemberSummaryDto
    {
        public int UserId { get; set; }
        public string UniversityId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? UserRole { get; set; }
        public string? Department { get; set; }
        public int IsActive { get; set; }
        public DateTime MemberSince { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int ReturnedLoans { get; set; }
        public string OverdueStatus { get; set; } = string.Empty;
        public int TotalReservations { get; set; }
        public int PendingReservations { get; set; }
        public int ReadyReservations { get; set; }
        public int ClaimedReservations { get; set; }
        public decimal TotalFines { get; set; }
        public decimal UnpaidFines { get; set; }
        public string FineStatus { get; set; } = string.Empty;
        public string MemberStatus { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for user dashboard data
    /// </summary>
    public class UserDashboardDataDto
    {
        public UserSummaryStats Stats { get; set; } = new();
        public List<Loan> Loans { get; set; } = new();
        public List<Reservation> Reservations { get; set; } = new();
        public List<Fine> Fines { get; set; } = new();
    }

    /// <summary>
    /// User summary statistics
    /// </summary>
    public class UserSummaryStats
    {
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int OverdueLoans { get; set; }
        public int ActiveReservations { get; set; }
        public decimal UnpaidFines { get; set; }
        public decimal TotalFines { get; set; }
    }
}