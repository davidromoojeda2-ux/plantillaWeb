import type { EstimateRequest, EstimateResponse, Field, Problem } from './contract.ts';
import { FIELD_STEPS } from './steps.ts';

export type Outcome =
  | { kind: 'ok'; estimate: EstimateResponse }
  | { kind: 'invalid'; field: Field; message: string }
  | { kind: 'failed'; message: string }
  /** Hay una petición posterior: esta ya no interesa. */
  | { kind: 'replaced' };

export type Estimator = (request: EstimateRequest) => Promise<Outcome>;
export type Fetcher = (url: string, init: RequestInit) => Promise<Response>;

const TIMEOUT_MS = 10_000;
const FAILURE = 'No hemos podido calcular ahora. Tus respuestas siguen aquí: prueba otra vez.';

/** Pide estimaciones de una en una: la nueva cancela la anterior. */
export function createEstimator(endpoint: string, fetcher: Fetcher = (url, init) => fetch(url, init)): Estimator {
  let current: AbortController | undefined;

  return async request => {
    current?.abort();
    const controller = new AbortController();
    current = controller;
    const timer = setTimeout(() => controller.abort(), TIMEOUT_MS);

    let outcome: Outcome;
    try {
      const response = await fetcher(endpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(request),
        signal: controller.signal
      });
      outcome = await read(response);
    } catch {
      outcome = { kind: 'failed', message: FAILURE };
    } finally {
      clearTimeout(timer);
    }
    return current === controller ? outcome : { kind: 'replaced' };
  };
}

async function read(response: Response): Promise<Outcome> {
  if (response.ok) return { kind: 'ok', estimate: (await response.json()) as EstimateResponse };
  if (response.status !== 400 && response.status !== 429) return { kind: 'failed', message: FAILURE };

  const problem = (await response.json()) as Problem;
  const [field, messages] = Object.entries(problem.errors ?? {})[0] ?? [];
  const message = messages?.[0] ?? problem.title ?? FAILURE;
  return field !== undefined && isField(field) ? { kind: 'invalid', field, message } : { kind: 'failed', message };
}

const isField = (name: string): name is Field => Object.hasOwn(FIELD_STEPS, name);
