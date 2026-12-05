using ChessTracker.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChessTracker.Infrastructure.Persistence.Configurations;

internal sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable("Players");
        builder.HasKey(p => p.Id);

        // Les identifiants Lichess sont en ASCII : varchar suffit (moitié moins de place que nvarchar).
        builder.Property(p => p.Username).HasMaxLength(30).IsUnicode(false).IsRequired();
        builder.Property(p => p.DisplayName).HasMaxLength(30).IsRequired();

        builder.HasIndex(p => p.Username).IsUnique();
    }
}
