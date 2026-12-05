import { Link } from 'react-router'

export function NotFoundPage() {
  return (
    <section className="card">
      <h1>Page introuvable</h1>
      <p>
        <Link to="/">← Retour à l'accueil</Link>
      </p>
    </section>
  )
}
