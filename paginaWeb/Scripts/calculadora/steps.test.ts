import { expect, test } from 'vitest';
import { advance, back, FIELD_STEPS, goTo, RESULT_STEP, START } from './steps.ts';

test('se avanza hasta el resultado y no más', () => {
  let progress = START;
  for (let i = 0; i < 9; i++) progress = advance(progress);
  expect(progress).toEqual({ current: RESULT_STEP, reached: RESULT_STEP });
});

test('volver conserva hasta dónde se ha llegado', () => {
  expect(back({ current: 3, reached: 4 })).toEqual({ current: 2, reached: 4 });
  expect(back(START)).toEqual(START);
});

test('solo se salta a pasos ya vistos', () => {
  expect(goTo({ current: 1, reached: 3 }, 3).current).toBe(3);
  expect(goTo({ current: 1, reached: 3 }, 4).current).toBe(1);
});

test('cada dato sabe en qué paso se pregunta', () => {
  expect(FIELD_STEPS.monthlyBill).toBe(2);
  expect(FIELD_STEPS.quote).toBe(RESULT_STEP);
});
