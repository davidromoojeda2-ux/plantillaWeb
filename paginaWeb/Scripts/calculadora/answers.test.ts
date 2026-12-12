import { describe, expect, test } from 'vitest';
import { readAnswers } from './answers.ts';

const BASE = {
  property: 'house', usage: 'bill', monthlyBill: '80', annualKwh: '', pattern: 'spread', locationId: 'madrid',
  pitch: 'normal', orientation: 'south', battery: 'without', energyPrice: '', panels: '', quote: ''
};

function read(changes: Partial<Record<string, string>> = {}) {
  const data = new FormData();
  for (const [name, value] of Object.entries({ ...BASE, ...changes })) data.append(name, value ?? '');
  return readAnswers(data);
}

describe('readAnswers', () => {
  test('envía solo lo que se ha contestado', () => {
    expect(read()).toEqual({
      problems: [],
      request: {
        property: 'house', monthlyBill: 80, pattern: 'spread', locationId: 'madrid', pitch: 'normal',
        orientation: 'south', battery: 'without', meetsAidRequirements: false
      }
    });
  });

  test('usa el dato de consumo elegido y olvida el otro', () => {
    const { request } = read({ usage: 'kwh', annualKwh: '3.500' });
    expect(request.annualKwh).toBe(3500);
    expect(request).not.toHaveProperty('monthlyBill');
  });

  test('una cubierta plana no tiene orientación', () => {
    expect(read({ pitch: 'flat' }).request).not.toHaveProperty('orientation');
  });

  test('entiende los decimales con coma y la casilla de las ayudas', () => {
    const { request } = read({ energyPrice: '0,18', meetsAidRequirements: 'on' });
    expect(request).toMatchObject({ energyPrice: 0.18, meetsAidRequirements: true });
  });

  test.each([
    [{ monthlyBill: '' }, 'monthlyBill'],
    [{ monthlyBill: 'mucho' }, 'monthlyBill'],
    [{ usage: 'kwh' }, 'annualKwh'],
    [{ locationId: '' }, 'locationId'],
    [{ energyPrice: 'x' }, 'energyPrice'],
    [{ panels: '4,5' }, 'panels']
  ])('señala el campo que no entiende: %o', (changes, field) => {
    expect(read(changes).problems.map(p => p.field)).toEqual([field]);
  });
});
