// Enlaces «Configurar cookies» del sitio público (cambio consentimiento-solo-google). El único aviso de
// consentimiento es el mensaje RGPD de Google (AdSense > Privacidad y mensajes), que llega con adsbygoogle.js.
// Los enlaces salen ocultos y se muestran cuando Google informa de que el RGPD se aplica a quien visita; al
// pulsarlos, reabren ese mensaje para revisar o retirar el consentimiento.

interface TcData {
  gdprApplies?: boolean;
}

type TcfApi = (command: string, version: number, callback: (data: TcData | null, success: boolean) => void) => void;

/** Cola de Funding Choices: Google ejecuta cada función cuando llega su momento. */
export type GoogleFcCallback = Partial<Record<'CONSENT_DATA_READY' | 'CONSENT_API_READY', () => void>>;

declare global {
  interface Window {
    googlefc?: {
      callbackQueue?: GoogleFcCallback[];
      showRevocationMessage?: () => void;
    };
    __tcfapi?: TcfApi;
  }
}

/** Lo que se muestra cuando el RGPD se aplica: el enlace o el elemento que lo contiene. */
export const CONSENT_LINK = '[data-google-consent]';

/** Lo que reabre el mensaje de Google al pulsarlo. */
export const CONSENT_OPENER = '[data-google-consent-open]';

function enqueue(callback: GoogleFcCallback): void {
  window.googlefc ??= {};
  (window.googlefc.callbackQueue ??= []).push(callback);
}

/** Muestra los enlaces si Google informa de que el RGPD se aplica. Si Google no carga, siguen ocultos. */
export function revealWhenGdprApplies(root: ParentNode = document): void {
  if (!root.querySelector(CONSENT_LINK)) return;

  enqueue({
    CONSENT_DATA_READY: () => {
      window.__tcfapi?.('addEventListener', 2, (data, success) => {
        if (!success || data?.gdprApplies !== true) return;
        root.querySelectorAll<HTMLElement>(CONSENT_LINK).forEach(element => { element.hidden = false; });
      });
    }
  });
}

/** Reabre el mensaje de Google. Sin Google cargado, el enlace lleva a la política de cookies. */
export function openGoogleMessage(event: MouseEvent): void {
  const opener = event.target instanceof Element ? event.target.closest(CONSENT_OPENER) : null;
  if (!opener || typeof window.__tcfapi !== 'function') return;

  event.preventDefault();
  enqueue({ CONSENT_API_READY: () => window.googlefc?.showRevocationMessage?.() });
}

export function start(): void {
  revealWhenGdprApplies();
  document.addEventListener('click', openGoogleMessage);
}
