using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Models;

public sealed record WorksheetColumnDto(
    Guid Id,
    int ColumnOrder,
    string HeaderId,
    string HeaderZh,
    Guid ContraAccountId,
    string ContraAccountCode,
    string ContraAccountNameId,
    string ContraAccountNameZh,
    WorksheetDirection Direction);

public sealed record WorksheetTemplateDto(
    Guid Id,
    Guid CompanyId,
    string Code,
    string NameId,
    string NameZh,
    Guid PrimaryAccountId,
    string PrimaryAccountCode,
    string PrimaryAccountNameId,
    string PrimaryAccountNameZh,
    string? Description,
    bool IsActive,
    IReadOnlyList<WorksheetColumnDto> Columns);

public sealed record SaveWorksheetColumnInput(
    string HeaderId,
    string HeaderZh,
    Guid ContraAccountId,
    WorksheetDirection Direction);

public sealed record SaveWorksheetTemplateRequest(
    string Code,
    string NameId,
    string NameZh,
    Guid PrimaryAccountId,
    string? Description,
    IReadOnlyList<SaveWorksheetColumnInput> Columns,
    bool IsActive = true);

public sealed record WorksheetCellAmount(
    Guid ColumnId,
    decimal Amount);

public sealed record WorksheetRowInput(
    DateOnly EntryDate,
    string ReferenceNo,
    string Description,
    Guid? ProjectId,
    IReadOnlyList<WorksheetCellAmount> Cells);

public sealed record SubmitWorksheetRequest(
    string GroupMode,
    DateOnly? SummaryDate,
    string ReferenceNo,
    string SummaryDescription,
    IReadOnlyList<WorksheetRowInput> Rows);

public sealed record WorksheetSubmitResultDto(
    int CreatedJournalsCount,
    decimal TotalAmount,
    IReadOnlyList<JournalEntryDto> Journals);

public sealed record ImportRowErrorDto(
    int RowNumber,
    string Message);

public sealed record ImportJobDto(
    Guid Id,
    Guid CompanyId,
    string UploadedByName,
    UserOriginType UploadedByOrigin,
    string FileName,
    ImportJobStatus Status,
    int TotalRows,
    int ProcessedRows,
    int CreatedJournalsCount,
    IReadOnlyList<ImportRowErrorDto> Errors,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);
