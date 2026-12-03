using Distribucion.Application.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence.Repositories;

internal static class SqlServerReservationLocks
{
    public static async Task<bool> BloquearVersionAsync(
        DistribucionDbContext dbContext, int id, CancellationToken cancellationToken)
    {
        try
        {
            var version = await dbContext.VersionesRuta
                .FromSqlInterpolated($"SELECT * FROM [VersionesRuta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken);
            return version is not null;
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }

    public static async Task BloquearTiendasAsync(
        DistribucionDbContext dbContext, IReadOnlyCollection<int> tiendaIds, CancellationToken cancellationToken)
    {
        try
        {
            // El orden común evita interbloqueos entre rutas con las mismas tiendas.
            foreach (var id in tiendaIds.Distinct().OrderBy(id => id))
            {
                var tienda = await dbContext.Tiendas
                    .FromSqlInterpolated($"SELECT * FROM [Tiendas] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
                    .AsNoTracking()
                    .SingleOrDefaultAsync(cancellationToken);
                if (tienda is null)
                {
                    throw new ResourceNotFoundException($"No se encontró la tienda con ID {id}.");
                }
            }
        }
        catch (SqlException exception) when (SqlServerWriteConflict.EsConflictoRecuperable(exception))
        {
            throw SqlServerWriteConflict.CrearExcepcion(exception);
        }
    }
}
