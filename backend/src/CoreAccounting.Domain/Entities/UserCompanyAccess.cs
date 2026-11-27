using CoreAccounting.Domain.Enums;

namespace CoreAccounting.Domain.Entities;

public sealed class UserCompanyAccess
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; }
    public CompanyRole CompanyRole { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User? User { get; set; }
    public Company? Company { get; set; }
}
