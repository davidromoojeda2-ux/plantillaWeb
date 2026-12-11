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

  dialog.addEventListener('cancel', onCancel);
  if (typeof dialog.showModal === 'function') dialog.showModal();
  else dialog.setAttribute('open', '');

  register(id, {
    dispose() {
      dialog.removeEventListener('cancel', onCancel);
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
