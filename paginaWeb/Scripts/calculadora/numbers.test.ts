import { describe, expect, test } from 'vitest';
import { parseSpanishNumber } from './numbers.ts';

describe('lee números en formato español', () => {
  test.each([
    ['0,18', 0.18],
    ['0.18', 0.18],
    ['80', 80],
    [' 80 € ', 80],
    ['1.234,56', 1234.56],
    ['1234,56', 1234.56],
    ['12.345.678', 12345678],
    ['4,6', 4.6],
    ['4.6', 4.6]
  ])('«%s» es %d', (text, expected) => {
    expect(parseSpanishNumber(text)).toBe(expected);
  });

  test('un punto seguido de tres cifras separa los miles', () => {
    expect(parseSpanishNumber('3.500')).toBe(3500);
  });

  test('un punto tras un cero inicial es decimal aunque le sigan tres cifras', () => {
    expect(parseSpanishNumber('0.185')).toBe(0.185);
  });
});

describe('rechaza lo que no entiende', () => {
  test.each(['', '   ', '€', 'abc', '80 euros', '€80', '8€0', '1.2.3', '1,2,3', '1,234.56', '1.23,4', '12.34.567', ',5', '5,', '1e3', '-5'])(
    '«%s» no es un número válido',
    (text) => {
      expect(parseSpanishNumber(text)).toBeNull();
    }
  );
});
