const IS_MAC = /Mac|iPhone|iPad/i.test(navigator.platform || navigator.userAgent);
export const MOD = IS_MAC ? '⌘' : 'Ctrl';
export const ALT = IS_MAC ? '⌥' : 'Alt';

export const keyHint = (...keys: string[]): string => keys.join('+');

export const SHORTCUTS = [
  { keys: [MOD, 'Z'], label: 'Deshacer cambios de bloques (fuera de un campo de texto)' },
  { keys: [MOD, 'Y'], label: 'Rehacer cambios de bloques' },
  { keys: ['/'], label: 'En un párrafo vacío: insertar un bloque' },
  { keys: [ALT, 'Shift', '↑'], label: 'Mover el bloque arriba' },
  { keys: [ALT, 'Shift', '↓'], label: 'Mover el bloque abajo' },
  { keys: [ALT, 'Shift', 'D'], label: 'Duplicar el bloque' },
  { keys: [ALT, 'Shift', 'Supr'], label: 'Eliminar el bloque' },
  { keys: [MOD, 'B'], label: 'Negrita' },
  { keys: [MOD, 'I'], label: 'Cursiva' },
  { keys: [MOD, 'U'], label: 'Subrayado' },
  { keys: [MOD, 'Shift', 'H'], label: 'Resaltar texto' },
  { keys: [MOD, 'K'], label: 'Insertar o editar enlace' }
];
