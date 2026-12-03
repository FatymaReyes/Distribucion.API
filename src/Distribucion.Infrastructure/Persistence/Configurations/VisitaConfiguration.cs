using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class VisitaConfiguration : IEntityTypeConfiguration<Visita>
{
    public void Configure(EntityTypeBuilder<Visita> builder)
    {
        builder.ToTable("Visitas", table =>
        {
            table.HasCheckConstraint("CK_Visitas_Estado", "[Estado] IN (0, 1, 2, 3, 4, 5)");
            table.HasCheckConstraint(
                "CK_Visitas_ComentarioNoCompletada",
                "[Estado] <> 4 OR ([Comentario] IS NOT NULL AND LEN(LTRIM(RTRIM([Comentario]))) > 0)");
        });

        builder.HasKey(visita => visita.Id);
        builder.Property(visita => visita.Id).ValueGeneratedOnAdd();
        builder.Property(visita => visita.AsignacionId).IsRequired();
        builder.Property(visita => visita.ParadaRutaId).IsRequired();
        builder.Property<int>("VersionRutaId").IsRequired();
        builder.Property(visita => visita.RowVersion).IsRowVersion();
        builder.Property(visita => visita.Estado).HasConversion<int>().IsRequired();
        builder.Property(visita => visita.FechaHoraLlegadaUtc).HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(visita => visita.FechaHoraFinalizacionUtc).HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(visita => visita.Comentario).HasMaxLength(2000).IsRequired(false);

        builder.HasIndex(visita => new { visita.AsignacionId, visita.ParadaRutaId }).IsUnique();

        builder.HasOne(visita => visita.Asignacion)
            .WithMany(asignacion => asignacion.Visitas)
            .HasForeignKey(nameof(Visita.AsignacionId), "VersionRutaId")
            .HasPrincipalKey(asignacion => new { asignacion.Id, asignacion.VersionRutaId })
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(visita => visita.ParadaRuta)
            .WithMany(parada => parada.Visitas)
            .HasForeignKey(nameof(Visita.ParadaRutaId), "VersionRutaId")
            .HasPrincipalKey(parada => new { parada.Id, parada.VersionRutaId })
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);
    }
}