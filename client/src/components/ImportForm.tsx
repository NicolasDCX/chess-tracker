import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { useImportGames } from '../api/queries'
import { ErrorMessage } from './Feedback'

const MAX_OPTIONS = [50, 100, 200, 500]

/** Formulaire d'import : crée le joueur au premier import puis ouvre sa page. */
export function ImportForm() {
  const [username, setUsername] = useState('')
  const [max, setMax] = useState(100)
  const importGames = useImportGames()
  const navigate = useNavigate()

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    importGames.mutate(
      { username: username.trim(), max },
      { onSuccess: (result) => navigate(`/players/${result.username}`) },
    )
  }

  return (
    <form className="import-form" onSubmit={handleSubmit}>
      <div className="field grow">
        <label htmlFor="username">Pseudo Lichess</label>
        <input
          id="username"
          value={username}
          onChange={(event) => setUsername(event.target.value)}
          placeholder="ex. thibault"
          autoComplete="off"
          required
          minLength={2}
          maxLength={30}
          pattern="[A-Za-z0-9][A-Za-z0-9_\-]*"
          title="Lettres, chiffres, « _ » ou « - »"
        />
      </div>
      <div className="field">
        <label htmlFor="max">Parties à importer</label>
        <select id="max" value={max} onChange={(event) => setMax(Number(event.target.value))}>
          {MAX_OPTIONS.map((option) => (
            <option key={option} value={option}>
              {option}
            </option>
          ))}
        </select>
      </div>
      <button type="submit" className="button primary" disabled={importGames.isPending}>
        {importGames.isPending ? 'Import en cours…' : 'Importer'}
      </button>
      {importGames.isError && <ErrorMessage error={importGames.error} />}
    </form>
  )
}
