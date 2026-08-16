using System;

namespace LibraryManagementSystem.Models.DTOs
{
    /// <summary>
    /// Library Statistics DTO
    /// </summary>
    public class LibraryStatisticsDto
    {
        public int TotalBooks { get; set; }
        public int TotalAvailableCopies { get; set; }
        public int TotalBookCopies { get; set; }
        public int ActiveUsers { get; set; }
        public int TotalUsers { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int CompletedLoans { get; set; }
        public int OverdueLoans { get; set; }
        public int PendingReservations { get; set; }
        public int ReadyReservations { get; set; }
        public int ClaimedReservations { get; set; }
        public int UnpaidFines { get; set; }
        public int TotalFines { get; set; }
        public decimal UnpaidFineAmount { get; set; }
        public decimal TotalFineAmount { get; set; }
        public int TotalAuthors { get; set; }
        public int TotalCategories { get; set; }
        public int TotalDepartments { get; set; }
        public DateTime ReportDate { get; set; }
        public string? ReportDay { get; set; }
        public string? ReportMonth { get; set; }
        public string? ReportYear { get; set; }
    }

    /// <summary>
    /// Active Loan View DTO
    /// </summary>
    public class ActiveLoanViewDto
    {
        public int LoanId { get; set; }
        public int UserId { get; set; }
        public string? MemberName { get; set; }
        public string? UniversityId { get; set; }
        public string? MemberEmail { get; set; }
        public int BookId { get; set; }
        public string? BookTitle { get; set; }
        public string? ISBN { get; set; }
        public string? AuthorName { get; set; }
        public int IssuedBy { get; set; }
        public string? IssuedByName { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public string? PaymentStatus { get; set; }
        public int DaysOverdue { get; set; }
        public string? BorrowType { get; set; }
    }

    /// <summary>
    /// Member Summary View DTO
    /// </summary>
    public class MemberSummaryViewDto
    {
        public int UserId { get; set; }
        public string? UniversityId { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? UserRole { get; set; }
        public string? Department { get; set; }
        public int IsActive { get; set; }
        public DateTime MemberSince { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int ReturnedLoans { get; set; }
        public string? OverdueStatus { get; set; }
        public int TotalReservations { get; set; }
        public int PendingReservations { get; set; }
        public int ReadyReservations { get; set; }
        public int ClaimedReservations { get; set; }
        public decimal TotalFines { get; set; }
        public decimal UnpaidFines { get; set; }
        public string? FineStatus { get; set; }
        public string? MemberStatus { get; set; }
    }

    /// <summary>
    /// Book Availability View DTO
    /// </summary>
    public class BookAvailabilityViewDto
    {
        public int BookId { get; set; }
        public string? Title { get; set; }
        public string? ISBN { get; set; }
        public string? AuthorName { get; set; }
        public string? CategoryName { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int BorrowedCopies { get; set; }
        public string? ShelfLocation { get; set; }
        public string? BookStatus { get; set; }
        public string? AvailabilityStatus { get; set; }
        public int ActiveLoans { get; set; }
        public int ReadyReservations { get; set; }
        public int PendingReservations { get; set; }
        public DateTime AddedDate { get; set; }
        public DateTime? LastUpdated { get; set; }
    }

    /// <summary>
    /// Overdue Loan View DTO
    /// </summary>
    public class OverdueLoanViewDto
    {
        public int LoanId { get; set; }
        public string? MemberName { get; set; }
        public string? UniversityId { get; set; }
        public string? MemberEmail { get; set; }
        public string? MemberPhone { get; set; }
        public string? BookTitle { get; set; }
        public string? ISBN { get; set; }
        public string? AuthorName { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public int DaysOverdue { get; set; }
        public decimal EstimatedFine { get; set; }
        public decimal? ActualFine { get; set; }
        public int? FinePaid { get; set; }
        public int IssuedBy { get; set; }
        public string? IssuedByName { get; set; }
        public string? FineStatus { get; set; }
    }

    /// <summary>
    /// Reservation Status View DTO
    /// </summary>
    public class ReservationStatusViewDto
    {
        public int ReservationId { get; set; }
        public int UserId { get; set; }
        public string? MemberName { get; set; }
        public string? UniversityId { get; set; }
        public string? MemberEmail { get; set; }
        public int BookId { get; set; }
        public string? BookTitle { get; set; }
        public string? ISBN { get; set; }
        public string? AuthorName { get; set; }
        public DateTime ReservationDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string? Status { get; set; }
        public string? StatusDescription { get; set; }
        public string? ActionStatus { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// Daily Transaction View DTO
    /// </summary>
    public class DailyTransactionViewDto
    {
        public DateTime LoanDate { get; set; }
        public int ActiveLoans { get; set; }
        public int ReturnedLoans { get; set; }
        public int TotalTransactions { get; set; }
        public int UniqueUsers { get; set; }
        public int UniqueBooks { get; set; }
        public decimal DailyFineAmount { get; set; }
        public int FinesGenerated { get; set; }
    }

    /// <summary>
    /// Category Popularity View DTO
    /// </summary>
    public class CategoryPopularityViewDto
    {
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int TotalBooks { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public decimal TotalFines { get; set; }
        public decimal AvgAvailableCopies { get; set; }
        public decimal LoansPerBook { get; set; }
        public int PopularityRank { get; set; }
    }

    /// <summary>
    /// Author Productivity View DTO
    /// </summary>
    public class AuthorProductivityViewDto
    {
        public int AuthorId { get; set; }
        public string? AuthorName { get; set; }
        public int TotalBooks { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public decimal TotalFines { get; set; }
        public decimal AvgAvailableCopies { get; set; }
        public int PopularityRank { get; set; }
    }

    /// <summary>
    /// User Activity View DTO
    /// </summary>
    public class UserActivityViewDto
    {
        public int UserId { get; set; }
        public string? Name { get; set; }
        public string? UniversityId { get; set; }
        public string? Email { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int ReturnedLoans { get; set; }
        public int TotalReservations { get; set; }
        public int PendingReservations { get; set; }
        public int ReadyReservations { get; set; }
        public decimal TotalFines { get; set; }
        public decimal UnpaidFines { get; set; }
        public string? ActivityStatus { get; set; }
        public DateTime? LastLoanDate { get; set; }
        public DateTime? LastReservationDate { get; set; }
        public DateTime MemberSince { get; set; }
    }
}