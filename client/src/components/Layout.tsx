import { Link, Outlet } from 'react-router'

export function Layout() {
  return (
    <div className="app">
      <header className="app-header">
        <div className="container">
          <Link to="/" className="brand">
            <span className="brand-icon" aria-hidden="true">
              ♞
            </span>
            Chess Tracker
          </Link>
        </div>
      </header>

      <main className="container">
        <Outlet />
      </main>

      <footer className="app-footer container">
        Données issues de l'
        <a href="https://lichess.org/api" target="_blank" rel="noreferrer">
          API publique Lichess
        </a>
        . Projet portfolio — ASP.NET Core, SQL Server, React.
      </footer>
    </div>
  )
}
