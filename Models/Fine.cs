using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    public class Fine
    {
        [Key]
        public int FineId { get; set; }

        [Required]
        public int LoanId { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public DateTime FineDate { get; set; } = DateTime.UtcNow;

        public DateTime? PaidDate { get; set; }

        [Required]
        public bool IsPaid { get; set; } = false;

        [StringLength(500)]
        public string? Remarks { get; set; }

        [ForeignKey(nameof(LoanId))]
        public Loan Loan { get; set; } = null!;
    }
}
