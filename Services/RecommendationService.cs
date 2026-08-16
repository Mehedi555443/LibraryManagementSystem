using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    public class RecommendationService
    {
        private readonly ApplicationDbContext _context;

        public RecommendationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Book>> GetRecommendationsAsync(int userId)
        {
            // Do not recommend titles the member has already read or currently has on loan.
            var borrowedBookIds = await _context.Loans
                .Where(l => l.UserId == userId)
                .Select(l => l.BookId)
                .ToListAsync();

            var favoriteCategoryId = await GetFavoriteCategoryAsync(userId);
            var departmentCategoryId = favoriteCategoryId > 0
                ? 0
                : await GetDepartmentFavoriteCategoryAsync(userId);

            var query = _context.Books
                .AsNoTracking()
                .Where(b => b.AvailableCopies > 0 && !borrowedBookIds.Contains(b.BookId));

            if (favoriteCategoryId > 0 || departmentCategoryId > 0)
            {
                var preferredCategoryId = favoriteCategoryId > 0 ? favoriteCategoryId : departmentCategoryId;
                query = query
                    .OrderBy(b => b.CategoryId == preferredCategoryId ? 0 : 1)
                    .ThenBy(b => b.Title);
            }
            else
            {
                query = query.OrderBy(b => b.Title);
            }

            return await query
                .Take(8)
                .Include(b => b.Author)
                .Include(b => b.Category)
                .ToListAsync();
        }

        public async Task<List<Book>> GetRecommendationsByCategoryAsync(int userId, int categoryId)
        {
            var borrowedBookIds = await _context.Loans
                .Where(l => l.UserId == userId && l.Status == "Borrowed")
                .Select(l => l.BookId)
                .ToListAsync();

            return await _context.Books
                .AsNoTracking()
                .Where(b => b.CategoryId == categoryId
                    && b.AvailableCopies > 0
                    && !borrowedBookIds.Contains(b.BookId))
                .OrderBy(b => b.Title)
                .Take(8)
                .Include(b => b.Author)
                .Include(b => b.Category)
                .ToListAsync();
        }

        public async Task<int> GetFavoriteCategoryAsync(int userId)
        {
            return await _context.Loans
                .Where(l => l.UserId == userId)
                .GroupBy(l => l.Book.CategoryId)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefaultAsync();
        }

        private async Task<int> GetDepartmentFavoriteCategoryAsync(int userId)
        {
            var departmentId = await _context.Users
                .Where(u => u.UserId == userId)
                .Select(u => u.DepartmentId)
                .FirstOrDefaultAsync();

            if (!departmentId.HasValue) return 0;

            return await _context.Loans
                .Where(l => l.User.DepartmentId == departmentId && l.UserId != userId)
                .GroupBy(l => l.Book.CategoryId)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefaultAsync();
        }
    }
}
