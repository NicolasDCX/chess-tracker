import { useState, type FormEvent } from 'react'
import { useParams, useSearchParams } from 'react-router'
import { useGames } from '../api/queries'
import type { Game, GameFilters, GameResult, PieceColor } from '../api/types'
import { ErrorMessage, Loading } from '../components/Feedback'
import { Pagination } from '../components/Pagination'
import {
  SPEEDS,
  colorLabels,
  formatDateTime,
  formatRatingDiff,
  plural,
  resultLabels,
  speedLabel,
  statusLabel,
} from '../utils/format'

const PAGE_SIZE = 20

// Les filtres vivent dans l'URL (?result=win&speed=blitz...) : on peut partager ou recharger la page.
function readFilters(params: URLSearchParams): GameFilters {
  return {
    result: (params.get('result') as GameResult | null) ?? undefined,
    color: (params.get('color') as PieceColor | null) ?? undefined,
    speed: params.get('speed') ?? undefined,
    opening: params.get('opening') ?? undefined,
    from: params.get('from') ?? undefined,
    to: params.get('to') ?? undefined,
    page: Number(params.get('page')) || 1,
    pageSize: PAGE_SIZE,
  }
}

function toSearchParams(filters: GameFilters): URLSearchParams {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(filters)) {
    if (value !== undefined && value !== '' && key !== 'pageSize' && !(key === 'page' && value === 1)) {
      params.set(key, String(value))
    }
  }
  return params
}

export function GamesTab() {
  const username = (useParams().username ?? '').toLowerCase()
  const [searchParams, setSearchParams] = useSearchParams()
  const filters = readFilters(searchParams)
  const games = useGames(username, filters)
  const [openingInput, setOpeningInput] = useState(filters.opening ?? '')

  // Tout changement de filtre ramène à la première page.
  const updateFilters = (changes: Partial<GameFilters>) =>
    setSearchParams(toSearchParams({ ...filters, page: 1, ...changes }))

  const handleOpeningSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    updateFilters({ opening: openingInput.trim() || undefined })
  }

  const resetFilters = () => {
    setOpeningInput('')
    setSearchParams(new URLSearchParams())
  }

  return (
    <section>
      <form className="filters card" onSubmit={handleOpeningSubmit}>
        <div className="field">
          <label htmlFor="result">Résultat</label>
          <select
            id="result"
            value={filters.result ?? ''}
            onChange={(event) => updateFilters({ result: (event.target.value || undefined) as GameResult | undefined })}
          >
            <option value="">Tous</option>
            {Object.entries(resultLabels).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="color">Couleur</label>
          <select
            id="color"
            value={filters.color ?? ''}
            onChange={(event) => updateFilters({ color: (event.target.value || undefined) as PieceColor | undefined })}
          >
            <option value="">Toutes</option>
            {Object.entries(colorLabels).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="speed">Cadence</label>
          <select
            id="speed"
            value={filters.speed ?? ''}
            onChange={(event) => updateFilters({ speed: event.target.value || undefined })}
          >
            <option value="">Toutes</option>
            {SPEEDS.map((speed) => (
              <option key={speed} value={speed}>
                {speedLabel(speed)}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="from">Du</label>
          <input
            id="from"
            type="date"
            value={filters.from ?? ''}
            max={filters.to}
            onChange={(event) => updateFilters({ from: event.target.value || undefined })}
          />
        </div>
        <div className="field">
          <label htmlFor="to">Au</label>
          <input
            id="to"
            type="date"
            value={filters.to ?? ''}
            min={filters.from}
            onChange={(event) => updateFilters({ to: event.target.value || undefined })}
          />
        </div>
        <div className="field grow">
          <label htmlFor="opening">Ouverture</label>
          <div className="input-group">
            <input
              id="opening"
              type="search"
              value={openingInput}
              placeholder="ex. Sicilian"
              onChange={(event) => setOpeningInput(event.target.value)}
            />
            <button type="submit" className="button">
              Rechercher
            </button>
          </div>
        </div>
        <button type="button" className="button ghost" onClick={resetFilters}>
          Réinitialiser
        </button>
      </form>

      {games.isPending ? (
        <Loading />
      ) : games.isError ? (
        <ErrorMessage error={games.error} />
      ) : (
        <>
          <p className="muted small" aria-live="polite">
            {plural(games.data.totalCount, 'partie trouvée', 'parties trouvées')}
            {games.isFetching && ' · mise à jour…'}
          </p>
          {games.data.items.length > 0 && <GamesTable games={games.data.items} />}
          <Pagination
            page={games.data.page}
            totalPages={games.data.totalPages}
            onChange={(page) => setSearchParams(toSearchParams({ ...filters, page }))}
          />
        </>
      )}
    </section>
  )
}

function GamesTable({ games }: { games: Game[] }) {
  return (
    <div className="table-wrapper">
      <table className="games-table">
        <thead>
          <tr>
            <th scope="col">Date</th>
            <th scope="col">Résultat</th>
            <th scope="col">Adversaire</th>
            <th scope="col">Cadence</th>
            <th scope="col">Ouverture</th>
            <th scope="col" className="numeric">
              Coups
            </th>
            <th scope="col">
              <span className="visually-hidden">Lien</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {games.map((game) => (
            <tr key={game.lichessId}>
              <td className="nowrap">{formatDateTime(game.playedAt)}</td>
              <td>
                <span className={`badge ${game.result}`}>{resultLabels[game.result]}</span>
                <span className="muted small"> {statusLabel(game.status)}</span>
                {game.playerRatingDiff !== null && (
                  <span className={`rating-diff ${game.playerRatingDiff >= 0 ? 'up' : 'down'}`}>
                    {formatRatingDiff(game.playerRatingDiff)}
                  </span>
                )}
              </td>
              <td>
                <span className={`piece ${game.playerColor}`} title={`Vous aviez les ${colorLabels[game.playerColor].toLowerCase()}`} />
                {game.opponentName}
                {game.opponentRating !== null && <span className="muted"> ({game.opponentRating})</span>}
              </td>
              <td className="nowrap">
                {speedLabel(game.speed)}
                {game.timeControl && <span className="muted small"> {game.timeControl}</span>}
                {!game.rated && <span className="muted small"> · amicale</span>}
              </td>
              <td className="opening">
                {game.openingEco && <span className="eco">{game.openingEco}</span>}
                {game.openingName ?? '—'}
              </td>
              <td className="numeric">{game.moveCount}</td>
              <td>
                <a href={game.url} target="_blank" rel="noreferrer" aria-label={`Voir la partie contre ${game.opponentName} sur Lichess`}>
                  Lichess ↗
                </a>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
