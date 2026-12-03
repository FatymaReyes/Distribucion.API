using Distribucion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class DistribucionUserConfiguration : IEntityTypeConfiguration<DistribucionUser>
{
    public void Configure(EntityTypeBuilder<DistribucionUser> builder)
    {
        builder.Property(user => user.Activo)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(user => user.ConductorId)
            .IsUnique()
            .HasFilter("[ConductorId] IS NOT NULL");

        builder.HasOne(user => user.Conductor)
            .WithOne()
            .HasForeignKey<DistribucionUser>(user => user.ConductorId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
