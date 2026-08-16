using LibraryManagementSystem.Data;
using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    /// <summary>
    /// Book service implementation using repository pattern
    /// </summary>
    public class BookService
    {
        private readonly IBookRepository _bookRepository;
        private readonly IUserRepository _userRepository;
        private readonly ApplicationDbContext _context;

        public BookService(
            IBookRepository bookRepository,
            IUserRepository userRepository,
            ApplicationDbContext context)
        {
            _bookRepository = bookRepository;
            _userRepository = userRepository;
            _context = context;
        }

        public async Task<List<Book>> GetAllBooksAsync()
        {
            var books = await _bookRepository.GetAllWithDetailsAsync();
            return books.ToList();
        }

        public async Task<Book?> GetBookByIdAsync(int id)
        {
            return await _bookRepository.GetBookWithDetailsAsync(id);
        }

        public async Task CreateBookAsync(Book book)
        {
            await _bookRepository.AddAsync(book);
        }

        public async Task<string> UpdateBookAsync(Book updatedBook)
        {
            var existingBook = await _context.Books.FindAsync(updatedBook.BookId);
            if (existingBook == null)
                return "Book not found.";

            var borrowedCopies = existingBook.TotalCopies - existingBook.AvailableCopies;
            if (updatedBook.TotalCopies < borrowedCopies)
                return $"Total copies cannot be less than the {borrowedCopies} copy/copies currently on loan.";

            existingBook.Title = updatedBook.Title;
            existingBook.ISBN = updatedBook.ISBN;
            existingBook.AuthorId = updatedBook.AuthorId;
            existingBook.CategoryId = updatedBook.CategoryId;
            existingBook.Description = updatedBook.Description;
            existingBook.Keywords = updatedBook.Keywords;
            existingBook.CoverImage = updatedBook.CoverImage;
            existingBook.TotalCopies = updatedBook.TotalCopies;
            existingBook.AvailableCopies = updatedBook.TotalCopies - borrowedCopies;
            existingBook.ShelfLocation = updatedBook.ShelfLocation;
            existingBook.Status = updatedBook.Status;
            existingBook.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return string.Empty;
        }

        public async Task DeleteBookAsync(int id)
        {
            await _bookRepository.DeleteAsync(id);
        }

        public async Task<bool> ISBNExistsAsync(string isbn, int bookId = 0)
        {
            return await _bookRepository.IsbnExistsAsync(isbn, bookId);
        }

        public async Task<List<Book>> BrowseBooksAsync(string? search, int? categoryId)
        {
            var books = await _bookRepository.SearchBooksAsync(
                search ?? string.Empty,
                categoryId,
                null,
                false
            );
            return books.ToList();
        }

        public async Task<List<Book>> GetAvailableBooksAsync()
        {
            var books = await _bookRepository.GetAvailableBooksAsync();
            return books.ToList();
        }

        public async Task<List<Book>> GetBooksByAuthorAsync(int authorId)
        {
            var books = await _bookRepository.GetBooksByAuthorAsync(authorId);
            return books.ToList();
        }

        public async Task<List<Book>> GetBooksByCategoryAsync(int categoryId)
        {
            var books = await _bookRepository.GetBooksByCategoryAsync(categoryId);
            return books.ToList();
        }

        public async Task<BookAvailabilityDto> GetBookAvailabilityStatusAsync(int bookId)
        {
            return await _bookRepository.GetBookAvailabilityStatusAsync(bookId);
        }

        public async Task<List<TopBookDto>> GetMostBorrowedBooksAsync(int limit = 20)
        {
            var books = await _bookRepository.GetMostBorrowedBooksAsync(limit);
            return books.ToList();
        }
    }
}
