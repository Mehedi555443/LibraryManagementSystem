using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Services.Interfaces
{
    /// <summary>
    /// Service interface for reservation operations
    /// </summary>
    public interface IReservationService
    {
        /// <summary>
        /// Get all reservations
        /// </summary>
        Task<IEnumerable<Reservation>> GetAllAsync();

        /// <summary>
        /// Get reservation by ID
        /// </summary>
        Task<Reservation?> GetByIdAsync(int id);

        /// <summary>
        /// Get user's reservations
        /// </summary>
        Task<IEnumerable<Reservation>> GetMyReservationsAsync(int userId);

        /// <summary>
        /// Create a reservation (uses stored procedure)
        /// </summary>
        Task<(bool Success, string Message)> ReserveBookAsync(int userId, int bookId, int librarianId);

        /// <summary>
        /// Cancel a reservation (uses stored procedure)
        /// </summary>
        Task<(bool Success, string Message)> CancelAsync(int reservationId, int? userId = null);

        /// <summary>
        /// Promote next pending reservation to Ready
        /// </summary>
        Task<bool> PromoteNextPendingAsync(int bookId);

        /// <summary>
        /// Claim a ready reservation
        /// </summary>
        Task<bool> ClaimReservationAsync(int reservationId);

        /// <summary>
        /// Get ready reservation for user/book
        /// </summary>
        Task<Reservation?> GetReadyReservationAsync(int userId, int bookId);

        /// <summary>
        /// Clean expired reservations
        /// </summary>
        Task<int> CleanExpiredReservationsAsync();
    }
}