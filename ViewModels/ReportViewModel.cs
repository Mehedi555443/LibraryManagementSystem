namespace LibraryManagementSystem.ViewModels
{
    public class ReportViewModel
    {
        public int TotalBooks { get; set; }
        public int TotalLoans { get; set; }
        public int BorrowedBooks { get; set; }
        public int ReturnedBooks { get; set; }
        public int TotalReservations { get; set; }
        public int PendingReservations { get; set; }
        public int TotalFines { get; set; }
        public decimal TotalFineAmount { get; set; }
    }
}
