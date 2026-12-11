// Ventanas, dirección de la página y portapapeles para los componentes del panel.
import { register, type DotNetRef } from './registry.ts';

/** Abre la ventana como modal. Escape pide cerrarla al componente; al desmontarla, el foco vuelve a quien la abrió. */
export function openDialog(id: string, dialog: HTMLDialogElement, dotnet: DotNetRef): void {
  const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
  const onCancel = (event: Event): void => {
    // El explorador de archivos de un campo de dentro también lanza «cancel» y burbujea: no es cerrar la ventana.
    if (event.target !== dialog) return;
    event.preventDefault();
    void dotnet.invokeMethodAsync('RequestClose');
  };

  // Si se pulsa Escape varias veces seguidas, Chromium la cierra aunque «cancel» lo impida. El componente la sigue teniendo
  // abierta (por ejemplo, preguntando si se corta una subida), así que vuelve a abrirse: solo la cierra él, al desmontarla.
  const onClose = (): void => {
    if (dialog.isConnected && !dialog.open) dialog.showModal();
  };

  dialog.addEventListener('cancel', onCancel);
  dialog.addEventListener('close', onClose);
  if (typeof dialog.showModal === 'function') dialog.showModal();
  else dialog.setAttribute('open', '');

  register(id, {
    dispose() {
      dialog.removeEventListener('cancel', onCancel);
      dialog.removeEventListener('close', onClose);
      if (dialog.open && typeof dialog.close === 'function') dialog.close();
      if (opener?.isConnected) opener.focus();
    }
  });
}

/** Cambia la dirección de la barra sin recargar ni añadir una entrada al historial. Solo admite direcciones del propio sitio. */
export function replaceUrl(url: string): void {
  const target = new URL(url, location.href);
  if (target.origin !== location.origin) return;
  history.replaceState(history.state, '', target.pathname + target.search + target.hash);
}

export async function copyText(text: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(text);
    return true;
  } catch {
    return false;
  }
}
