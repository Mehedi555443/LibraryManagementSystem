using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.ViewModels
{
    public class ReturnBookViewModel
    {
        [Required]
        public int LoanId { get; set; }

        [DataType(DataType.Date)]
        public DateTime ReturnDate { get; set; } = DateTime.Today;
    }
}
