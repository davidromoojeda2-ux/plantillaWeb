/**
 * Datos que se cruzan con el servidor: copia de `SolarEstimateInput` y `SolarEstimateResponse`.
 * `estimate.sample.json` es una respuesta real: si el servidor cambia, falla una prueba de .NET, y si
 * este archivo no se adapta, falla `pnpm run check:js`.
 */
export interface EstimateRequest {
  property: string;
  monthlyBill?: number;
  annualKwh?: number;
  pattern: string;
  locationId: string;
  pitch: string;
  orientation?: string;
  battery: string;
  contractedKw?: number;
  energyPrice?: number;
  surplusPrice?: number;
  roofAreaM2?: number;
  shadePercent?: number;
  panels?: number;
  quote?: number;
  meetsAidRequirements: boolean;
  batteryCost?: number;
  batteryCapacityKwh?: number;
}

export type Field = keyof EstimateRequest;

/** Los textos llegan con formato español; los números solo sirven para dibujar los gráficos. */
export interface EstimateResponse {
  intro: string;
  proposals: Proposal[];
  assumptions: Assumption[];
  attribution: string;
  attributionUrl: string;
  disclaimer: string;
  summary: string;
}

export interface Proposal {
  title: string;
  hasBattery: boolean;
  size: string;
  panels: string;
  investment: string;
  investmentNote: string;
  saving: string;
  savingNote: string;
  payback: string;
  paybackNote: string;
  coverage: string;
  coveragePercent: number;
  aid: Aid | null;
  warnings: string[];
  months: Month[];
  years: Year[];
  paybackDelay: string | null;
  sensitivity: Sensitivity | null;
  batteryBreakEven: string | null;
  quote: Quote | null;
}

/** Qué dato mueve más el resultado: una frase y una tabla con todos, de más a menos efecto. */
export interface Sensitivity {
  headline: string;
  explanation: string;
  rows: SensitivityRow[];
}

export interface SensitivityRow {
  name: string;
  value: string;
  worse: SensitivityCase;
  better: SensitivityCase;
}

export interface SensitivityCase {
  value: string;
  payback: string;
  benefit: string;
}

/** El presupuesto del visitante frente a la referencia. */
export interface Quote {
  price: string;
  reference: string;
  verdict: string;
}

export interface Aid {
  name: string;
  amount: string;
  payback: string;
  validity: string;
}

export interface Month {
  name: string;
  production: number;
  consumption: number;
  productionText: string;
  consumptionText: string;
}

export interface Year {
  year: number;
  balance: number;
  balanceText: string;
  note: string | null;
}

export interface Assumption {
  label: string;
  value: string;
  source: string;
  sourceUrl: string | null;
}

/** Error del servidor (RFC 9457), con el campo que falla si lo conoce. */
export interface Problem {
  title?: string;
  errors?: Record<string, string[]>;
}
