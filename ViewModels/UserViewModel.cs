using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.ViewModels
{
    public class UserViewModel
    {
        public int UserId { get; set; }

        [Required]
        [Display(Name = "University ID")]
        public string UniversityId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        [RegularExpression(
            @"^[a-zA-Z0-9._%+-]+@diu\.edu\.bd$",
            ErrorMessage = "Only DIU email is allowed.")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Default Password")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        public int RoleId { get; set; }

        public int? DepartmentId { get; set; }

        public List<SelectListItem> Roles { get; set; } = new();
        public List<SelectListItem> Departments { get; set; } = new();
    }
}
