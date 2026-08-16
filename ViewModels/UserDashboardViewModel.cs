using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.ViewModels
{
    public class UserDashboardViewModel
    {
        public List<Loan> Loans { get; set; } = new();
        public List<Reservation> Reservations { get; set; } = new();
        public List<Fine> Fines { get; set; } = new();
        public List<Book> RecommendedBooks { get; set; } = new();
    }
}
