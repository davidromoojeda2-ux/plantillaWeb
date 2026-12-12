// Entrada de la calculadora solar: une la página con lo que ofrece el navegador.
import { startCalculator } from './app.ts';

const root = document.querySelector<HTMLElement>('.calc');
if (root) {
  // En pantallas pequeñas el recorrido queda debajo del formulario: se abre si se quiere.
  if (matchMedia('(max-width: 1023px)').matches) root.querySelector('[data-trail]')?.removeAttribute('open');

  startCalculator(root, {
    geolocator: navigator.geolocation as Geolocation | undefined,
    copy: navigator.clipboard ? text => navigator.clipboard.writeText(text) : undefined,
    save: saveFile
  });
}

function saveFile(file: Blob, name: string): void {
  const link = document.createElement('a');
  link.href = URL.createObjectURL(file);
  link.download = name;
  link.click();
  // Safari lee el archivo después del clic: se libera al cabo de un minuto.
  setTimeout(() => URL.revokeObjectURL(link.href), 60_000);
}
