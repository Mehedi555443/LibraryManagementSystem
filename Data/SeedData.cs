using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(ApplicationDbContext context)
        {
            // ── Roles ─────────────────────────────────────────────
            if (!await context.Roles.AnyAsync())
            {
                await context.Roles.AddRangeAsync(
                    new Role { RoleName = "Admin" },
                    new Role { RoleName = "Librarian" },
                    new Role { RoleName = "User" }
                );
                await context.SaveChangesAsync();
            }

            // ── Admin user ────────────────────────────────────────
            if (!await context.Users.AnyAsync(u => u.Role.RoleName == "Admin"))
            {
                var hasher = new PasswordHasher<User>();
                var adminRoleId = await context.Roles
                    .Where(r => r.RoleName == "Admin")
                    .Select(r => r.RoleId)
                    .FirstAsync();

                var admin = new User
                {
                    UniversityId = "ADMIN001",
                    Name = "System Administrator",
                    Email = "admin@diu.edu.bd",
                    Phone = "01700000000",
                    RoleId = adminRoleId,
                    DepartmentId = null,
                    IsActive = true,
                    MustChangePassword = false,
                    CreatedAt = DateTime.UtcNow
                };
                admin.PasswordHash = hasher.HashPassword(admin, "Admin@123");
                context.Users.Add(admin);
                await context.SaveChangesAsync();
            }

            // ── Departments ───────────────────────────────────────
            if (!await context.Departments.AnyAsync())
            {
                await context.Departments.AddRangeAsync(
                    new Department { DepartmentName = "Computer Science and Engineering" },
                    new Department { DepartmentName = "Software Engineering" },
                    new Department { DepartmentName = "Electrical and Electronic Engineering" },
                    new Department { DepartmentName = "Business Administration" },
                    new Department { DepartmentName = "English" },
                    new Department { DepartmentName = "Law" },
                    new Department { DepartmentName = "Pharmacy" },
                    new Department { DepartmentName = "Civil Engineering" },
                    new Department { DepartmentName = "Architecture" },
                    new Department { DepartmentName = "Textile Engineering" }
                );
                await context.SaveChangesAsync();
            }

            // ── Authors ───────────────────────────────────────────
            if (!await context.Authors.AnyAsync())
            {
                await context.Authors.AddRangeAsync(
                    new Author { AuthorName = "Robert C. Martin",      Biography = "American software engineer, author of Clean Code and Clean Architecture." },
                    new Author { AuthorName = "Andrew S. Tanenbaum",   Biography = "Dutch-American computer scientist, known for Modern Operating Systems." },
                    new Author { AuthorName = "Thomas H. Cormen",      Biography = "Professor at Dartmouth, co-author of Introduction to Algorithms." },
                    new Author { AuthorName = "Abraham Silberschatz",  Biography = "Yale professor, co-author of Database System Concepts." },
                    new Author { AuthorName = "Bjarne Stroustrup",     Biography = "Creator of C++ programming language." },
                    new Author { AuthorName = "Eric Evans",            Biography = "Author of Domain-Driven Design." },
                    new Author { AuthorName = "Donald E. Knuth",       Biography = "Author of The Art of Computer Programming." },
                    new Author { AuthorName = "Humayun Ahmed",         Biography = "Celebrated Bangladeshi novelist and author." },
                    new Author { AuthorName = "Muhammed Zafar Iqbal",  Biography = "Bangladeshi writer and professor of Computer Science." },
                    new Author { AuthorName = "William Stallings",     Biography = "Author of Operating Systems and Computer Organization books." }
                );
                await context.SaveChangesAsync();
            }

            // ── Categories ────────────────────────────────────────
            if (!await context.Categories.AnyAsync())
            {
                await context.Categories.AddRangeAsync(
                    new Category { CategoryName = "Programming" },
                    new Category { CategoryName = "Operating Systems" },
                    new Category { CategoryName = "Database" },
                    new Category { CategoryName = "Algorithms & Data Structures" },
                    new Category { CategoryName = "Software Engineering" },
                    new Category { CategoryName = "Networking" },
                    new Category { CategoryName = "Bangla Literature" },
                    new Category { CategoryName = "Science Fiction" },
                    new Category { CategoryName = "Business & Management" },
                    new Category { CategoryName = "Mathematics" }
                );
                await context.SaveChangesAsync();
            }

            // ── Books ─────────────────────────────────────────────
            if (!await context.Books.AnyAsync())
            {
                // Helper to get IDs
                int AuthorId(string name) => context.Authors.First(a => a.AuthorName == name).AuthorId;
                int CatId(string name)    => context.Categories.First(c => c.CategoryName == name).CategoryId;

                await context.Books.AddRangeAsync(
                    new Book
                    {
                        Title = "Clean Code",
                        ISBN = "978-0132350884",
                        AuthorId = AuthorId("Robert C. Martin"),
                        CategoryId = CatId("Software Engineering"),
                        Description = "A handbook of agile software craftsmanship. Packed with real-world examples and best practices.",
                        Keywords = "clean code, refactoring, best practices, agile",
                        TotalCopies = 5, AvailableCopies = 5,
                        ShelfLocation = "A-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Clean Architecture",
                        ISBN = "978-0134494166",
                        AuthorId = AuthorId("Robert C. Martin"),
                        CategoryId = CatId("Software Engineering"),
                        Description = "A craftsman's guide to software structure and design.",
                        Keywords = "architecture, design patterns, SOLID",
                        TotalCopies = 3, AvailableCopies = 3,
                        ShelfLocation = "A-02", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Modern Operating Systems",
                        ISBN = "978-0136006633",
                        AuthorId = AuthorId("Andrew S. Tanenbaum"),
                        CategoryId = CatId("Operating Systems"),
                        Description = "Comprehensive coverage of OS concepts including processes, threads, memory, and file systems.",
                        Keywords = "operating systems, processes, memory management",
                        TotalCopies = 4, AvailableCopies = 4,
                        ShelfLocation = "B-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Introduction to Algorithms",
                        ISBN = "978-0262033848",
                        AuthorId = AuthorId("Thomas H. Cormen"),
                        CategoryId = CatId("Algorithms & Data Structures"),
                        Description = "The definitive reference for algorithms and data structures, widely used in universities worldwide.",
                        Keywords = "algorithms, data structures, sorting, graph, CLRS",
                        TotalCopies = 6, AvailableCopies = 6,
                        ShelfLocation = "C-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Database System Concepts",
                        ISBN = "978-0073523323",
                        AuthorId = AuthorId("Abraham Silberschatz"),
                        CategoryId = CatId("Database"),
                        Description = "Covers database design, SQL, transactions, and distributed databases.",
                        Keywords = "database, SQL, DBMS, normalization",
                        TotalCopies = 5, AvailableCopies = 5,
                        ShelfLocation = "D-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "The C++ Programming Language",
                        ISBN = "978-0321563842",
                        AuthorId = AuthorId("Bjarne Stroustrup"),
                        CategoryId = CatId("Programming"),
                        Description = "The definitive book on C++ by its creator, covering the complete language and standard library.",
                        Keywords = "C++, OOP, templates, STL",
                        TotalCopies = 3, AvailableCopies = 3,
                        ShelfLocation = "A-03", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Domain-Driven Design",
                        ISBN = "978-0321125217",
                        AuthorId = AuthorId("Eric Evans"),
                        CategoryId = CatId("Software Engineering"),
                        Description = "Tackling complexity in the heart of software. Essential reading for enterprise software design.",
                        Keywords = "DDD, domain model, bounded context, ubiquitous language",
                        TotalCopies = 2, AvailableCopies = 2,
                        ShelfLocation = "A-04", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Operating Systems: Internals and Design Principles",
                        ISBN = "978-0134670959",
                        AuthorId = AuthorId("William Stallings"),
                        CategoryId = CatId("Operating Systems"),
                        Description = "Covers OS design with emphasis on contemporary practice and real-world examples.",
                        Keywords = "OS, scheduling, paging, concurrency",
                        TotalCopies = 4, AvailableCopies = 4,
                        ShelfLocation = "B-02", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Himu",
                        ISBN = "978-9840410000",
                        AuthorId = AuthorId("Humayun Ahmed"),
                        CategoryId = CatId("Bangla Literature"),
                        Description = "The iconic character Himu by Humayun Ahmed — a beloved classic of Bangladeshi literature.",
                        Keywords = "Himu, Humayun Ahmed, Bangla novel",
                        TotalCopies = 5, AvailableCopies = 5,
                        ShelfLocation = "G-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Misir Ali Samagra",
                        ISBN = "978-9840411000",
                        AuthorId = AuthorId("Humayun Ahmed"),
                        CategoryId = CatId("Bangla Literature"),
                        Description = "Complete collection of Misir Ali stories — a rational investigator of the paranormal.",
                        Keywords = "Misir Ali, mystery, Humayun Ahmed",
                        TotalCopies = 4, AvailableCopies = 4,
                        ShelfLocation = "G-02", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Dীপু Number Two",
                        ISBN = "978-9840412000",
                        AuthorId = AuthorId("Muhammed Zafar Iqbal"),
                        CategoryId = CatId("Science Fiction"),
                        Description = "A beloved children's novel by Muhammed Zafar Iqbal set in a Bangladeshi coastal village.",
                        Keywords = "Dipu, children, adventure, Zafar Iqbal",
                        TotalCopies = 6, AvailableCopies = 6,
                        ShelfLocation = "H-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    },
                    new Book
                    {
                        Title = "Computer Networks",
                        ISBN = "978-0132126953",
                        AuthorId = AuthorId("Andrew S. Tanenbaum"),
                        CategoryId = CatId("Networking"),
                        Description = "Top-down approach to computer networking covering TCP/IP, HTTP, DNS, and more.",
                        Keywords = "networking, TCP/IP, protocols, OSI",
                        TotalCopies = 4, AvailableCopies = 4,
                        ShelfLocation = "E-01", Status = "Available", CreatedAt = DateTime.UtcNow
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
