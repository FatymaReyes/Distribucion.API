using Distribucion.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class TiendaConfiguration : IEntityTypeConfiguration<Tienda>
{
    public void Configure(EntityTypeBuilder<Tienda> builder)
    {
        builder.ToTable("Tiendas", table =>
        {
            table.HasCheckConstraint("CK_Tiendas_Latitud", "[Latitud] >= -90 AND [Latitud] <= 90");
            table.HasCheckConstraint("CK_Tiendas_Longitud", "[Longitud] >= -180 AND [Longitud] <= 180");
        });

        builder.HasKey(tienda => tienda.Id);
        builder.Property(tienda => tienda.Id).ValueGeneratedOnAdd();
        builder.Property(tienda => tienda.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(tienda => tienda.Direccion).HasMaxLength(500).IsRequired();
        builder.Property(tienda => tienda.Latitud).HasPrecision(9, 6).IsRequired();
        builder.Property(tienda => tienda.Longitud).HasPrecision(9, 6).IsRequired();
        builder.Property(tienda => tienda.Activa).IsRequired();

        builder.Navigation(tienda => tienda.ParadasRuta)
            .HasField("_paradasRuta")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}