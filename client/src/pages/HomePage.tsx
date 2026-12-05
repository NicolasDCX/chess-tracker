import { Link } from 'react-router'
import { usePlayers } from '../api/queries'
import type { PlayerSummary } from '../api/types'
import { ErrorMessage, Loading } from '../components/Feedback'
import { ImportForm } from '../components/ImportForm'
import { formatDate, formatDateTime, plural } from '../utils/format'

export function HomePage() {
  const players = usePlayers()

  return (
    <>
      <section className="card hero">
        <h1>Suivez vos parties Lichess</h1>
        <p className="muted">
          Importez les parties d'un joueur depuis l'API publique de Lichess, puis explorez-les : filtres, ouvertures
          favorites, résultats par couleur et évolution du classement.
        </p>
        <ImportForm />
      </section>

      <section>
        <h2>Joueurs suivis</h2>
        {players.isPending ? (
          <Loading />
        ) : players.isError ? (
          <ErrorMessage error={players.error} />
        ) : players.data.length === 0 ? (
          <p className="muted">Aucun joueur pour l'instant : importez un pseudo Lichess pour commencer.</p>
        ) : (
          <ul className="player-grid">
            {players.data.map((player) => (
              <li key={player.username}>
                <PlayerCard player={player} />
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function PlayerCard({ player }: { player: PlayerSummary }) {
  return (
    <Link to={`/players/${player.username}`} className="card player-card">
      <strong className="player-name">{player.displayName}</strong>
      <span>{plural(player.gameCount, 'partie')}</span>
      <span className="muted small">Dernière partie : {formatDate(player.lastGameAt)}</span>
      <span className="muted small">Mis à jour : {formatDateTime(player.lastImportedAt)}</span>
    </Link>
  )
}
