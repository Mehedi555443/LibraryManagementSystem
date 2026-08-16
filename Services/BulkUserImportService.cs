using LibraryManagementSystem.Data;
using LibraryManagementSystem.Data.Repositories;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

namespace LibraryManagementSystem.Services;

public sealed class BulkUserImportService
{
    private readonly IBulkUserImportRepository _repository;
    private readonly ApplicationDbContext _context;
    private readonly PasswordHasher<User> _passwordHasher = new();
    public BulkUserImportService(IBulkUserImportRepository repository, ApplicationDbContext context) { _repository = repository; _context = context; }

    public async Task<BulkUserImportResult> ImportAsync(Stream stream, BulkUserImportType importType, CancellationToken cancellationToken = default)
    {
        var result = new BulkUserImportResult();
        var required = importType == BulkUserImportType.Student ? new[] { "StudentId", "Name", "Email", "Department" } : new[] { "EmployeeId", "Name", "Email" };
        using var reader = new StreamReader(stream, Encoding.UTF8, true, leaveOpen: true);
        var firstLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(firstLine)) return Critical(result, "The CSV file is empty.");
        var headers = ParseLine(firstLine).Select(Normalize).ToList();
        if (headers.Count != headers.Distinct().Count() || required.Any(h => !headers.Contains(Normalize(h)))) return Critical(result, $"Required columns are missing. Expected: {string.Join(", ", required)}.");
        var columns = headers.Select((h, i) => (h, i)).ToDictionary(x => x.h, x => x.i);
        var existingEmails = await _repository.GetExistingEmailsAsync(cancellationToken); var existingIds = await _repository.GetExistingExternalIdsAsync(cancellationToken);
        var departments = importType == BulkUserImportType.Student ? await _repository.GetDepartmentLookupAsync(cancellationToken) : new(StringComparer.OrdinalIgnoreCase);
        var importedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var importedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var accepted = new List<(BulkUserImportRow Row, int? DepartmentId)>(); string? line; var rowNumber = 1;
        while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
        {
            rowNumber++; if (string.IsNullOrWhiteSpace(line)) continue; result.TotalRows++;
            var values = ParseLine(line);
            string Value(params string[] names) => names.Select(n => columns.TryGetValue(Normalize(n), out var i) && i < values.Count ? values[i].Trim() : "").FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";
            var row = new BulkUserImportRow { RowNumber = rowNumber, ExternalId = Value("StudentId", "EmployeeId"), Name = Value("Name"), Email = Value("Email"), Department = importType == BulkUserImportType.Student ? Value("Department") : null };
            var error = Validate(row, importType, existingEmails, existingIds, importedEmails, importedIds, departments, out var departmentId);
            if (error is not null) result.Failures.Add(new BulkUserImportFailure { RowNumber = rowNumber, Reason = error }); else accepted.Add((row, departmentId));
        }
        if (accepted.Count == 0) return result;
        var role = await _repository.GetRoleIdAsync(importType == BulkUserImportType.Student ? "User" : "Librarian", cancellationToken);
        if (!role.HasValue) return Critical(result, "The required role is not configured.");
        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var created = accepted.Select(x => CreateUser(x.Row, x.DepartmentId, role.Value)).ToList();
            var users = created.Select(x => x.User).ToList();
            await _repository.InsertUsersAsync(users, cancellationToken); await transaction.CommitAsync(cancellationToken); result.SuccessCount = users.Count;
            result.Credentials.AddRange(created.Select(x => x.Credential));
        }
        catch (Exception) { result.Failures.Clear(); result.SuccessCount = 0; return Critical(result, "The import could not be completed. No users were added; the transaction was rolled back."); }
        return result;
    }

    private (User User, BulkUserImportCredential Credential) CreateUser(BulkUserImportRow row, int? departmentId, int roleId)
    {
        var user = new User { UniversityId = row.ExternalId, Name = row.Name, Email = row.Email, Phone = "Not provided", RoleId = roleId, DepartmentId = departmentId, IsActive = true, MustChangePassword = true, CreatedAt = DateTime.UtcNow };
        var temporaryPassword = CreateTemporaryPassword(); user.PasswordHash = _passwordHasher.HashPassword(user, temporaryPassword);
        return (user, new BulkUserImportCredential { ExternalId = row.ExternalId, Email = row.Email, TemporaryPassword = temporaryPassword });
    }
    private static string? Validate(BulkUserImportRow row, BulkUserImportType type, HashSet<string> emails, HashSet<string> ids, HashSet<string> batchEmails, HashSet<string> batchIds, Dictionary<string, int> departments, out int? departmentId)
    {
        departmentId = null;
        if (string.IsNullOrWhiteSpace(row.ExternalId) || string.IsNullOrWhiteSpace(row.Name) || string.IsNullOrWhiteSpace(row.Email)) return "Student/employee ID, name, and email are required.";
        if (!new EmailAddressAttribute().IsValid(row.Email) || !row.Email.EndsWith("@diu.edu.bd", StringComparison.OrdinalIgnoreCase)) return "Invalid DIU email format.";
        if (emails.Contains(Normalize(row.Email)) || !batchEmails.Add(Normalize(row.Email))) return "Duplicate email.";
        if (ids.Contains(Normalize(row.ExternalId)) || !batchIds.Add(Normalize(row.ExternalId))) return type == BulkUserImportType.Student ? "Duplicate StudentId." : "Duplicate EmployeeId.";
        if (type == BulkUserImportType.Student && (string.IsNullOrWhiteSpace(row.Department) || !departments.TryGetValue(Normalize(row.Department), out var resolved))) return "Department not found.";
        if (type == BulkUserImportType.Student) departmentId = departments[Normalize(row.Department!)]; return null;
    }
    private static BulkUserImportResult Critical(BulkUserImportResult result, string message) { result.HasCriticalFailure = true; result.CriticalError = message; return result; }
    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static string CreateTemporaryPassword() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)).Replace("+", "A").Replace("/", "b").Replace("=", "") + "!a1";
    private static List<string> ParseLine(string line) { var values = new List<string>(); var value = new StringBuilder(); var quoted = false; for (var i = 0; i < line.Length; i++) { if (line[i] == '"') { if (quoted && i + 1 < line.Length && line[i + 1] == '"') { value.Append('"'); i++; } else quoted = !quoted; } else if (line[i] == ',' && !quoted) { values.Add(value.ToString()); value.Clear(); } else value.Append(line[i]); } values.Add(value.ToString()); return values; }
}
