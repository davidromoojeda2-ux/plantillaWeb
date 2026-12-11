import { type Fetcher, post, readProblem, type Rejection } from './api.ts';
import type { EstimateRequest } from './contract.ts';

export type ReportOutcome = { kind: 'ok'; file: Blob; name: string } | Rejection;

const FAILURE = 'No hemos podido preparar el PDF. Tu resultado sigue aquí: prueba otra vez.';

/** Pide el informe con las mismas respuestas que la estimación: las cifras las calcula el servidor. */
export function createReportDownloader(endpoint: string, fetcher?: Fetcher): (request: EstimateRequest) => Promise<ReportOutcome> {
  return async request => {
    try {
      return await post(endpoint, request, new AbortController(), async response => {
        if (!response.ok) return readProblem(response, FAILURE);
        if (!response.headers.get('Content-Type')?.startsWith('application/pdf')) return { kind: 'failed', message: FAILURE };
        return { kind: 'ok', file: await response.blob(), name: fileName(response) };
      }, fetcher);
    } catch {
      return { kind: 'failed', message: FAILURE };
    }
  };
}

const fileName = (response: Response) =>
  /filename="?([\w.-]+)/.exec(response.headers.get('Content-Disposition') ?? '')?.[1] ?? 'estimacion-solar.pdf';
