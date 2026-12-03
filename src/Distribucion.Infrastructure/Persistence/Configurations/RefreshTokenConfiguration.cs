using Distribucion.Domain.Entities;
using Distribucion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Distribucion.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens", table =>
        {
            table.HasCheckConstraint(
                "CK_RefreshTokens_Expiration",
                "[FechaExpiracionUtc] > [FechaCreacionUtc]");
            table.HasCheckConstraint(
                "CK_RefreshTokens_UsedAndReplacement",
                "([FechaUsoUtc] IS NULL AND [ReplacedByTokenId] IS NULL) OR " +
                "([FechaUsoUtc] IS NOT NULL AND [ReplacedByTokenId] IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_RefreshTokens_UsedDate",
                "[FechaUsoUtc] IS NULL OR ([FechaUsoUtc] >= [FechaCreacionUtc] AND [FechaUsoUtc] < [FechaExpiracionUtc])");
            table.HasCheckConstraint(
                "CK_RefreshTokens_RevokedDate",
                "[FechaRevocacionUtc] IS NULL OR " +
                "([FechaRevocacionUtc] >= [FechaCreacionUtc] AND " +
                "([FechaUsoUtc] IS NULL OR [FechaRevocacionUtc] >= [FechaUsoUtc]))");
            table.HasCheckConstraint(
                "CK_RefreshTokens_NotSelfReplaced",
                "[ReplacedByTokenId] IS NULL OR [ReplacedByTokenId] <> [Id]");
            table.HasCheckConstraint(
                "CK_RefreshTokens_TokenHash",
                "LEN([TokenHash]) = 64 AND [TokenHash] NOT LIKE '%[^0-9a-f]%'");
        });

        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).ValueGeneratedNever();
        builder.Property(token => token.UserId).HasMaxLength(450).IsRequired();
        builder.Property(token => token.TokenHash)
            .HasColumnType("char(64)")
            .IsUnicode(false)
            .HasMaxLength(64)
            .IsFixedLength()
            .IsRequired();
        builder.Property(token => token.FamilyId).IsRequired();
        builder.Property(token => token.FechaCreacionUtc).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(token => token.FechaExpiracionUtc).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(token => token.FechaUsoUtc).HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(token => token.FechaRevocacionUtc).HasColumnType("datetimeoffset(7)").IsRequired(false);
        builder.Property(token => token.ReplacedByTokenId).IsRequired(false);

        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => token.FamilyId);
        builder.HasIndex(token => new { token.UserId, token.FamilyId });

        builder.HasOne<DistribucionUser>()
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(token => token.ReplacedByToken)
            .WithOne()
            .HasForeignKey<RefreshToken>(token => token.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
