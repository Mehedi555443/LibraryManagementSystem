using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// Book repository interface with specialized operations
    /// </summary>
    public interface IBookRepository : IRepository<Book>
    {
        /// <summary>
        /// Get all books with author and category information
        /// </summary>
        Task<IEnumerable<Book>> GetAllWithDetailsAsync();

        /// <summary>
        /// Get book by ID with author and category
        /// </summary>
        Task<Book?> GetBookWithDetailsAsync(int id);

        /// <summary>
        /// Get books by author
        /// </summary>
        Task<IEnumerable<Book>> GetBooksByAuthorAsync(int authorId);

        /// <summary>
        /// Get books by category
        /// </summary>
        Task<IEnumerable<Book>> GetBooksByCategoryAsync(int categoryId);

        /// <summary>
        /// Search books by title, ISBN, author, or category
        /// </summary>
        Task<IEnumerable<Book>> SearchBooksAsync(string searchTerm, int? categoryId = null, int? authorId = null, bool availableOnly = false);

        /// <summary>
        /// Get available books (with at least one copy available)
        /// </summary>
        Task<IEnumerable<Book>> GetAvailableBooksAsync();

        /// <summary>
        /// Check if ISBN exists (for validation)
        /// </summary>
        Task<bool> IsbnExistsAsync(string isbn, int excludeBookId = 0);

        /// <summary>
        /// Update book with proper availability recalculation
        /// </summary>
        Task<(bool Success, string Message)> UpdateBookWithAvailabilityAsync(Book book);

        /// <summary>
        /// Get book availability status
        /// </summary>
        Task<BookAvailabilityDto> GetBookAvailabilityStatusAsync(int bookId);

        /// <summary>
        /// Get the most borrowed books
        /// </summary>
        Task<IEnumerable<TopBookDto>> GetMostBorrowedBooksAsync(int limit = 20);
    }

    /// <summary>
    /// DTO for book availability status
    /// </summary>
    public class BookAvailabilityDto
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int BorrowedCopies { get; set; }
        public int ReadyReservations { get; set; }
        public int PendingReservations { get; set; }
        public string Status { get; set; } = string.Empty;
        public string AvailabilityStatus { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for top borrowed books
    /// </summary>
    public class TopBookDto
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int BorrowCount { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int Rank { get; set; }
    }
}