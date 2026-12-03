using System.Data;
using Distribucion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Identity;

public sealed class IdentityRoleInitializer
{
    private const int NumeroTablasIdentity = 7;
    private const string ComprobarTablasSql = """
        SELECT COUNT(*)
        FROM sys.tables AS tables
        INNER JOIN sys.schemas AS schemas ON schemas.schema_id = tables.schema_id
        WHERE schemas.name = N'dbo'
          AND tables.name IN (
              N'AspNetUsers', N'AspNetRoles', N'AspNetUserClaims', N'AspNetUserLogins',
              N'AspNetUserRoles', N'AspNetUserTokens', N'AspNetRoleClaims')
        """;

    private readonly DistribucionDbContext _dbContext;
    private readonly RoleManager<IdentityRole> _roleManager;

    public IdentityRoleInitializer(
        DistribucionDbContext dbContext,
        RoleManager<IdentityRole> roleManager)
    {
        _dbContext = dbContext;
        _roleManager = roleManager;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await VerificarTablasIdentityAsync(_dbContext, cancellationToken);
        foreach (var roleName in DistribucionRoles.Iniciales)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
            if (result.Succeeded)
            {
                continue;
            }

            if (await _roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var errorCodes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException(
                $"No se pudo crear el rol Identity '{roleName}'. Errores: {errorCodes}.");
        }
    }

    private static async Task VerificarTablasIdentityAsync(
        DistribucionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = dbContext.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = ComprobarTablasSql;
            command.CommandType = CommandType.Text;

            var result = await command.ExecuteScalarAsync(cancellationToken);
            var tableCount = Convert.ToInt32(result);
            if (tableCount != NumeroTablasIdentity)
            {
                throw new InvalidOperationException(
                    "Faltan una o más tablas de ASP.NET Core Identity en la base de datos. " +
                    "Aplique manualmente la migración AddIdentityAccounts antes de iniciar la API; " +
                    "el inicializador no aplica ni crea migraciones.");
            }
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
