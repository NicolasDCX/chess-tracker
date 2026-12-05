import type { ResultBreakdown } from '../api/types'

/** Barre empilée victoires / nulles / défaites, proportionnelle au nombre de parties. */
export function ResultBar({ results }: { results: ResultBreakdown }) {
  const { games, wins, draws, losses } = results
  const label = `${wins} victoires, ${draws} nulles, ${losses} défaites`

  if (games === 0) {
    return <div className="result-bar result-bar-empty" aria-label="Aucune partie" />
  }

  return (
    <div className="result-bar" role="img" aria-label={label} title={label}>
      <span className="segment win" style={{ flexGrow: wins }} />
      <span className="segment draw" style={{ flexGrow: draws }} />
      <span className="segment loss" style={{ flexGrow: losses }} />
    </div>
  )
}
