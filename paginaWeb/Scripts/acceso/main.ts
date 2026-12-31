import { signOut, sweepExpired } from '../formulario/copia-local.ts';

// Página de acceso al panel. Al salir se borra del navegador el caso de experiencia sin guardar, que puede llevar datos de otra persona.
// Si la sesión solo caducó, se conserva: al volver a entrar, el formulario ofrece recuperarlo.

if (document.body.dataset.signedOut === 'true') signOut();
sweepExpired(Date.now, (name) => name.startsWith('experience'));
