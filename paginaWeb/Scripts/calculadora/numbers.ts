const GROUPED = /^[1-9]\d{0,2}(?:\.\d{3})+(?:,\d+)?$/; // 1.234,56
const PLAIN = /^\d+(?:[.,]\d+)?$/; // 1234,56 o 1234.56

/**
 * Lee un número escrito en formato español, con «€» opcional al final.
 * Devuelve `null` si no lo entiende: nunca adivina.
 */
export function parseSpanishNumber(text: string): number | null {
  const value = text.trim().replace(/\s*€$/, '');

  if (GROUPED.test(value)) return Number(value.replaceAll('.', '').replace(',', '.'));
  if (PLAIN.test(value)) return Number(value.replace(',', '.'));
  return null;
}
