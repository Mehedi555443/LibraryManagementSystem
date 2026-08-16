using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
namespace LibraryManagementSystem.ViewModels;
public sealed class ProfileEditViewModel
{
    [Required, Display(Name = "University / Employee ID")] public string UniversityId { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [Required, EmailAddress, RegularExpression(@"^[a-zA-Z0-9._%+-]+@diu\.edu\.bd$", ErrorMessage = "Only DIU email is allowed.")] public string Email { get; set; } = string.Empty;
    [Required, StringLength(20)] public string Phone { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public List<SelectListItem> Departments { get; set; } = new();
}
