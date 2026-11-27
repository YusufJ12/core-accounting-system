using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Application.Common.Interfaces;

public sealed record ImportWorkItem(
    Guid JobId,
    Guid CompanyId,
    Guid UserId,
    string UserName,
    UserOriginType UserOrigin,
    string FileName,
    byte[] Content);

public interface IJournalImportQueue
{
    ValueTask EnqueueAsync(ImportWorkItem item, CancellationToken ct = default);
    ValueTask<ImportWorkItem> DequeueAsync(CancellationToken ct = default);
}
