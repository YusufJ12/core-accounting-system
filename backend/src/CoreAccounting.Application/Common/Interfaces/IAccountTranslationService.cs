namespace CoreAccounting.Application.Common.Interfaces;

public sealed record AccountTranslateResult(bool Success, string NameZh, string? ErrorMessage);

public interface IAccountTranslationService
{
    Task<AccountTranslateResult> TranslateSingleAsync(
        string nameId,
        string? accountTypeNameId,
        string? accountTypeNameZh,
        CancellationToken ct);
}
