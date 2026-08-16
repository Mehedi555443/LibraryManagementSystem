using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
namespace LibraryManagementSystem.ViewModels;
public sealed class UserEditViewModel
{
    public int UserId { get; set; }
    [Required] public string UniversityId { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [Required, EmailAddress, RegularExpression(@"^[a-zA-Z0-9._%+-]+@diu\.edu\.bd$", ErrorMessage = "Only DIU email is allowed.")] public string Email { get; set; } = string.Empty;
    [Required, Phone] public string Phone { get; set; } = string.Empty;
    [Required] public int RoleId { get; set; }
    public int? DepartmentId { get; set; }
    public bool IsActive { get; set; }
    public List<SelectListItem> Roles { get; set; } = new();
    public List<SelectListItem> Departments { get; set; } = new();
}
