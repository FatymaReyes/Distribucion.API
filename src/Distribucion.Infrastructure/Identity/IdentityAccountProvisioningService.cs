using Distribucion.Application.Exceptions;
using Distribucion.Application.Interfaces;
using Distribucion.Domain.Entities;
using Distribucion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Identity;

public sealed class IdentityAccountProvisioningService : IIdentityAccountProvisioningService
{
    private readonly DistribucionDbContext _dbContext;
    private readonly UserManager<DistribucionUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly SqlServerApplicationLock _applicationLock;

    public IdentityAccountProvisioningService(
        DistribucionDbContext dbContext,
        UserManager<DistribucionUser> userManager,
        RoleManager<IdentityRole> roleManager,
        SqlServerApplicationLock applicationLock)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _applicationLock = applicationLock;
    }

    public Task CrearCuentaConductorAsync(
        int conductorId,
        string nombreUsuario,
        string password,
        CancellationToken cancellationToken)
    {
        if (conductorId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(conductorId), "El identificador del conductor debe ser mayor que cero.");
        }

        return CrearCuentaAsync(
            nombreUsuario,
            password,
            conductorId,
            DistribucionRoles.Conductor,
            cancellationToken);
    }

    public Task CrearCuentaAdministradorAsync(
        string nombreUsuario,
        string password,
        CancellationToken cancellationToken)
    {
        return CrearCuentaAsync(
            nombreUsuario,
            password,
            null,
            DistribucionRoles.Administrador,
            cancellationToken);
    }

    private async Task CrearCuentaAsync(
        string nombreUsuario,
        string password,
        int? conductorId,
        string roleName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario))
        {
            throw new ArgumentException("El nombre de usuario es obligatorio.", nameof(nombreUsuario));
        }

        ArgumentNullException.ThrowIfNull(password);
        cancellationToken.ThrowIfCancellationRequested();

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            throw new InvalidOperationException(
                $"No existe el rol Identity requerido '{roleName}'. Verifique el inicializador de roles.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (conductorId.HasValue)
            {
                await _applicationLock.AcquireAsync(
                    _dbContext,
                    AuthenticationLockResources.Conductor(conductorId.Value),
                    cancellationToken);

                var conductor = await _dbContext.Conductores
                    .FromSqlInterpolated(
                        $"SELECT * FROM [Conductores] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {conductorId.Value}")
                    .SingleOrDefaultAsync(cancellationToken);
                if (conductor is null)
                {
                    throw new ResourceNotFoundException("No se encontró el conductor indicado.");
                }

                if (!conductor.Activo)
                {
                    throw new ResourceConflictException("No se puede aprovisionar una cuenta para un conductor inactivo.");
                }

                if (await _userManager.Users.AnyAsync(
                        user => user.ConductorId == conductorId.Value,
                        cancellationToken))
                {
                    throw new ResourceConflictException("El conductor ya tiene una cuenta asociada.");
                }
            }

            var user = new DistribucionUser { UserName = nombreUsuario.Trim() };
            user.Activar();
            user.AsociarConductor(conductorId);

            var createResult = await _userManager.CreateAsync(user, password);
            ExigirResultado(createResult, "crear la cuenta");

            var roleResult = await _userManager.AddToRoleAsync(user, roleName);
            ExigirResultado(roleResult, "asignar el rol inicial");

            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException sqlException &&
                                                  (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            throw new ResourceConflictException(
                "La cuenta o la asociación del conductor ya existe.",
                exception);
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException sqlException && EsConflictoTransaccional(sqlException))
        {
            throw CrearConflictoTransaccional(exception);
        }
        catch (SqlException exception) when (EsConflictoTransaccional(exception))
        {
            throw CrearConflictoTransaccional(exception);
        }
    }

    private static bool EsConflictoTransaccional(SqlException exception)
    {
        return exception.Number is 1205 or 1222;
    }

    private static ResourceConflictException CrearConflictoTransaccional(Exception exception)
    {
        return new ResourceConflictException(
            "El aprovisionamiento entró en conflicto con una operación concurrente. Inténtalo nuevamente.",
            exception);
    }

    private static void ExigirResultado(IdentityResult result, string operacion)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errorCodes = result.Errors.Select(error => error.Code).ToArray();
        if (errorCodes.Any(code => code.StartsWith("Duplicate", StringComparison.Ordinal)))
        {
            throw new ResourceConflictException("Ya existe una cuenta con ese nombre de usuario.");
        }

        throw new InvalidOperationException(
            $"Identity rechazó la operación de {operacion}. Códigos de error: {string.Join(", ", errorCodes)}.");
    }
}
