using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Author> Authors { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Fine> Fines { get; set; }
        public DbSet<Loan> Loans { get; set; }
        public DbSet<LibrarySettings> LibrarySettings { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Loan>(entity =>
            {
                entity.HasOne(loan => loan.User)
                    .WithMany(user => user.BorrowedLoans)
                    .HasForeignKey(loan => loan.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(loan => loan.Issuer)
                    .WithMany(user => user.IssuedLoans)
                    .HasForeignKey(loan => loan.IssuedBy)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(loan => loan.Returner)
                    .WithMany(user => user.ReturnedLoans)
                    .HasForeignKey(loan => loan.ReturnedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Fine>()
                .Property(f => f.Amount)
                .HasPrecision(10, 2);

            modelBuilder.Entity<LibrarySettings>()
                .Property(s => s.FinePerDay)
                .HasPrecision(10, 2);
        }
    }
}
