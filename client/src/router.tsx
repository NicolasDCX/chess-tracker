import { createBrowserRouter } from 'react-router'
import { Layout } from './components/Layout'
import { GamesTab } from './pages/GamesTab'
import { HomePage } from './pages/HomePage'
import { NotFoundPage } from './pages/NotFoundPage'
import { PlayerPage } from './pages/PlayerPage'

export const router = createBrowserRouter([
  {
    path: '/',
    element: <Layout />,
    children: [
      { index: true, element: <HomePage /> },
      {
        path: 'players/:username',
        element: <PlayerPage />,
        children: [
          { index: true, element: <GamesTab /> },
          {
            path: 'stats',
            // Chargé à la demande : la librairie de graphiques (Recharts) n'alourdit pas la page d'accueil.
            lazy: async () => ({ Component: (await import('./pages/StatsTab')).StatsTab }),
          },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
