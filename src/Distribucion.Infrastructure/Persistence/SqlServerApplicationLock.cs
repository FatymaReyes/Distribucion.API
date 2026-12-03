using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Distribucion.Infrastructure.Persistence;

public sealed class SqlServerApplicationLock
{
    private const int LockTimeoutMilliseconds = 10000;

    public async Task AcquireAsync(
        DistribucionDbContext dbContext,
        string resource,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        var transaction = dbContext.Database.CurrentTransaction
            ?? throw new InvalidOperationException("El bloqueo requiere una transacción SQL activa.");
        var connection = dbContext.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText =
            "DECLARE @result int; " +
            "EXEC @result = sys.sp_getapplock " +
            "@Resource = @resource, @LockMode = N'Exclusive', " +
            "@LockOwner = N'Transaction', @LockTimeout = @lockTimeout; " +
            "SELECT @result;";

        var resourceParameter = command.CreateParameter();
        resourceParameter.ParameterName = "@resource";
        resourceParameter.DbType = DbType.String;
        resourceParameter.Size = 255;
        resourceParameter.Value = resource;
        command.Parameters.Add(resourceParameter);

        var timeoutParameter = command.CreateParameter();
        timeoutParameter.ParameterName = "@lockTimeout";
        timeoutParameter.DbType = DbType.Int32;
        timeoutParameter.Value = LockTimeoutMilliseconds;
        command.Parameters.Add(timeoutParameter);

        var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        if (result < 0)
        {
            throw new TimeoutException("No se pudo adquirir el bloqueo transaccional de autenticación.");
        }
    }
}

internal static class AuthenticationLockResources
{
    public static string User(string userId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(userId));
        return $"Distribucion:Auth:User:{Convert.ToHexString(hash)}";
    }

    public static string Conductor(int conductorId) => $"Distribucion:Auth:Conductor:{conductorId}";
    public static string Family(Guid familyId) => $"Distribucion:Auth:Family:{familyId:N}";
}