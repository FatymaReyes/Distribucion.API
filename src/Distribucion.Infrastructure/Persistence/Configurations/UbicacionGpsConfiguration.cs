using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class UbicacionGpsConfiguration : IEntityTypeConfiguration<UbicacionGps>
{
    public void Configure(EntityTypeBuilder<UbicacionGps> builder)
    {
        builder.ToTable("UbicacionesGps", table =>
        {
            table.HasCheckConstraint("CK_UbicacionesGps_Latitud", "[Latitud] >= -90 AND [Latitud] <= 90");
            table.HasCheckConstraint("CK_UbicacionesGps_Longitud", "[Longitud] >= -180 AND [Longitud] <= 180");
            table.HasCheckConstraint("CK_UbicacionesGps_PrecisionMetros", "[PrecisionMetros] >= 0");
            table.HasCheckConstraint(
                "CK_UbicacionesGps_VelocidadMetrosPorSegundo",
                "[VelocidadMetrosPorSegundo] IS NULL OR [VelocidadMetrosPorSegundo] >= 0");
        });

        builder.HasKey(ubicacion => ubicacion.Id);
        builder.Property(ubicacion => ubicacion.Id).ValueGeneratedOnAdd();
        builder.Property(ubicacion => ubicacion.AsignacionId).IsRequired();
        builder.Property(ubicacion => ubicacion.IdentificadorPuntoDispositivo).IsRequired();
        builder.Property(ubicacion => ubicacion.Latitud).HasPrecision(9, 6).IsRequired();
        builder.Property(ubicacion => ubicacion.Longitud).HasPrecision(9, 6).IsRequired();
        builder.Property(ubicacion => ubicacion.PrecisionMetros).HasPrecision(8, 2).IsRequired();
        builder.Property(ubicacion => ubicacion.VelocidadMetrosPorSegundo).HasPrecision(8, 3).IsRequired(false);
        builder.Property(ubicacion => ubicacion.FechaCapturaUtc).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(ubicacion => ubicacion.FechaRecepcionUtc).HasColumnType("datetimeoffset(7)").IsRequired();

        builder.HasIndex(ubicacion => new { ubicacion.AsignacionId, ubicacion.IdentificadorPuntoDispositivo })
            .IsUnique();
        builder.HasIndex(ubicacion => new { ubicacion.AsignacionId, ubicacion.FechaCapturaUtc });

        builder.HasOne(ubicacion => ubicacion.Asignacion)
            .WithMany(asignacion => asignacion.UbicacionesGps)
            .HasForeignKey(ubicacion => ubicacion.AsignacionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);
    }
}
