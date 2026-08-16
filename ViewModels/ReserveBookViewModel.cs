using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.ViewModels
{
    /// <summary>
    /// Used by Librarian to create a reservation for a user when a book is unavailable.
    /// The Librarian enters the user's University ID; the system looks up the user.
    /// </summary>
    public class ReserveBookViewModel
    {
        public int BookId { get; set; }

        public string BookTitle { get; set; } = string.Empty;

        [Required(ErrorMessage = "University ID is required.")]
        [Display(Name = "University ID")]
        public string UniversityId { get; set; } = string.Empty;

        // Resolved after University ID lookup — not bound from form
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
    }
}
