using ChessTracker.Core.Domain;

namespace ChessTracker.Core.Dtos;

// Contrats exposés par l'API (sérialisés en JSON camelCase).

public sealed record PlayerSummaryDto(
    string Username,
    string DisplayName,
    int GameCount,
    DateTime? LastGameAt,
    DateTime? LastImportedAt);

public sealed record ImportResultDto(
    string Username,
    string DisplayName,
    int ImportedCount,
    int SkippedCount,
    int TotalGames,
    DateTime ImportedAt);

public sealed record GameDto(
    string LichessId,
    string Url,
    DateTime PlayedAt,
    bool Rated,
    string Variant,
    string Speed,
    string? TimeControl,
    PieceColor PlayerColor,
    GameResult Result,
    string Status,
    int? PlayerRating,
    int? PlayerRatingDiff,
    string OpponentName,
    int? OpponentRating,
    string? OpeningEco,
    string? OpeningName,
    int MoveCount);

public sealed record ResultBreakdownDto(
    int Games,
    int Wins,
    int Draws,
    int Losses,
    double WinRate,
    double ScoreRate);

public sealed record GroupStatsDto(string Key, ResultBreakdownDto Results);

public sealed record OpeningStatsDto(string Family, ResultBreakdownDto Results);

public sealed record RatingPointDto(DateOnly Date, int Rating);

public sealed record PlayerStatsDto(
    string Username,
    string? Speed,
    ResultBreakdownDto Overall,
    IReadOnlyList<GroupStatsDto> ByColor,
    IReadOnlyList<GroupStatsDto> BySpeed,
    IReadOnlyList<OpeningStatsDto> TopOpenings,
    string? RatingSpeed,
    IReadOnlyList<RatingPointDto> RatingHistory);
