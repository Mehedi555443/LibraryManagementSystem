using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.ViewModels
{
    public class BorrowBookViewModel
    {
        public int BookId { get; set; }

        public string BookTitle { get; set; } = string.Empty;

        [Required]
        [Display(Name = "University ID")]
        public string UniversityId { get; set; } = string.Empty;

        public int UserId { get; set; }

        public string UserName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);
    }
}
