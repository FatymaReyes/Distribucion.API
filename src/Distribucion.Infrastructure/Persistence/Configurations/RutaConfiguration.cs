using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class RutaConfiguration : IEntityTypeConfiguration<Ruta>
{
    public void Configure(EntityTypeBuilder<Ruta> builder)
    {
        builder.ToTable("Rutas", table =>
            table.HasCheckConstraint("CK_Rutas_Estado", "[Estado] IN (0, 1)"));

        builder.HasKey(ruta => ruta.Id);
        builder.Property(ruta => ruta.Id).ValueGeneratedOnAdd();
        builder.Property(ruta => ruta.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(ruta => ruta.FechaCreacion).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(ruta => ruta.Estado).HasConversion<int>().IsRequired();

        builder.Ignore(ruta => ruta.Asignaciones);
        builder.Navigation(ruta => ruta.Versiones)
            .HasField("_versiones")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}