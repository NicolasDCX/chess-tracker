// Types TypeScript alignés sur les DTO de l'API (ChessTracker.Core/Dtos).

export type PieceColor = 'white' | 'black'
export type GameResult = 'win' | 'draw' | 'loss'

export interface PlayerSummary {
  username: string
  displayName: string
  gameCount: number
  lastGameAt: string | null
  lastImportedAt: string | null
}

export interface ImportResult {
  username: string
  displayName: string
  importedCount: number
  skippedCount: number
  totalGames: number
  importedAt: string
}

export interface Game {
  lichessId: string
  url: string
  playedAt: string
  rated: boolean
  variant: string
  speed: string
  timeControl: string | null
  playerColor: PieceColor
  result: GameResult
  status: string
  playerRating: number | null
  playerRatingDiff: number | null
  opponentName: string
  opponentRating: number | null
  openingEco: string | null
  openingName: string | null
  moveCount: number
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface ResultBreakdown {
  games: number
  wins: number
  draws: number
  losses: number
  winRate: number
  scoreRate: number
}

export interface GroupStats {
  key: string
  results: ResultBreakdown
}

export interface OpeningStats {
  family: string
  results: ResultBreakdown
}

export interface RatingPoint {
  date: string
  rating: number
}

export interface PlayerStats {
  username: string
  speed: string | null
  overall: ResultBreakdown
  byColor: GroupStats[]
  bySpeed: GroupStats[]
  topOpenings: OpeningStats[]
  ratingSpeed: string | null
  ratingHistory: RatingPoint[]
}

/** Filtres de la liste des parties (envoyés en query string). */
export interface GameFilters {
  result?: GameResult
  color?: PieceColor
  speed?: string
  opening?: string
  from?: string
  to?: string
  page?: number
  pageSize?: number
}

/** Format d'erreur standard renvoyé par l'API (RFC 9457). */
export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}
