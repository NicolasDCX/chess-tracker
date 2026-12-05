import type { GameResult, ImportResult, PieceColor } from '../api/types'

const dateTimeFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium', timeStyle: 'short' })
const dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' })
const shortDateFormat = new Intl.DateTimeFormat('fr-FR', { day: 'numeric', month: 'short' })

export const formatDateTime = (iso: string | null) => (iso ? dateTimeFormat.format(new Date(iso)) : '—')

export const formatDate = (iso: string | null) => (iso ? dateFormat.format(new Date(iso)) : '—')

/** « 2026-03-14 » (DateOnly renvoyé par l'API) → « 14 mars ». */
export const formatShortDay = (day: string) => shortDateFormat.format(new Date(`${day}T00:00:00`))

export const formatPercent = (value: number) =>
  `${value.toLocaleString('fr-FR', { maximumFractionDigits: 1 })} %`

export const formatRatingDiff = (diff: number | null) => {
  if (diff === null) return ''
  return diff > 0 ? `+${diff}` : `${diff}`
}

export const plural = (count: number, singular: string, pluralForm = `${singular}s`) =>
  `${count.toLocaleString('fr-FR')} ${count > 1 ? pluralForm : singular}`

/** Cadences Lichess, de la plus rapide à la plus lente. */
export const SPEEDS = ['ultraBullet', 'bullet', 'blitz', 'rapid', 'classical', 'correspondence'] as const

const speedLabels: Record<string, string> = {
  ultraBullet: 'UltraBullet',
  bullet: 'Bullet',
  blitz: 'Blitz',
  rapid: 'Rapide',
  classical: 'Classique',
  correspondence: 'Correspondance',
}

export const speedLabel = (speed: string) => speedLabels[speed] ?? speed

export const resultLabels: Record<GameResult, string> = { win: 'Victoire', draw: 'Nulle', loss: 'Défaite' }

export const colorLabels: Record<PieceColor, string> = { white: 'Blancs', black: 'Noirs' }

const statusLabels: Record<string, string> = {
  mate: 'Mat',
  resign: 'Abandon',
  outoftime: 'Temps écoulé',
  timeout: 'Déconnexion',
  draw: 'Nulle',
  stalemate: 'Pat',
  variantEnd: 'Fin de variante',
  cheat: 'Triche',
}

export const statusLabel = (status: string) => statusLabels[status] ?? status

export const importSummary = (result: ImportResult) =>
  result.importedCount === 0
    ? `Aucune nouvelle partie : les ${plural(result.totalGames, 'partie')} de ${result.displayName} sont à jour.`
    : `${plural(result.importedCount, 'partie importée', 'parties importées')} pour ${result.displayName} ` +
      `(${plural(result.totalGames, 'partie')} au total).`
