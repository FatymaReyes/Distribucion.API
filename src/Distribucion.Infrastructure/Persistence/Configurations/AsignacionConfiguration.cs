using Distribucion.Domain.Entities;
using Distribucion.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class AsignacionConfiguration : IEntityTypeConfiguration<Asignacion>
{
    public void Configure(EntityTypeBuilder<Asignacion> builder)
    {
        builder.ToTable("Asignaciones", table =>
            table.HasCheckConstraint("CK_Asignaciones_Estado", "[Estado] IN (0, 1, 2, 3)"));

        builder.HasKey(asignacion => asignacion.Id);
        builder.Property(asignacion => asignacion.Id).ValueGeneratedOnAdd();
        builder.Property(asignacion => asignacion.ConductorId).IsRequired();
        builder.Property(asignacion => asignacion.VehiculoId).IsRequired();
        builder.Property(asignacion => asignacion.VersionRutaId).IsRequired();
        builder.Property(asignacion => asignacion.FechaAsignacion).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(asignacion => asignacion.Estado).HasConversion<int>().IsRequired();
        builder.Property(asignacion => asignacion.FechaHoraInicioUtc).HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(asignacion => asignacion.FechaHoraFinUtc).HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(asignacion => asignacion.RowVersion).IsRowVersion();

        builder.HasIndex(asignacion => asignacion.ConductorId)
            .IsUnique()
            .HasFilter("[Estado] IN (0, 1)");
        builder.HasIndex(asignacion => asignacion.VehiculoId)
            .IsUnique()
            .HasFilter("[Estado] IN (0, 1)");

        builder.HasAlternateKey(asignacion => new { asignacion.Id, asignacion.VersionRutaId })
            .HasName("AK_Asignaciones_Id_VersionRutaId");

        builder.HasOne(asignacion => asignacion.Conductor)
            .WithMany(conductor => conductor.Asignaciones)
            .HasForeignKey(asignacion => asignacion.ConductorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(asignacion => asignacion.Vehiculo)
            .WithMany(vehiculo => vehiculo.Asignaciones)
            .HasForeignKey(asignacion => asignacion.VehiculoId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(asignacion => asignacion.VersionRuta)
            .WithMany(version => version.Asignaciones)
            .HasForeignKey(asignacion => asignacion.VersionRutaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(asignacion => asignacion.Visitas)
            .HasField("_visitas")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}