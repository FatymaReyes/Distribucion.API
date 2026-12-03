using Distribucion.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Distribucion.Infrastructure.Identity;

public sealed class DistribucionUser : IdentityUser
{
    public bool Activo { get; private set; } = true;
    public int? ConductorId { get; private set; }
    public Conductor? Conductor { get; set; }

    internal void Activar() => Activo = true;

    internal void Desactivar() => Activo = false;

    internal void AsociarConductor(int? conductorId)
    {
        if (conductorId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(conductorId));
        }

        ConductorId = conductorId;
    }
}
