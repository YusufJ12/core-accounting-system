using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class ImportJob
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public UserOriginType UploadedByOrigin { get; set; }
    public string FileName { get; set; } = string.Empty;
    public ImportJobStatus Status { get; set; }
    public int TotalRows { get; set; }
    public int ProcessedRows { get; set; }
    public int CreatedJournalsCount { get; set; }
    public string? ErrorJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
