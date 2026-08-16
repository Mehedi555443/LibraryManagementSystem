using System.Linq.Expressions;

namespace LibraryManagementSystem.Data.Repositories
{
  /// <summary>
  /// Generic repository interface for data access operations
  /// </summary>
  /// <typeparam name="T">Entity type</typeparam>
  public interface IRepository<T> where T : class
  {
    /// <summary>
    /// Get all entities
    /// </summary>
    Task<IEnumerable<T>> GetAllAsync();

    /// <summary>
    /// Get entity by id
    /// </summary>
    Task<T?> GetByIdAsync(int id);

    /// <summary>
    /// Find entities matching a predicate
    /// </summary>
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);

    /// <summary>
    /// Add a new entity
    /// </summary>
    Task<T> AddAsync(T entity);

    /// <summary>
    /// Update an existing entity
    /// </summary>
    Task<T> UpdateAsync(T entity);

    /// <summary>
    /// Delete an entity
    /// </summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Check if any entity matches the predicate
    /// </summary>
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);

    /// <summary>
    /// Get count of entities
    /// </summary>
    Task<int> CountAsync();

    /// <summary>
    /// Execute a raw SQL query and return results
    /// </summary>
    Task<IEnumerable<T>> ExecuteRawSqlAsync(string sql, params object[] parameters);

    /// <summary>
    /// Execute a non-query raw SQL command
    /// </summary>
    Task<int> ExecuteSqlCommandAsync(string sql, params object[] parameters);
  }
}
