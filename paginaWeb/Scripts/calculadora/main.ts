// Entrada de la calculadora solar: une la página con lo que ofrece el navegador.
import { startCalculator } from './app.ts';

const root = document.querySelector<HTMLElement>('.calc');
if (root) {
  // En pantallas pequeñas el recorrido queda debajo del formulario: se abre si se quiere.
  if (matchMedia('(max-width: 1023px)').matches) root.querySelector('[data-trail]')?.removeAttribute('open');

  startCalculator(root, {
    geolocator: navigator.geolocation as Geolocation | undefined,
    copy: navigator.clipboard ? text => navigator.clipboard.writeText(text) : undefined
  });
}
