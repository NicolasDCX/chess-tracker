import { Link, NavLink, Outlet, useNavigate, useParams } from 'react-router'
import { useDeletePlayer, useImportGames, usePlayer } from '../api/queries'
import { ErrorMessage, Loading, Notice } from '../components/Feedback'
import { formatDate, formatDateTime, importSummary, plural } from '../utils/format'

/** En-tête du joueur + onglets « Parties » et « Statistiques » (routes imbriquées). */
export function PlayerPage() {
  const username = (useParams().username ?? '').toLowerCase()
  const player = usePlayer(username)
  const importGames = useImportGames()
  const deletePlayer = useDeletePlayer()
  const navigate = useNavigate()

  if (player.isPending) return <Loading />

  if (player.isError) {
    return (
      <>
        <ErrorMessage error={player.error} />
        <Link to="/">← Retour à l'accueil</Link>
      </>
    )
  }

  const { displayName, gameCount, lastGameAt, lastImportedAt } = player.data

  const handleDelete = async () => {
    if (!window.confirm(`Ne plus suivre ${displayName} et supprimer ses ${gameCount} parties ?`)) return
    await deletePlayer.mutateAsync(username)
    navigate('/')
  }

  return (
    <>
      <header className="player-header">
        <div>
          <Link to="/" className="muted small">
            ← Joueurs suivis
          </Link>
          <h1>{displayName}</h1>
          <p className="muted">
            {plural(gameCount, 'partie')} · dernière le {formatDate(lastGameAt)} · mis à jour le{' '}
            {formatDateTime(lastImportedAt)} ·{' '}
            <a href={`https://lichess.org/@/${username}`} target="_blank" rel="noreferrer">
              Profil Lichess ↗
            </a>
          </p>
        </div>
        <div className="actions">
          <button
            type="button"
            className="button primary"
            disabled={importGames.isPending}
            onClick={() => importGames.mutate({ username, max: 100 })}
          >
            {importGames.isPending ? 'Import en cours…' : 'Importer 100 parties'}
          </button>
          <button type="button" className="button danger" disabled={deletePlayer.isPending} onClick={handleDelete}>
            Supprimer
          </button>
        </div>
      </header>

      {importGames.isSuccess && <Notice>{importSummary(importGames.data)}</Notice>}
      {importGames.isError && <ErrorMessage error={importGames.error} />}
      {deletePlayer.isError && <ErrorMessage error={deletePlayer.error} />}

      <nav className="tabs" aria-label="Sections du joueur">
        <NavLink to={`/players/${username}`} end>
          Parties
        </NavLink>
        <NavLink to={`/players/${username}/stats`}>Statistiques</NavLink>
      </nav>

      {/* key : réinitialise l'état local des onglets quand on passe d'un joueur à un autre. */}
      <Outlet key={username} />
    </>
  )
}
