using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using System.Text;

namespace LibraryManagementSystem.Data.Repositories
{
  /// <summary>
  /// Book repository implementation with raw SQL
  /// </summary>
  public class BookRepository : BaseRepository<Book>, IBookRepository
  {
    public BookRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Book>> GetAllWithDetailsAsync()
    {
      return await _context.Books
          .AsNoTracking()
          .Include(b => b.Author)
          .Include(b => b.Category)
          .OrderBy(b => b.Title)
          .ToListAsync();
    }

    public async Task<Book?> GetBookWithDetailsAsync(int id)
    {
      return await _context.Books
          .AsNoTracking()
          .Include(b => b.Author)
          .Include(b => b.Category)
          .FirstOrDefaultAsync(b => b.BookId == id);
    }

    public async Task<IEnumerable<Book>> GetBooksByAuthorAsync(int authorId)
    {
      return await _context.Books
          .AsNoTracking()
          .Where(b => b.AuthorId == authorId)
          .Include(b => b.Author)
          .Include(b => b.Category)
          .OrderBy(b => b.Title)
          .ToListAsync();
    }

    public async Task<IEnumerable<Book>> GetBooksByCategoryAsync(int categoryId)
    {
      return await _context.Books
          .AsNoTracking()
          .Where(b => b.CategoryId == categoryId)
          .Include(b => b.Author)
          .Include(b => b.Category)
          .OrderBy(b => b.Title)
          .ToListAsync();
    }

    public async Task<IEnumerable<Book>> SearchBooksAsync(string searchTerm, int? categoryId = null, int? authorId = null, bool availableOnly = false)
    {
      IQueryable<Book> query = _context.Books
          .AsNoTracking()
          .Include(b => b.Author)
          .Include(b => b.Category);

      if (!string.IsNullOrWhiteSpace(searchTerm))
      {
        var normalizedSearch = searchTerm.Trim();
        query = query.Where(b =>
            b.Title.Contains(normalizedSearch) ||
            b.ISBN.Contains(normalizedSearch) ||
            (b.Author != null && b.Author.AuthorName.Contains(normalizedSearch)) ||
            (b.Category != null && b.Category.CategoryName.Contains(normalizedSearch)));
      }

      if (categoryId.HasValue)
      {
        query = query.Where(b => b.CategoryId == categoryId.Value);
      }

      if (authorId.HasValue)
      {
        query = query.Where(b => b.AuthorId == authorId.Value);
      }

      if (availableOnly)
      {
        query = query.Where(b => b.AvailableCopies > 0);
      }

      return await query.OrderBy(b => b.Title).ToListAsync();
    }

    public async Task<IEnumerable<Book>> GetAvailableBooksAsync()
    {
      return await _context.Books
          .AsNoTracking()
          .Where(b => b.AvailableCopies > 0)
          .Include(b => b.Author)
          .Include(b => b.Category)
          .OrderBy(b => b.Title)
          .ToListAsync();
    }

    public async Task<bool> IsbnExistsAsync(string isbn, int excludeBookId = 0)
    {
      var normalizedIsbn = isbn.Trim().ToUpper();
      return await _context.Books.AnyAsync(b =>
          b.BookId != excludeBookId && b.ISBN.ToUpper() == normalizedIsbn);
    }

    public async Task<(bool Success, string Message)> UpdateBookWithAvailabilityAsync(Book book)
    {
      try
      {
        var result = new OracleParameter("p_Result", OracleDbType.Varchar2, 20, ParameterDirection.Output);
        var message = new OracleParameter("p_Message", OracleDbType.Varchar2, 200, ParameterDirection.Output);

        await _context.Database.ExecuteSqlRawAsync(
            "BEGIN usp_UpdateBook(:p_BookId, :p_Title, :p_ISBN, :p_AuthorId, :p_CategoryId, :p_Description, :p_Keywords, :p_TotalCopies, :p_ShelfLocation, :p_Status, :p_CoverImage, :p_Result, :p_Message); END;",
            new OracleParameter("p_BookId", book.BookId),
            new OracleParameter("p_Title", book.Title),
            new OracleParameter("p_ISBN", book.ISBN),
            new OracleParameter("p_AuthorId", book.AuthorId),
            new OracleParameter("p_CategoryId", book.CategoryId),
            new OracleParameter("p_Description", (object?)book.Description ?? DBNull.Value),
            new OracleParameter("p_Keywords", (object?)book.Keywords ?? DBNull.Value),
            new OracleParameter("p_TotalCopies", book.TotalCopies),
            new OracleParameter("p_ShelfLocation", book.ShelfLocation),
            new OracleParameter("p_Status", book.Status),
            new OracleParameter("p_CoverImage", (object?)book.CoverImage ?? DBNull.Value),
            result,
            message
        );

        var success = result.Value?.ToString() == "SUCCESS";
        var msg = message.Value?.ToString() ?? "Unknown error";

        return (success, msg);
      }
      catch (Exception ex)
      {
        return (false, $"Error updating book: {ex.Message}");
      }
    }

    public async Task<BookAvailabilityDto> GetBookAvailabilityStatusAsync(int bookId)
    {
      const string sql = @"
                SELECT 
                    b.BookId,
                    b.Title,
                    b.TotalCopies,
                    b.AvailableCopies,
                    (SELECT COUNT(*) FROM Loans WHERE BookId = b.BookId AND Status = 'Borrowed') AS BorrowedCopies,
                    (SELECT COUNT(*) FROM Reservations WHERE BookId = b.BookId AND Status = 'Ready') AS ReadyReservations,
                    (SELECT COUNT(*) FROM Reservations WHERE BookId = b.BookId AND Status = 'Pending') AS PendingReservations,
                    b.Status,
                    CASE 
                        WHEN b.AvailableCopies > 0 THEN 'Available'
                        WHEN b.AvailableCopies = 0 AND b.TotalCopies > 0 THEN 'All Borrowed'
                        ELSE 'Unavailable'
                    END AS AvailabilityStatus
                FROM Books b
                WHERE b.BookId = :p_BookId";

      var parameters = new[] { new OracleParameter("p_BookId", bookId) };

      var result = await _context.Database
          .SqlQueryRaw<BookAvailabilityDto>(sql, parameters)
          .FirstOrDefaultAsync();

      return result ?? new BookAvailabilityDto { BookId = bookId };
    }

    public async Task<IEnumerable<TopBookDto>> GetMostBorrowedBooksAsync(int limit = 20)
    {
      var results = await _context.Books
          .AsNoTracking()
          .Include(b => b.Author)
          .Include(b => b.Category)
          .Include(b => b.Loans)
          .Select(b => new TopBookDto
          {
            BookId = b.BookId,
            Title = b.Title,
            ISBN = b.ISBN,
            AuthorName = b.Author.AuthorName,
            CategoryName = b.Category.CategoryName,
            BorrowCount = b.Loans.Count,
            TotalCopies = b.TotalCopies,
            AvailableCopies = b.AvailableCopies
          })
          .OrderByDescending(b => b.BorrowCount)
          .ThenBy(b => b.Title)
          .Take(limit)
          .ToListAsync();

      for (var index = 0; index < results.Count; index++) results[index].Rank = index + 1;
      return results;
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
