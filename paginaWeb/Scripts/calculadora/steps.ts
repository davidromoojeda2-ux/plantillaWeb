import type { Field } from './contract.ts';

export const RESULT_STEP = 5;

/** Paso en pantalla y el más lejano al que se ha llegado. */
export interface Progress {
  readonly current: number;
  readonly reached: number;
}

export const START: Progress = { current: 1, reached: 1 };

/** Paso en el que se pregunta cada dato, para llevar allí a quien tenga que corregirlo. */
export const FIELD_STEPS: Readonly<Record<Field, number>> = {
  property: 1,
  monthlyBill: 2,
  annualKwh: 2,
  pattern: 2,
  locationId: 3,
  pitch: 3,
  orientation: 3,
  battery: 4,
  contractedKw: RESULT_STEP,
  energyPrice: RESULT_STEP,
  surplusPrice: RESULT_STEP,
  roofAreaM2: RESULT_STEP,
  shadePercent: RESULT_STEP,
  panels: RESULT_STEP,
  quote: RESULT_STEP,
  meetsAidRequirements: RESULT_STEP,
  batteryCost: RESULT_STEP,
  batteryCapacityKwh: RESULT_STEP
};

export function advance({ current, reached }: Progress): Progress {
  const next = Math.min(current + 1, RESULT_STEP);
  return { current: next, reached: Math.max(reached, next) };
}

export function back({ current, reached }: Progress): Progress {
  return { current: Math.max(current - 1, 1), reached };
}

/** No se puede saltar a un paso que todavía no se ha visto. */
export function goTo(progress: Progress, step: number): Progress {
  return step >= 1 && step <= progress.reached ? { current: step, reached: progress.reached } : progress;
}
