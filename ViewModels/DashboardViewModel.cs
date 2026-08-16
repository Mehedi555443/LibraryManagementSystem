namespace LibraryManagementSystem.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalBooks { get; set; }
        public int AvailableBooks { get; set; }
        public int BorrowedBooks { get; set; }
        public int TotalUsers { get; set; }
        public int TotalLoans { get; set; }
        public int TotalReservations { get; set; }
        public int PendingFines { get; set; }
        public int OverdueBooks { get; set; }
    }
}
