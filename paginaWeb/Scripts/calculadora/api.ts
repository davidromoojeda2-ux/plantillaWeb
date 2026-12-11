import type { EstimateRequest, EstimateResponse, Field, Problem } from './contract.ts';
import { FIELD_STEPS } from './steps.ts';

/** Por qué no hay respuesta: un dato concreto o un fallo que se puede reintentar. */
export type Rejection =
  | { kind: 'invalid'; field: Field; message: string }
  | { kind: 'failed'; message: string };

export type Outcome =
  | { kind: 'ok'; estimate: EstimateResponse }
  | Rejection
  /** Hay una petición posterior: esta ya no interesa. */
  | { kind: 'replaced' };

export type Estimator = (request: EstimateRequest) => Promise<Outcome>;
export type Fetcher = (url: string, init: RequestInit) => Promise<Response>;

const TIMEOUT_MS = 10_000;
const FAILURE = 'No hemos podido calcular ahora. Tus respuestas siguen aquí: prueba otra vez.';

/** Pide estimaciones de una en una: la nueva cancela la anterior. */
export function createEstimator(endpoint: string, fetcher?: Fetcher): Estimator {
  let current: AbortController | undefined;

  return async request => {
    current?.abort();
    const controller = new AbortController();
    current = controller;

    let outcome: Outcome;
    try {
      outcome = await post(endpoint, request, controller, read, fetcher);
    } catch {
      outcome = { kind: 'failed', message: FAILURE };
    }
    return current === controller ? outcome : { kind: 'replaced' };
  };
}

/** Envía las respuestas y lee el resultado. El plazo cubre también la lectura. */
export async function post<T>(
  endpoint: string, request: EstimateRequest, controller: AbortController, read: (response: Response) => Promise<T>,
  fetcher: Fetcher = (url, init) => fetch(url, init)
): Promise<T> {
  const timer = setTimeout(() => controller.abort(), TIMEOUT_MS);
  try {
    return await read(await fetcher(endpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
      signal: controller.signal
    }));
  } finally {
    clearTimeout(timer);
  }
}

async function read(response: Response): Promise<Outcome> {
  return response.ok
    ? { kind: 'ok', estimate: (await response.json()) as EstimateResponse }
    : readProblem(response, FAILURE);
}

export async function readProblem(response: Response, failure: string): Promise<Rejection> {
  if (response.status !== 400 && response.status !== 429) return { kind: 'failed', message: failure };

  const problem = (await response.json()) as Problem;
  const [field, messages] = Object.entries(problem.errors ?? {})[0] ?? [];
  const message = messages?.[0] ?? problem.title ?? failure;
  return field !== undefined && isField(field) ? { kind: 'invalid', field, message } : { kind: 'failed', message };
}

const isField = (name: string): name is Field => Object.hasOwn(FIELD_STEPS, name);
