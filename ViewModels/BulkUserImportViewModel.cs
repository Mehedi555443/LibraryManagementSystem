using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.ViewModels;

public sealed class BulkUserImportViewModel
{
    [Required(ErrorMessage = "Choose a CSV file to import.")]
    [Display(Name = "CSV file")]
    public IFormFile? File { get; set; }

    [Required]
    [Display(Name = "User type")]
    public BulkUserImportType ImportType { get; set; } = BulkUserImportType.Student;
}
