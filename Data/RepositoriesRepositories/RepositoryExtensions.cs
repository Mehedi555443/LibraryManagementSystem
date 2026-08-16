using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace LibraryManagementSystem.Data.Repositories
{
    /// <summary>
    /// Extension methods for repository configuration
    /// </summary>
    public static class RepositoryExtensions
    {
        /// <summary>
        /// Register all repositories with dependency injection
        /// </summary>
        public static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            // Register generic repository
            services.AddScoped(typeof(IRepository<>), typeof(BaseRepository<>));

            // Register specific repositories
            services.AddScoped<IBookRepository, BookRepository>();
            services.AddScoped<ILoanRepository, LoanRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();

            return services;
        }

        /// <summary>
        /// Configure EF Core for raw SQL query mapping
        /// </summary>
        public static ModelBuilder ConfigureRawSqlMapping(this ModelBuilder modelBuilder)
        {
            // Configure DTOs for raw SQL mapping (no database tables)
            // These are used only for query results

            return modelBuilder;
        }
    }
}