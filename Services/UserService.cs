using LibraryManagementSystem.Data;
using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;

namespace LibraryManagementSystem.Services
{
    /// <summary>
    /// User service implementation using repository pattern
    /// </summary>
    public class UserService
    {
        private readonly IUserRepository _userRepository;
        private readonly ILoanRepository _loanRepository;
        private readonly IBookRepository _bookRepository;
        private readonly ApplicationDbContext _context;  // ✅ ADDED - No reflection needed
        private readonly PasswordHasher<User> _passwordHasher;

        public UserService(
            IUserRepository userRepository,
            ILoanRepository loanRepository,
            IBookRepository bookRepository,
            ApplicationDbContext context)  // ✅ ADDED context parameter
        {
            _userRepository = userRepository;
            _loanRepository = loanRepository;
            _bookRepository = bookRepository;
            _context = context;  // ✅ Use injected context
            _passwordHasher = new PasswordHasher<User>();
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _userRepository.GetUserByEmailAsync(email);
        }

        public bool VerifyPassword(User user, string password)
        {
            if (string.IsNullOrEmpty(user.PasswordHash)) return false;

            try
            {
                var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
                return result == PasswordVerificationResult.Success
                    || result == PasswordVerificationResult.SuccessRehashNeeded;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllUsersWithDetailsAsync();
            return users.ToList();
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _userRepository.GetUserWithDetailsAsync(id);
        }

        public async Task CreateUserAsync(User user)
        {
            await _userRepository.AddAsync(user);
        }

        public async Task UpdateUserAsync(User user)
        {
            // Users returned for display include Role and Department but are intentionally no-tracking.
            // Updating that whole graph can attach a second Role instance after validation has loaded one.
            // Update a single tracked user record instead, keeping navigation properties out of the change set.
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == user.UserId);
            if (existingUser is null)
                return;

            existingUser.UniversityId = user.UniversityId;
            existingUser.Name = user.Name;
            existingUser.Email = user.Email;
            existingUser.Phone = user.Phone;
            existingUser.PasswordHash = user.PasswordHash;
            existingUser.RoleId = user.RoleId;
            existingUser.DepartmentId = user.DepartmentId;
            existingUser.MustChangePassword = user.MustChangePassword;
            existingUser.IsActive = user.IsActive;
            existingUser.UpdatedAt = user.UpdatedAt ?? DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        public async Task<User?> UpdateProfileAsync(int userId, string universityId, string name, string email, string phone, int? departmentId)
        {
            // Load a tracked entity so a profile update cannot accidentally overwrite role, password, or account-status fields.
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user is null) return null;

            user.UniversityId = universityId.Trim();
            user.Name = name.Trim();
            user.Email = email.Trim();
            user.Phone = phone.Trim();
            user.DepartmentId = departmentId;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return await _context.Users.Include(u => u.Role).FirstAsync(u => u.UserId == userId);
        }

        public async Task<(bool Success, string Message)> DeleteUserAsync(int id)
        {
            var hasHistory = await _context.Loans.AnyAsync(l => l.UserId == id || l.IssuedBy == id || l.ReturnedBy == id)
                || await _context.Reservations.AnyAsync(r => r.UserId == id);
            if (hasHistory)
                return (false, "This user has loan or reservation history and cannot be deleted. Set the account inactive instead to preserve library records.");

            var deleted = await _userRepository.DeleteAsync(id);
            return deleted ? (true, "User deleted successfully.") : (false, "User record was not found.");
        }

        public async Task<bool> EmailExistsAsync(string email, int userId = 0)
        {
            return await _userRepository.EmailExistsAsync(email, userId);
        }

        public async Task<bool> UniversityIdExistsAsync(string universityId, int userId = 0)
        {
            return await _userRepository.UniversityIdExistsAsync(universityId, userId);
        }

        public async Task<User?> GetUserByUniversityIdAsync(string universityId)
        {
            return await _userRepository.GetUserByUniversityIdAsync(universityId);
        }

        public async Task<List<Loan>> GetMyLoansAsync(int userId)
        {
            var loans = await _loanRepository.GetLoansByUserAsync(userId);
            return loans.ToList();
        }

        public async Task<List<Reservation>> GetMyReservationsAsync(int userId)
        {
            return await _context.Reservations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();
        }

        public async Task<List<Fine>> GetMyFinesAsync(int userId)
        {
            return await _context.Fines
                .AsNoTracking()
                .Where(f => f.Loan.UserId == userId)
                .Include(f => f.Loan)
                    .ThenInclude(l => l.Book)
                .OrderByDescending(f => f.FineDate)
                .ToListAsync();
        }

        public async Task<MemberSummaryDto> GetMemberSummaryAsync(int userId)
        {
            return await _userRepository.GetMemberSummaryAsync(userId);
        }

        public async Task<IEnumerable<MemberSummaryDto>> GetAllMemberSummariesAsync()
        {
            return await _userRepository.GetAllMemberSummariesAsync();
        }

        public async Task<UserDashboardDataDto> GetUserDashboardDataAsync(int userId)
        {
            return await _userRepository.GetUserDashboardDataAsync(userId);
        }
    }
}
