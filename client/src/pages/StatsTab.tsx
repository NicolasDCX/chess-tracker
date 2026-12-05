import { useParams, useSearchParams } from 'react-router'
import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { useStats } from '../api/queries'
import type { GroupStats, PlayerStats, RatingPoint } from '../api/types'
import { ErrorMessage, Loading } from '../components/Feedback'
import { ResultBar } from '../components/ResultBar'
import { SPEEDS, colorLabels, formatPercent, formatShortDay, plural, speedLabel } from '../utils/format'

export function StatsTab() {
  const username = (useParams().username ?? '').toLowerCase()
  const [searchParams, setSearchParams] = useSearchParams()
  const speed = searchParams.get('speed') ?? undefined
  const stats = useStats(username, speed)

  return (
    <section>
      <div className="filters card">
        <div className="field">
          <label htmlFor="stats-speed">Cadence</label>
          <select
            id="stats-speed"
            value={speed ?? ''}
            onChange={(event) => setSearchParams(event.target.value ? { speed: event.target.value } : {})}
          >
            <option value="">Toutes</option>
            {SPEEDS.map((value) => (
              <option key={value} value={value}>
                {speedLabel(value)}
              </option>
            ))}
          </select>
        </div>
      </div>

      {stats.isPending ? (
        <Loading />
      ) : stats.isError ? (
        <ErrorMessage error={stats.error} />
      ) : stats.data.overall.games === 0 ? (
        <p className="muted">Aucune partie pour cette sélection.</p>
      ) : (
        <StatsContent stats={stats.data} />
      )}
    </section>
  )
}

function StatsContent({ stats }: { stats: PlayerStats }) {
  const { overall } = stats

  return (
    <>
      <div className="kpis">
        <Kpi label="Parties" value={overall.games.toLocaleString('fr-FR')} />
        <Kpi label="Victoires" value={formatPercent(overall.winRate)} detail={`${overall.wins} V · ${overall.draws} N · ${overall.losses} D`} />
        <Kpi label="Score" value={formatPercent(overall.scoreRate)} detail="victoire = 1 pt, nulle = ½ pt" />
      </div>

      <div className="stats-grid">
        <section className="card">
          <h3>Par couleur</h3>
          <GroupTable groups={stats.byColor} labelOf={(key) => colorLabels[key as 'white' | 'black'] ?? key} />
        </section>

        {stats.bySpeed.length > 1 && (
          <section className="card">
            <h3>Par cadence</h3>
            <GroupTable groups={stats.bySpeed} labelOf={speedLabel} />
          </section>
        )}

        {stats.ratingSpeed && stats.ratingHistory.length > 0 && (
          <section className="card wide">
            <h3>Évolution du classement {speedLabel(stats.ratingSpeed)}</h3>
            <RatingChart points={stats.ratingHistory} />
          </section>
        )}

        <section className="card wide">
          <h3>Ouvertures les plus jouées</h3>
          <GroupTable
            groups={stats.topOpenings.map((opening) => ({ key: opening.family, results: opening.results }))}
            labelOf={(key) => key}
          />
        </section>
      </div>
    </>
  )
}

function Kpi({ label, value, detail }: { label: string; value: string; detail?: string }) {
  return (
    <div className="card kpi">
      <span className="muted small">{label}</span>
      <strong>{value}</strong>
      {detail && <span className="muted small">{detail}</span>}
    </div>
  )
}

function GroupTable({ groups, labelOf }: { groups: GroupStats[]; labelOf: (key: string) => string }) {
  return (
    <table className="group-table">
      <thead>
        <tr>
          <th scope="col">
            <span className="visually-hidden">Groupe</span>
          </th>
          <th scope="col" className="numeric">
            Parties
          </th>
          <th scope="col" className="bar-cell">
            <span className="legend win">V</span> <span className="legend draw">N</span>{' '}
            <span className="legend loss">D</span>
          </th>
          <th scope="col" className="numeric">
            Score
          </th>
        </tr>
      </thead>
      <tbody>
        {groups.map((group) => (
          <tr key={group.key}>
            <th scope="row">{labelOf(group.key)}</th>
            <td className="numeric">{group.results.games}</td>
            <td className="bar-cell">
              <ResultBar results={group.results} />
            </td>
            <td className="numeric nowrap">{formatPercent(group.results.scoreRate)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function RatingChart({ points }: { points: RatingPoint[] }) {
  return (
    <div className="chart" role="img" aria-label={`Classement sur ${plural(points.length, 'jour')} de jeu`}>
      <ResponsiveContainer width="100%" height={260}>
        <LineChart data={points} margin={{ top: 8, right: 16, bottom: 0, left: -8 }}>
          <CartesianGrid strokeDasharray="3 3" className="chart-grid" />
          <XAxis dataKey="date" tickFormatter={formatShortDay} minTickGap={24} />
          <YAxis domain={['dataMin - 20', 'dataMax + 20']} allowDecimals={false} width={56} />
          <Tooltip
            labelFormatter={(label) => formatShortDay(String(label))}
            formatter={(value) => [value, 'Classement']}
          />
          <Line type="monotone" dataKey="rating" stroke="#3f6fd8" strokeWidth={2} dot={points.length < 40} />
        </LineChart>
      </ResponsiveContainer>
    </div>
  )
}
