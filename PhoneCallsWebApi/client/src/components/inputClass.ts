/** Клас поля Bootstrap з урахуванням помилки: 'form-control is-invalid'. */
export const inputClass = (error?: string[], base = 'form-control') => (error ? `${base} is-invalid` : base)
