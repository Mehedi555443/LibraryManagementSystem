namespace LibraryManagementSystem.Models;

public enum BulkUserImportType { Student, Librarian }

public sealed class BulkUserImportRow
{
    public int RowNumber { get; init; }
    public string ExternalId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Department { get; init; }
}

public sealed class BulkUserImportFailure
{
    public int RowNumber { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public sealed class BulkUserImportResult
{
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public List<BulkUserImportFailure> Failures { get; } = new();
    public int FailedCount => Failures.Count;
    public bool HasCriticalFailure { get; set; }
    public string? CriticalError { get; set; }
    public List<BulkUserImportCredential> Credentials { get; } = new();
}

public sealed class BulkUserImportCredential { public string ExternalId { get; init; } = string.Empty; public string Email { get; init; } = string.Empty; public string TemporaryPassword { get; init; } = string.Empty; }
