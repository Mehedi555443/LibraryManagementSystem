using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Data.Repositories;

public interface IBulkUserImportRepository
{
    Task<HashSet<string>> GetExistingEmailsAsync(CancellationToken cancellationToken = default);
    Task<HashSet<string>> GetExistingExternalIdsAsync(CancellationToken cancellationToken = default);
    Task<Dictionary<string, int>> GetDepartmentLookupAsync(CancellationToken cancellationToken = default);
    Task<int?> GetRoleIdAsync(string roleName, CancellationToken cancellationToken = default);
    Task InsertUsersAsync(IReadOnlyCollection<User> users, CancellationToken cancellationToken = default);
}
