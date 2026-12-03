using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class VehiculoConfiguration : IEntityTypeConfiguration<Vehiculo>
{
    public void Configure(EntityTypeBuilder<Vehiculo> builder)
    {
        builder.ToTable("Vehiculos");

        builder.HasKey(vehiculo => vehiculo.Id);
        builder.Property(vehiculo => vehiculo.Id).ValueGeneratedOnAdd();
        builder.Property(vehiculo => vehiculo.Marca).HasMaxLength(100).IsRequired();
        builder.Property(vehiculo => vehiculo.Modelo).HasMaxLength(100).IsRequired();
        builder.Property(vehiculo => vehiculo.Placas).HasMaxLength(20).IsRequired();
        builder.Property(vehiculo => vehiculo.CapacidadCarga).HasPrecision(12, 3).IsRequired();
        builder.Property(vehiculo => vehiculo.Activo).IsRequired();

        builder.Navigation(vehiculo => vehiculo.Asignaciones)
            .HasField("_asignaciones")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}