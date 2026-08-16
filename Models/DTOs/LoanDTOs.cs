using System;

namespace LibraryManagementSystem.Models.DTOs
{
    /// <summary>
    /// Overdue Loan DTO for stored procedure results
    /// </summary>
    public class OverdueLoanDto
    {
        public int LoanId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string UniversityId { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public int DaysOverdue { get; set; }
    }

    /// <summary>
    /// Loan Report DTO for stored procedure results
    /// </summary>
    public class LoanReportDto
    {
        public int LoanId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string UniversityId { get; set; } = string.Empty;
        public string IssuedByName { get; set; } = string.Empty;
        public string? ReturnedByName { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? FineId { get; set; }
        public decimal? FineAmount { get; set; }
        public int? FinePaid { get; set; }
        public string DisplayStatus { get; set; } = string.Empty;
    }

    /// <summary>
    /// User Loan Status DTO
    /// </summary>
    public class UserLoanStatusDto
    {
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public int OverdueLoans { get; set; }
        public int MaxBooksAllowed { get; set; }
        public bool CanBorrowMore { get; set; }
        public decimal UnpaidFines { get; set; }
        public bool HasRestrictions { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// Book Availability DTO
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
    /// Top Book DTO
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

    /// <summary>
    /// Member Summary DTO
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
    /// User Dashboard Data DTO
    /// </summary>
    public class UserDashboardDataDto
    {
        public UserSummaryStats Stats { get; set; } = new();
        public List<Loan> Loans { get; set; } = new();
        public List<Reservation> Reservations { get; set; } = new();
        public List<Fine> Fines { get; set; } = new();
    }

    /// <summary>
    /// User Summary Statistics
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

    /// <summary>
    /// Borrow Result DTO
    /// </summary>
    public class BorrowResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? LoanId { get; set; }
    }

    /// <summary>
    /// Return Result DTO
    /// </summary>
    public class ReturnResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal FineAmount { get; set; }
        public int? FineId { get; set; }
    }

    /// <summary>
    /// Reservation Result DTO
    /// </summary>
    public class ReservationResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? ReservationId { get; set; }
    }
}