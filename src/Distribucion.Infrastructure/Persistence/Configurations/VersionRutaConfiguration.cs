using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class VersionRutaConfiguration : IEntityTypeConfiguration<VersionRuta>
{
    public void Configure(EntityTypeBuilder<VersionRuta> builder)
    {
        builder.ToTable("VersionesRuta", table =>
            table.HasCheckConstraint("CK_VersionesRuta_NumeroVersion", "[NumeroVersion] > 0"));

        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id).ValueGeneratedOnAdd();
        builder.Property(version => version.RutaId).IsRequired();
        builder.Property(version => version.NumeroVersion).IsRequired();
        builder.Property(version => version.FechaCreacionUtc).HasColumnType("datetimeoffset(7)").IsRequired();

        builder.HasIndex(version => new { version.RutaId, version.NumeroVersion }).IsUnique();

        builder.HasOne(version => version.Ruta)
            .WithMany(ruta => ruta.Versiones)
            .HasForeignKey(version => version.RutaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(version => version.Paradas)
            .HasField("_paradas")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(version => version.Asignaciones)
            .HasField("_asignaciones")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}