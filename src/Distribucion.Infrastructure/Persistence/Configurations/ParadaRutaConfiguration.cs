using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class ParadaRutaConfiguration : IEntityTypeConfiguration<ParadaRuta>
{
    public void Configure(EntityTypeBuilder<ParadaRuta> builder)
    {
        builder.ToTable("ParadasRuta", table =>
        {
            table.HasCheckConstraint("CK_ParadasRuta_Orden", "[Orden] > 0");
            table.HasCheckConstraint("CK_ParadasRuta_Latitud", "[LatitudTiendaSnapshot] >= -90 AND [LatitudTiendaSnapshot] <= 90");
            table.HasCheckConstraint("CK_ParadasRuta_Longitud", "[LongitudTiendaSnapshot] >= -180 AND [LongitudTiendaSnapshot] <= 180");
        });

        builder.HasKey(parada => parada.Id);
        builder.Property(parada => parada.Id).ValueGeneratedOnAdd();
        builder.Property(parada => parada.VersionRutaId).IsRequired();
        builder.Property(parada => parada.TiendaId).IsRequired();
        builder.Property(parada => parada.Orden).IsRequired();
        builder.Property(parada => parada.NombreTiendaSnapshot).HasMaxLength(150).IsRequired();
        builder.Property(parada => parada.DireccionTiendaSnapshot).HasMaxLength(500).IsRequired();
        builder.Property(parada => parada.LatitudTiendaSnapshot).HasPrecision(9, 6).IsRequired();
        builder.Property(parada => parada.LongitudTiendaSnapshot).HasPrecision(9, 6).IsRequired();

        builder.HasIndex(parada => new { parada.VersionRutaId, parada.Orden }).IsUnique();
        builder.HasIndex(parada => new { parada.VersionRutaId, parada.TiendaId }).IsUnique();
        builder.HasAlternateKey(parada => new { parada.Id, parada.VersionRutaId })
            .HasName("AK_ParadasRuta_Id_VersionRutaId");

        builder.HasOne(parada => parada.VersionRuta)
            .WithMany(version => version.Paradas)
            .HasForeignKey(parada => parada.VersionRutaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(parada => parada.Tienda)
            .WithMany(tienda => tienda.ParadasRuta)
            .HasForeignKey(parada => parada.TiendaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder.Navigation(parada => parada.Visitas)
            .HasField("_visitas")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}