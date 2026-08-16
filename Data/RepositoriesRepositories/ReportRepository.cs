using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// Report repository implementation using EF Core queries instead of Oracle views.
    /// </summary>
    public class ReportRepository : IReportRepository
    {
        private readonly ApplicationDbContext _context;

        public ReportRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<LibraryStatisticsDto> GetLibraryStatisticsAsync()
        {
            var now = DateTime.UtcNow;

            var totalBooks = await _context.Books.CountAsync();
            var totalAvailableCopies = await _context.Books.SumAsync(b => (int?)b.AvailableCopies) ?? 0;
            var totalBookCopies = await _context.Books.SumAsync(b => (int?)b.TotalCopies) ?? 0;
            var activeUsers = await _context.Users.CountAsync(u => u.IsActive);
            var totalUsers = await _context.Users.CountAsync();
            var totalLoans = await _context.Loans.CountAsync();
            var activeLoans = await _context.Loans.CountAsync(l => l.Status == "Borrowed");
            var completedLoans = await _context.Loans.CountAsync(l => l.Status == "Returned");
            var overdueLoans = await _context.Loans.CountAsync(l => l.Status == "Borrowed" && l.DueDate < now);
            var pendingReservations = await _context.Reservations.CountAsync(r => r.Status == "Pending");
            var readyReservations = await _context.Reservations.CountAsync(r => r.Status == "Ready");
            var claimedReservations = await _context.Reservations.CountAsync(r => r.Status == "Claimed");
            var unpaidFines = await _context.Fines.CountAsync(f => !f.IsPaid);
            var totalFines = await _context.Fines.CountAsync();
            var unpaidFineAmount = await _context.Fines.Where(f => !f.IsPaid).SumAsync(f => (decimal?)f.Amount) ?? 0m;
            var totalFineAmount = await _context.Fines.SumAsync(f => (decimal?)f.Amount) ?? 0m;
            var totalAuthors = await _context.Authors.CountAsync();
            var totalCategories = await _context.Categories.CountAsync();
            var totalDepartments = await _context.Departments.CountAsync();

            return new LibraryStatisticsDto
            {
                TotalBooks = totalBooks,
                TotalAvailableCopies = totalAvailableCopies,
                TotalBookCopies = totalBookCopies,
                ActiveUsers = activeUsers,
                TotalUsers = totalUsers,
                TotalLoans = totalLoans,
                ActiveLoans = activeLoans,
                CompletedLoans = completedLoans,
                OverdueLoans = overdueLoans,
                PendingReservations = pendingReservations,
                ReadyReservations = readyReservations,
                ClaimedReservations = claimedReservations,
                UnpaidFines = unpaidFines,
                TotalFines = totalFines,
                UnpaidFineAmount = unpaidFineAmount,
                TotalFineAmount = totalFineAmount,
                TotalAuthors = totalAuthors,
                TotalCategories = totalCategories,
                TotalDepartments = totalDepartments,
                ReportDate = DateTime.UtcNow.Date,
                ReportDay = DateTime.UtcNow.ToString("dddd"),
                ReportMonth = DateTime.UtcNow.ToString("MMMM"),
                ReportYear = DateTime.UtcNow.Year.ToString()
            };
        }

        public async Task<IEnumerable<ActiveLoanViewDto>> GetActiveLoansAsync()
        {
            var now = DateTime.UtcNow;

            return await _context.Loans
                .AsNoTracking()
                .Where(l => l.Status == "Borrowed")
                .Select(l => new ActiveLoanViewDto
                {
                    LoanId = l.LoanId,
                    UserId = l.UserId,
                    MemberName = l.User.Name,
                    UniversityId = l.User.UniversityId,
                    MemberEmail = l.User.Email,
                    BookId = l.BookId,
                    BookTitle = l.Book.Title,
                    ISBN = l.Book.ISBN,
                    AuthorName = l.Book.Author.AuthorName,
                    IssuedBy = l.IssuedBy,
                    IssuedByName = l.Issuer.Name,
                    IssueDate = l.IssueDate,
                    DueDate = l.DueDate,
                    PaymentStatus = l.DueDate < now ? "Overdue" : "On Time",
                    DaysOverdue = (int)Math.Ceiling((now - l.DueDate).TotalDays),
                    BorrowType = l.BorrowType
                })
                .OrderBy(l => l.DueDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<MemberSummaryViewDto>> GetMemberSummariesAsync()
        {
            var now = DateTime.UtcNow;

            var users = await _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Include(u => u.BorrowedLoans)
                    .ThenInclude(l => l.Fine)
                .Include(u => u.Reservations)
                .OrderBy(u => u.Name)
                .ToListAsync();

            return users.Select(u => new MemberSummaryViewDto
            {
                UserId = u.UserId,
                UniversityId = u.UniversityId,
                Name = u.Name,
                Email = u.Email,
                Phone = u.Phone,
                UserRole = u.Role?.RoleName,
                Department = u.Department?.DepartmentName,
                IsActive = u.IsActive ? 1 : 0,
                MemberSince = u.CreatedAt,
                TotalLoans = u.BorrowedLoans.Count,
                ActiveLoans = u.BorrowedLoans.Count(l => l.Status == "Borrowed"),
                ReturnedLoans = u.BorrowedLoans.Count(l => l.Status == "Returned"),
                OverdueStatus = u.BorrowedLoans.Any(l => l.Status == "Borrowed" && l.DueDate < now) ? "Has Overdue" : "No Overdue",
                TotalReservations = u.Reservations.Count,
                PendingReservations = u.Reservations.Count(r => r.Status == "Pending"),
                ReadyReservations = u.Reservations.Count(r => r.Status == "Ready"),
                ClaimedReservations = u.Reservations.Count(r => r.Status == "Claimed"),
                TotalFines = u.BorrowedLoans.Where(l => l.Fine != null).Sum(l => l.Fine!.Amount),
                UnpaidFines = u.BorrowedLoans.Where(l => l.Fine != null && !l.Fine.IsPaid).Sum(l => l.Fine!.Amount),
                FineStatus = u.BorrowedLoans.Any(l => l.Fine != null && !l.Fine.IsPaid) ? "Has Unpaid Fines" : "No Unpaid Fines",
                MemberStatus = u.IsActive ? (u.BorrowedLoans.Any(l => l.Status == "Borrowed" && l.DueDate < now) ? "Has Overdue" : "Active") : "Inactive"
            });
        }

        public async Task<IEnumerable<BookAvailabilityViewDto>> GetBookAvailabilityAsync()
        {
            var books = await _context.Books
                .AsNoTracking()
                .Include(b => b.Author)
                .Include(b => b.Category)
                .Include(b => b.Loans)
                .Include(b => b.Reservations)
                .OrderBy(b => b.Title)
                .ToListAsync();

            return books.Select(b => new BookAvailabilityViewDto
            {
                BookId = b.BookId,
                Title = b.Title,
                ISBN = b.ISBN,
                AuthorName = b.Author?.AuthorName,
                CategoryName = b.Category?.CategoryName,
                TotalCopies = b.TotalCopies,
                AvailableCopies = b.AvailableCopies,
                BorrowedCopies = b.TotalCopies - b.AvailableCopies,
                ShelfLocation = b.ShelfLocation,
                BookStatus = b.Status,
                AvailabilityStatus = b.AvailableCopies > 0 ? "Available" : (b.TotalCopies > 0 ? "All Borrowed" : "Unavailable"),
                ActiveLoans = b.Loans.Count(l => l.Status == "Borrowed"),
                ReadyReservations = b.Reservations.Count(r => r.Status == "Ready"),
                PendingReservations = b.Reservations.Count(r => r.Status == "Pending"),
                AddedDate = b.CreatedAt,
                LastUpdated = b.UpdatedAt
            });
        }

        public async Task<IEnumerable<OverdueLoanViewDto>> GetOverdueLoanViewAsync()
        {
            var now = DateTime.UtcNow;

            return await _context.Loans
                .AsNoTracking()
                .Where(l => l.Status == "Borrowed" && l.DueDate < now)
                .Select(l => new OverdueLoanViewDto
                {
                    LoanId = l.LoanId,
                    MemberName = l.User.Name,
                    UniversityId = l.User.UniversityId,
                    MemberEmail = l.User.Email,
                    MemberPhone = l.User.Phone,
                    BookTitle = l.Book.Title,
                    ISBN = l.Book.ISBN,
                    AuthorName = l.Book.Author.AuthorName,
                    IssueDate = l.IssueDate,
                    DueDate = l.DueDate,
                    DaysOverdue = (int)Math.Ceiling((now - l.DueDate).TotalDays),
                    EstimatedFine = Math.Round((decimal)(now - l.DueDate).TotalDays * 5m, 2),
                    ActualFine = l.Fine != null ? l.Fine.Amount : null,
                    FinePaid = l.Fine != null ? (l.Fine.IsPaid ? 1 : 0) : null,
                    IssuedBy = l.IssuedBy,
                    IssuedByName = l.Issuer.Name,
                    FineStatus = l.Fine != null ? (l.Fine.IsPaid ? "Fine Paid" : "Fine Generated") : "No Fine"
                })
                .OrderByDescending(l => l.DaysOverdue)
                .ToListAsync();
        }

        public async Task<IEnumerable<ReservationStatusViewDto>> GetReservationStatusAsync()
        {
            var now = DateTime.UtcNow;

            var reservations = await _context.Reservations
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();

            return reservations.Select(r => new ReservationStatusViewDto
            {
                ReservationId = r.ReservationId,
                UserId = r.UserId,
                MemberName = r.User.Name,
                UniversityId = r.User.UniversityId,
                MemberEmail = r.User.Email,
                BookId = r.BookId,
                BookTitle = r.Book.Title,
                ISBN = r.Book.ISBN,
                AuthorName = r.Book.Author?.AuthorName,
                ReservationDate = r.ReservationDate,
                ExpiryDate = r.ExpiryDate,
                Status = r.Status,
                StatusDescription = r.Status switch
                {
                    "Pending" => "Waiting for Book Return",
                    "Ready" => r.ExpiryDate is not null && r.ExpiryDate < now ? "Expired" : "Ready to Claim",
                    "Claimed" => "Claimed - Book Issued",
                    "Expired" => "Expired (24h window passed)",
                    "Cancelled" => "Cancelled by User",
                    _ => r.Status
                },
                ActionStatus = r.Status switch
                {
                    "Ready" => (r.ExpiryDate is null || r.ExpiryDate >= now) ? "Available to Claim" : "No Action",
                    "Pending" => "Waiting",
                    _ => "No Action"
                },
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            });
        }

        public async Task<IEnumerable<DailyTransactionViewDto>> GetDailyTransactionSummaryAsync()
        {
            var loans = await _context.Loans
                .AsNoTracking()
                .Include(l => l.Fine)
                .ToListAsync();

            return loans
                .GroupBy(l => l.IssueDate.Date)
                .Select(g => new DailyTransactionViewDto
                {
                    LoanDate = g.Key,
                    ActiveLoans = g.Count(l => l.Status == "Borrowed"),
                    ReturnedLoans = g.Count(l => l.Status == "Returned"),
                    TotalTransactions = g.Count(),
                    UniqueUsers = g.Select(l => l.UserId).Distinct().Count(),
                    UniqueBooks = g.Select(l => l.BookId).Distinct().Count(),
                    DailyFineAmount = g.Sum(l => l.Fine?.Amount ?? 0m),
                    FinesGenerated = g.Count(l => l.Fine != null)
                })
                .OrderByDescending(x => x.LoanDate)
                .ToList();
        }

        public async Task<IEnumerable<CategoryPopularityViewDto>> GetCategoryPopularityAsync()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Include(c => c.Books)
                    .ThenInclude(b => b.Loans)
                        .ThenInclude(l => l.Fine)
                .ToListAsync();

            var results = categories
                .Select(c => new CategoryPopularityViewDto
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName,
                    TotalBooks = c.Books.Count,
                    TotalLoans = c.Books.Sum(b => b.Loans.Count),
                    ActiveLoans = c.Books.Sum(b => b.Loans.Count(l => l.Status == "Borrowed")),
                    TotalFines = c.Books.Sum(b => b.Loans.Where(l => l.Fine != null).Sum(l => l.Fine!.Amount)),
                    AvgAvailableCopies = c.Books.Any() ? (decimal)Math.Round(c.Books.Average(b => b.AvailableCopies), 2) : 0m,
                    LoansPerBook = c.Books.Any() ? Math.Round((decimal)c.Books.Sum(b => b.Loans.Count) / c.Books.Count, 2) : 0m,
                    PopularityRank = 0
                })
                .OrderByDescending(x => x.TotalLoans)
                .ToList();

            for (var i = 0; i < results.Count; i++)
            {
                results[i].PopularityRank = i + 1;
            }

            return results;
        }

        public async Task<IEnumerable<AuthorProductivityViewDto>> GetAuthorProductivityAsync()
        {
            var authors = await _context.Authors
                .AsNoTracking()
                .Include(a => a.Books)
                    .ThenInclude(b => b.Loans)
                        .ThenInclude(l => l.Fine)
                .ToListAsync();

            var results = authors
                .Select(a => new AuthorProductivityViewDto
                {
                    AuthorId = a.AuthorId,
                    AuthorName = a.AuthorName,
                    TotalBooks = a.Books.Count,
                    TotalLoans = a.Books.Sum(b => b.Loans.Count),
                    ActiveLoans = a.Books.Sum(b => b.Loans.Count(l => l.Status == "Borrowed")),
                    TotalFines = a.Books.Sum(b => b.Loans.Where(l => l.Fine != null).Sum(l => l.Fine!.Amount)),
                    AvgAvailableCopies = a.Books.Any() ? (decimal)Math.Round(a.Books.Average(b => b.AvailableCopies), 2) : 0m,
                    PopularityRank = 0
                })
                .OrderByDescending(x => x.TotalLoans)
                .ToList();

            for (var i = 0; i < results.Count; i++)
            {
                results[i].PopularityRank = i + 1;
            }

            return results;
        }

        public async Task<IEnumerable<UserActivityViewDto>> GetUserActivityAsync()
        {
            var now = DateTime.UtcNow;

            var users = await _context.Users
                .AsNoTracking()
                .Include(u => u.BorrowedLoans)
                    .ThenInclude(l => l.Fine)
                .Include(u => u.Reservations)
                .Where(u => u.IsActive)
                .ToListAsync();

            return users.Select(u => new UserActivityViewDto
            {
                UserId = u.UserId,
                Name = u.Name,
                UniversityId = u.UniversityId,
                Email = u.Email,
                TotalLoans = u.BorrowedLoans.Count,
                ActiveLoans = u.BorrowedLoans.Count(l => l.Status == "Borrowed"),
                ReturnedLoans = u.BorrowedLoans.Count(l => l.Status == "Returned"),
                TotalReservations = u.Reservations.Count,
                PendingReservations = u.Reservations.Count(r => r.Status == "Pending"),
                ReadyReservations = u.Reservations.Count(r => r.Status == "Ready"),
                TotalFines = u.BorrowedLoans.Where(l => l.Fine != null).Sum(l => l.Fine!.Amount),
                UnpaidFines = u.BorrowedLoans.Where(l => l.Fine != null && !l.Fine.IsPaid).Sum(l => l.Fine!.Amount),
                ActivityStatus = u.BorrowedLoans.Any(l => l.Status == "Borrowed") ? "Active Borrower" : (u.Reservations.Any(r => r.Status == "Pending" || r.Status == "Ready") ? "Has Reservations" : "Active"),
                LastLoanDate = u.BorrowedLoans.OrderByDescending(l => l.IssueDate).Select(l => (DateTime?)l.IssueDate).FirstOrDefault(),
                LastReservationDate = u.Reservations.OrderByDescending(r => r.ReservationDate).Select(r => (DateTime?)r.ReservationDate).FirstOrDefault(),
                MemberSince = u.CreatedAt
            }).OrderByDescending(x => x.TotalLoans).ThenByDescending(x => x.TotalReservations).ToList();
        }
    }
}