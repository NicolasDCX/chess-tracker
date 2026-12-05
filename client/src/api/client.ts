import type {
  GameFilters,
  Game,
  ImportResult,
  PagedResult,
  PlayerStats,
  PlayerSummary,
  ProblemDetails,
} from './types'

// Vide en développement (proxy Vite) ; à renseigner si l'API est servie sur une autre origine.
const BASE_URL = import.meta.env.VITE_API_URL ?? ''

/** Erreur HTTP de l'API, avec un message lisible par l'utilisateur. */
export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(`${BASE_URL}/api${path}`, {
      ...init,
      headers: { Accept: 'application/json', ...init?.headers },
    })
  } catch {
    throw new ApiError("Impossible de joindre l'API. Vérifiez qu'elle est démarrée.", 0)
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  return (response.status === 204 ? undefined : await response.json()) as T
}

async function toApiError(response: Response): Promise<ApiError> {
  try {
    const problem = (await response.json()) as ProblemDetails
    const validationErrors = problem.errors ? Object.values(problem.errors).flat().join(' ') : undefined
    const message = problem.detail ?? validationErrors ?? problem.title ?? `Erreur ${response.status}`
    return new ApiError(message, response.status)
  } catch {
    return new ApiError(`Erreur ${response.status}`, response.status)
  }
}

function toQueryString(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      search.set(key, String(value))
    }
  }
  const query = search.toString()
  return query ? `?${query}` : ''
}

const player = (username: string) => `/players/${encodeURIComponent(username)}`

export const api = {
  getPlayers: () => request<PlayerSummary[]>('/players'),

  getPlayer: (username: string) => request<PlayerSummary>(player(username)),

  importGames: (username: string, max?: number) =>
    request<ImportResult>(`${player(username)}/import${toQueryString({ max })}`, { method: 'POST' }),

  getGames: (username: string, filters: GameFilters) =>
    request<PagedResult<Game>>(`${player(username)}/games${toQueryString({ ...filters })}`),

  getStats: (username: string, speed?: string) =>
    request<PlayerStats>(`${player(username)}/stats${toQueryString({ speed })}`),

  deletePlayer: (username: string) => request<void>(player(username), { method: 'DELETE' }),
}
