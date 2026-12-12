import type { EstimateRequest, Field } from './contract.ts';
import { parseSpanishNumber } from './numbers.ts';

export interface AnswerProblem {
  field: Field;
  message: string;
}

/** Un campo oculto va desactivado y no llega aquí: el formulario no envía lo que no se ve. */
const OPTIONAL_NUMBERS = [
  'contractedKw', 'energyPrice', 'surplusPrice', 'roofAreaM2', 'shadePercent', 'panels', 'quote',
  'batteryCost', 'batteryCapacityKwh'
] as const satisfies readonly Field[];

/**
 * Pasa el formulario a una petición. Aquí solo se comprueba que cada dato esté y se entienda: los
 * rangos los decide el servidor, que es quien tiene las reglas.
 */
export function readAnswers(data: FormData): { request: EstimateRequest; problems: AnswerProblem[] } {
  const problems: AnswerProblem[] = [];
  const text = (name: string) => String(data.get(name) ?? '').trim();

  const request: EstimateRequest = {
    property: text('property'),
    pattern: text('pattern'),
    locationId: text('locationId'),
    pitch: text('pitch'),
    battery: text('battery'),
    meetsAidRequirements: data.has('meetsAidRequirements')
  };
  if (request.pitch !== 'flat') request.orientation = text('orientation');
  if (request.locationId === '') problems.push({ field: 'locationId', message: 'Elige tu provincia.' });

  const usage = text('usage') === 'kwh' ? 'annualKwh' : 'monthlyBill';
  readNumber(usage, `Escribe un número, por ejemplo ${usage === 'annualKwh' ? '3.500' : '80'}.`);
  for (const field of OPTIONAL_NUMBERS)
    if (text(field) !== '') readNumber(field, 'Escribe un número o deja el campo vacío.');

  return { request, problems };

  function readNumber(field: typeof usage | (typeof OPTIONAL_NUMBERS)[number], message: string): void {
    const value = parseSpanishNumber(text(field));
    if (value === null) problems.push({ field, message });
    else if (field === 'panels' && !Number.isInteger(value)) problems.push({ field, message: 'Escribe un número de placas sin decimales.' });
    else request[field] = value;
  }
}
