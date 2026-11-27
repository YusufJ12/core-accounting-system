using System.Data.Common;
using CoreAccounting.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CoreAccounting.Infrastructure.Persistence;

public sealed class TenantContext : ITenantContext
{
    public Guid? CompanyId { get; private set; }
    public bool BypassRls { get; private set; }

    public void SetCompany(Guid companyId)
    {
        CompanyId = companyId;
        BypassRls = false;
    }

    public void SetBypassRls(bool bypass)
    {
        BypassRls = bypass;
    }
}

public sealed class TenantRlsConnectionInterceptor(ITenantContext tenantContext) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var cmd = CreateRlsCommand(connection);
        cmd.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var cmd = CreateRlsCommand(connection);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CreateRlsCommand(DbConnection connection)
    {
        var cmd = connection.CreateCommand();
        var roleSql = tenantContext.BypassRls ? "RESET ROLE;" : "SET ROLE coreacc_app;";
        cmd.CommandText = $"{roleSql} SELECT set_config('app.current_company_id', @cid, false), set_config('app.bypass_rls', @bypass, false);";

        var pCid = cmd.CreateParameter();
        pCid.ParameterName = "@cid";
        pCid.Value = tenantContext.CompanyId?.ToString() ?? string.Empty;
        cmd.Parameters.Add(pCid);

        var pBypass = cmd.CreateParameter();
        pBypass.ParameterName = "@bypass";
        pBypass.Value = tenantContext.BypassRls ? "true" : "false";
        cmd.Parameters.Add(pBypass);

        return cmd;
    }
}
