using ChessTracker.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChessTracker.Infrastructure.Persistence.Configurations;

internal sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Games");
        builder.HasKey(g => g.Id);

        builder.Property(g => g.LichessId).HasMaxLength(12).IsUnicode(false).IsRequired();
        builder.Property(g => g.Variant).HasMaxLength(30).IsUnicode(false);
        builder.Property(g => g.Speed).HasMaxLength(20).IsUnicode(false);
        builder.Property(g => g.Status).HasMaxLength(20).IsUnicode(false);
        builder.Property(g => g.OpponentName).HasMaxLength(50);
        builder.Property(g => g.OpeningEco).HasMaxLength(3).IsUnicode(false).IsFixedLength();
        builder.Property(g => g.OpeningName).HasMaxLength(150);
        builder.Property(g => g.OpeningFamily).HasMaxLength(100);

        // Enums stockés en texte ('White', 'Win'...) : lisible en SQL et robuste si l'enum est réordonné.
        builder.Property(g => g.PlayerColor).HasConversion<string>().HasMaxLength(5).IsUnicode(false);
        builder.Property(g => g.Result).HasConversion<string>().HasMaxLength(4).IsUnicode(false);

        builder.HasOne(g => g.Player)
            .WithMany(p => p.Games)
            .HasForeignKey(g => g.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Une même partie peut appartenir à deux joueurs suivis (les deux adversaires) :
        // l'unicité porte donc sur le couple (joueur, partie), pas sur LichessId seul.
        builder.HasIndex(g => new { g.PlayerId, g.LichessId }).IsUnique();

        // Liste paginée triée par date décroissante + bornes de l'import incrémental (MIN/MAX de PlayedAt).
        builder.HasIndex(g => new { g.PlayerId, g.PlayedAt }).IsDescending(false, true);

        // Index couvrant pour les statistiques par cadence : la requête n'a pas besoin de lire la table.
        builder.HasIndex(g => new { g.PlayerId, g.Speed, g.PlayedAt })
            .IncludeProperties(g => new { g.PlayerColor, g.Result, g.Rated, g.PlayerRating, g.PlayerRatingDiff });
    }
}
