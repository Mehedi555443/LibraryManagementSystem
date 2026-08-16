using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Data.Repositories;

public sealed class BulkUserImportRepository : IBulkUserImportRepository
{
    private readonly ApplicationDbContext _context;
    public BulkUserImportRepository(ApplicationDbContext context) => _context = context;

    public async Task<HashSet<string>> GetExistingEmailsAsync(CancellationToken cancellationToken = default) =>
        (await _context.Users.AsNoTracking().Select(u => u.Email).ToListAsync(cancellationToken))
        .Select(Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public async Task<HashSet<string>> GetExistingExternalIdsAsync(CancellationToken cancellationToken = default) =>
        (await _context.Users.AsNoTracking().Select(u => u.UniversityId).ToListAsync(cancellationToken))
        .Select(Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public async Task<Dictionary<string, int>> GetDepartmentLookupAsync(CancellationToken cancellationToken = default)
    {
        var departments = await _context.Departments.AsNoTracking().ToListAsync(cancellationToken);
        var lookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var department in departments)
        {
            lookup.TryAdd(Normalize(department.DepartmentName), department.DepartmentId);
            lookup.TryAdd(ToAbbreviation(department.DepartmentName), department.DepartmentId);
        }
        return lookup;
    }

    public async Task<int?> GetRoleIdAsync(string roleName, CancellationToken cancellationToken = default) =>
        await _context.Roles.AsNoTracking().Where(r => r.RoleName == roleName).Select(r => (int?)r.RoleId).FirstOrDefaultAsync(cancellationToken);

    public async Task InsertUsersAsync(IReadOnlyCollection<User> users, CancellationToken cancellationToken = default)
    {
        var detectChanges = _context.ChangeTracker.AutoDetectChangesEnabled;
        _context.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            await _context.Users.AddRangeAsync(users, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        finally { _context.ChangeTracker.AutoDetectChangesEnabled = detectChanges; }
    }

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static string ToAbbreviation(string value) => string.Concat(value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(word => !word.Equals("and", StringComparison.OrdinalIgnoreCase))
        .Select(word => char.ToUpperInvariant(word[0])));
}
