import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from './client'
import type { GameFilters } from './types'

// Hooks TanStack Query : cache, états de chargement / erreur et rafraîchissement après une mutation.
// Toutes les clés commencent par 'players' : invalider ['players'] rafraîchit toute l'application.

export const queryKeys = {
  players: ['players'] as const,
  player: (username: string) => ['players', username] as const,
  games: (username: string, filters: GameFilters) => ['players', username, 'games', filters] as const,
  stats: (username: string, speed?: string) => ['players', username, 'stats', speed ?? 'all'] as const,
}

export function usePlayers() {
  return useQuery({ queryKey: queryKeys.players, queryFn: api.getPlayers })
}

export function usePlayer(username: string) {
  return useQuery({ queryKey: queryKeys.player(username), queryFn: () => api.getPlayer(username) })
}

export function useGames(username: string, filters: GameFilters) {
  return useQuery({
    queryKey: queryKeys.games(username, filters),
    queryFn: () => api.getGames(username, filters),
    // Garde la page précédente affichée pendant le chargement de la suivante (pas de « saut »).
    placeholderData: keepPreviousData,
  })
}

export function useStats(username: string, speed?: string) {
  return useQuery({
    queryKey: queryKeys.stats(username, speed),
    queryFn: () => api.getStats(username, speed),
    placeholderData: keepPreviousData,
  })
}

export function useImportGames() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ username, max }: { username: string; max?: number }) => api.importGames(username, max),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.players }),
  })
}

export function useDeletePlayer() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (username: string) => api.deletePlayer(username),
    // Seule la liste est rafraîchie : les données du joueur supprimé expirent d'elles-mêmes du cache.
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.players, exact: true }),
  })
}
