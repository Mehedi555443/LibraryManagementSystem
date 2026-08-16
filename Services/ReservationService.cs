using LibraryManagementSystem.Data;
using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    /// <summary>
    /// Reservation service implementation using stored procedures
    /// </summary>
    public class ReservationService : IReservationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IBookRepository _bookRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILoanRepository _loanRepository;

        public ReservationService(
            ApplicationDbContext context,
            IBookRepository bookRepository,
            IUserRepository userRepository,
            ILoanRepository loanRepository)
        {
            _context = context;
            _bookRepository = bookRepository;
            _userRepository = userRepository;
            _loanRepository = loanRepository;
        }

        public async Task<IEnumerable<Reservation>> GetAllAsync()
        {
            // Clean expired reservations first
            await CleanExpiredReservationsAsync();

            return await _context.Reservations
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .OrderBy(r => r.Status == "Ready" ? 1 : r.Status == "Pending" ? 2 : r.Status == "Claimed" ? 3 : 4)
                .ThenByDescending(r => r.ReservationDate)
                .ToListAsync();
        }

        public async Task<Reservation?> GetByIdAsync(int id)
        {
            return await _context.Reservations
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Book)
                .FirstOrDefaultAsync(r => r.ReservationId == id);
        }

        public async Task<IEnumerable<Reservation>> GetMyReservationsAsync(int userId)
        {
            return await _context.Reservations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> ReserveBookAsync(int userId, int bookId, int librarianId)
        {
            await CleanExpiredReservationsAsync();

            // Validate user exists and is active
            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsActive)
                return (false, "User not found or inactive.");

            // Validate book exists
            var book = await _context.Books.FindAsync(bookId);
            if (book == null)
                return (false, "Book not found.");

            // Check if book is available
            if (book.AvailableCopies > 0)
                return (false, "Book is currently available. Use borrow instead of reservation.");

            // Check if user already has this book on loan
            var hasActiveLoan = await _loanRepository.HasActiveLoanForBookAsync(userId, bookId);
            if (hasActiveLoan)
                return (false, "User already has this book on loan.");

            var alreadyReserved = await _context.Reservations.AnyAsync(r =>
                r.UserId == userId && r.BookId == bookId &&
                (r.Status == "Pending" || r.Status == "Ready"));
            if (alreadyReserved)
                return (false, "User already has an active reservation for this book.");

            _context.Reservations.Add(new Reservation
            {
                UserId = userId,
                BookId = bookId,
                ReservationDate = DateTime.UtcNow,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
            return (true, "Reservation created successfully.");
        }

        public async Task<(bool Success, string Message)> CancelAsync(int reservationId, int? userId = null)
        {
            // Validate reservation exists
            var reservation = await _context.Reservations
                .Include(r => r.Book)
                .FirstOrDefaultAsync(r => r.ReservationId == reservationId);
            if (reservation == null)
                return (false, "Reservation not found.");

            // If userId provided, verify ownership
            if (userId.HasValue && reservation.UserId != userId.Value)
                return (false, "You can only cancel your own reservations.");

            // Check if reservation can be cancelled
            if (reservation.Status == "Claimed")
                return (false, "Cannot cancel a reservation that has already been claimed.");

            if (reservation.Status is "Cancelled" or "Expired")
                return (false, "Reservation is already closed.");

            var wasReady = reservation.Status == "Ready";
            reservation.Status = "Cancelled";
            reservation.UpdatedAt = DateTime.UtcNow;
            var promoted = wasReady && await PromoteNextPendingAsync(reservation.BookId, saveChanges: false);
            if (wasReady && !promoted && reservation.Book != null)
                reservation.Book.AvailableCopies++;

            await _context.SaveChangesAsync();
            return (true, "Reservation cancelled successfully.");
        }

        public async Task<bool> PromoteNextPendingAsync(int bookId)
            => await PromoteNextPendingAsync(bookId, saveChanges: true);

        private async Task<bool> PromoteNextPendingAsync(int bookId, bool saveChanges)
        {
            var reservation = await _context.Reservations
                .Where(r => r.BookId == bookId && r.Status == "Pending")
                .OrderBy(r => r.ReservationDate)
                .FirstOrDefaultAsync();
            if (reservation == null) return false;

            reservation.Status = "Ready";
            reservation.ExpiryDate = DateTime.UtcNow.AddHours(24);
            reservation.UpdatedAt = DateTime.UtcNow;
            if (saveChanges) await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ClaimReservationAsync(int reservationId)
        {
            var reservation = await _context.Reservations.FindAsync(reservationId);
            if (reservation == null || reservation.Status != "Ready") return false;

            reservation.Status = "Claimed";
            reservation.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<Reservation?> GetReadyReservationAsync(int userId, int bookId)
        {
            return await _context.Reservations.FirstOrDefaultAsync(r =>
                r.UserId == userId && r.BookId == bookId && r.Status == "Ready" &&
                (r.ExpiryDate == null || r.ExpiryDate >= DateTime.UtcNow));
        }

        public async Task<int> CleanExpiredReservationsAsync()
        {
            var expiredReservations = await _context.Reservations
                .Include(r => r.Book)
                .Where(r => r.Status == "Ready" && r.ExpiryDate != null && r.ExpiryDate < DateTime.UtcNow)
                .ToListAsync();

            foreach (var reservation in expiredReservations)
            {
                reservation.Status = "Expired";
                reservation.UpdatedAt = DateTime.UtcNow;
                if (!await PromoteNextPendingAsync(reservation.BookId, saveChanges: false) && reservation.Book != null)
                    reservation.Book.AvailableCopies++;
            }

            if (expiredReservations.Count > 0) await _context.SaveChangesAsync();
            return expiredReservations.Count;
        }
    }
}
