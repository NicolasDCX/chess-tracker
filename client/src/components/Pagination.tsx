interface PaginationProps {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

export function Pagination({ page, totalPages, onChange }: PaginationProps) {
  if (totalPages <= 1) return null

  return (
    <nav className="pagination" aria-label="Pagination">
      <button type="button" className="button ghost" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        ← Précédente
      </button>
      <span>
        Page {page} / {totalPages}
      </span>
      <button type="button" className="button ghost" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
        Suivante →
      </button>
    </nav>
  )
}
