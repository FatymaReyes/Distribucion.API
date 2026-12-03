using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class ConductorConfiguration : IEntityTypeConfiguration<Conductor>
{
    public void Configure(EntityTypeBuilder<Conductor> builder)
    {
        builder.ToTable("Conductores");

        builder.HasKey(conductor => conductor.Id);
        builder.Property(conductor => conductor.Id).ValueGeneratedOnAdd();
        builder.Property(conductor => conductor.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(conductor => conductor.Apellidos).HasMaxLength(150).IsRequired();
        builder.Property(conductor => conductor.Telefono).HasMaxLength(30).IsRequired();
        builder.Property(conductor => conductor.Correo).HasMaxLength(254).IsRequired();
        builder.Property(conductor => conductor.Activo).IsRequired();

        builder.Navigation(conductor => conductor.Asignaciones)
            .HasField("_asignaciones")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}