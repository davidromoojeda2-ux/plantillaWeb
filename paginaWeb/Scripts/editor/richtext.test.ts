import { describe, expect, test, vi } from 'vitest';
import { plainText } from './richtext.ts';

describe('plainText', () => {
  test('separa los saltos y los bloques, y quita las etiquetas', () => {
    expect(plainText('contacto<br>Titular <b>uno</b></p>dos &amp; tres')).toBe('contacto Titular uno dos & tres');
  });

  test('no crea en la página el HTML que lee: un onerror se ejecutaría con la sesión de quien edita', () => {
    const create = vi.spyOn(document, 'createElement');
    expect(plainText('Hola <img src=x onerror="alert(1)"> mundo')).toBe('Hola mundo');
    expect(create).not.toHaveBeenCalled();
    create.mockRestore();
  });
});
