const CR_TIMEZONE = 'America/Costa_Rica';
export const INTERVIEW_EARLY_COMPLETION_TOLERANCE_MINUTES = 15;

/**
 * Normaliza una marca de tiempo ISO o un valor de input `datetime-local`
 * asumiendo horario de Costa Rica (UTC-6) cuando carece de desplazamiento explícito.
 */
export function parseCostaRicaTimestamp(value?: string | null): Date | null {
  if (!value) return null;
  const trimmed = value.trim();
  if (!trimmed) return null;

  const hasExplicitOffset = /([zZ]|[+-]\d{2}:?\d{2})$/.test(trimmed);
  let normalized = trimmed;
  if (!hasExplicitOffset) {
    normalized = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(trimmed)
      ? `${trimmed}:00-06:00`
      : `${trimmed}-06:00`;
  }

  const parsed = new Date(normalized);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

/**
 * Formato natural compacto en español y horario de Costa Rica (UTC-6).
 * Ej.: "3 dic 2026, 2:15 p. m."
 */
export function formatCostaRicaDateTime(value?: string | null): string {
  const parsed = parseCostaRicaTimestamp(value);
  if (!parsed) return value || '—';

  try {
    return new Intl.DateTimeFormat('es-CR', {
      timeZone: CR_TIMEZONE,
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      hour: 'numeric',
      minute: '2-digit',
      hour12: true,
    }).format(parsed);
  } catch {
    return value || '—';
  }
}

/**
 * Formato natural extendido en español y horario de Costa Rica (UTC-6).
 * Ej.: "jueves, 3 de diciembre de 2026, 2:15 p. m."
 */
export function formatCostaRicaDateTimeLong(value?: string | null): string {
  const parsed = parseCostaRicaTimestamp(value);
  if (!parsed) return value || '—';

  try {
    return new Intl.DateTimeFormat('es-CR', {
      timeZone: CR_TIMEZONE,
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      hour: 'numeric',
      minute: '2-digit',
      hour12: true,
    }).format(parsed);
  } catch {
    return formatCostaRicaDateTime(value);
  }
}
