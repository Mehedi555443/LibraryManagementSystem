using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.ViewModels
{
    public class BookViewModel
    {
        public int BookId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string ISBN { get; set; } = string.Empty;

        [Required]
        public int AuthorId { get; set; }

        [Required]
        public int CategoryId { get; set; }

        public string? Description { get; set; }

        public string? Keywords { get; set; }

        public IFormFile? CoverImage { get; set; }

        [Range(1, 1000)]
        public int TotalCopies { get; set; }

        [Required]
        public string ShelfLocation { get; set; } = string.Empty;

        public string Status { get; set; } = "Available";

        public List<SelectListItem> Authors { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
    }
}
