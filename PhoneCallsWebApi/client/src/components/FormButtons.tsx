/** «Зберегти» / «Скасувати» внизу форми. */
export function FormButtons({ saving, onCancel }: { saving: boolean; onCancel: () => void }) {
  return (
    <div className="d-flex gap-2 mt-4">
      <button type="submit" className="btn btn-primary" disabled={saving}>
        {saving && <span className="spinner-border spinner-border-sm me-2" />}
        Зберегти
      </button>
      <button type="button" className="btn btn-outline-secondary" onClick={onCancel}>Скасувати</button>
    </div>
  )
}
