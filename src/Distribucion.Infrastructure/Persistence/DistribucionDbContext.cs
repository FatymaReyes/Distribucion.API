using Distribucion.Domain.Entities;
using Distribucion.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Distribucion.Infrastructure.Persistence;

public class DistribucionDbContext : IdentityDbContext<DistribucionUser>
{
    public DistribucionDbContext(DbContextOptions<DistribucionDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ruta> Rutas => Set<Ruta>();
    public DbSet<VersionRuta> VersionesRuta => Set<VersionRuta>();
    public DbSet<ParadaRuta> ParadasRuta => Set<ParadaRuta>();
    public DbSet<Tienda> Tiendas => Set<Tienda>();
    public DbSet<Conductor> Conductores => Set<Conductor>();
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<Asignacion> Asignaciones => Set<Asignacion>();
    public DbSet<Visita> Visitas => Set<Visita>();
    public DbSet<UbicacionGps> UbicacionesGps => Set<UbicacionGps>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DistribucionDbContext).Assembly);
    }
}