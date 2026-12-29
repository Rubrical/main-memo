export function formatDateTime(iso: string) {
  return new Date(iso).toLocaleString("pt-BR");
}

export function daysUntil(iso: string) {
  const millisecondsPerDay = 86_400_000;

  return Math.max(0, Math.ceil((Date.parse(iso) - Date.now()) / millisecondsPerDay));
}
