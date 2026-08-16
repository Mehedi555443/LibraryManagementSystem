using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class LibrarySettings
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Range(0, 1000)]
        public decimal FinePerDay { get; set; } = 5.00m;

        [Required]
        [Range(1, 365)]
        public int MaxHoldingDays { get; set; } = 14;

        [Required]
        [Range(1, 20)]
        public int MaxBooksPerUser { get; set; } = 3;
    }
}
