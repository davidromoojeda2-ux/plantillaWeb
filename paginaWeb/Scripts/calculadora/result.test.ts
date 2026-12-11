import { expect, test } from 'vitest';
import type { EstimateRequest, EstimateResponse } from './contract.ts';
import { balanceChart, monthsChart } from './charts.ts';
import sample from './estimate.sample.json';
import { renderResult, spokenSummary } from './result.ts';

// Estas dos líneas son la comprobación del contrato: las mira el compilador (pnpm run check:js).
sample.request satisfies EstimateRequest;
const ESTIMATE: EstimateResponse = sample.response;

const [without, withBattery] = ESTIMATE.proposals;

function render(estimate: EstimateResponse = ESTIMATE): HTMLElement {
  const root = document.createElement('div');
  root.append(renderResult(estimate));
  return root;
}

test('enseña las dos propuestas completas y sus avisos', () => {
  const proposals = [...render().querySelectorAll('.calc-proposal')];

  expect(proposals.map(p => p.querySelector('h3')!.textContent)).toEqual(['Sin batería', 'Con batería']);
  expect(proposals[0]!.textContent).toContain(without!.payback);
  expect(proposals[1]!.textContent).toContain(withBattery!.saving);
  for (const warning of withBattery!.warnings) expect(proposals[1]!.textContent).toContain(warning);
});

test('la ayuda va aparte y con su vigencia', () => {
  const aid = render().querySelector('.calc-aid')!;
  expect(aid.textContent).toContain(without!.aid!.name);
  expect(aid.textContent).toContain('Vigente hasta');
  expect(render().querySelector('.calc-figures')!.textContent).not.toContain(without!.aid!.name);

  const alone = { ...ESTIMATE, proposals: [{ ...without!, aid: null, warnings: [] }] };
  expect(render(alone).querySelector('.calc-aid, .calc-warnings')).toBeNull();
});

test('los supuestos dicen cuáles son del visitante, y el aviso y PVGIS van junto al resultado', () => {
  const root = render();
  expect(root.querySelector('.calc-table--assumptions')!.textContent).toContain('Dato tuyo');
  expect(root.textContent).toContain(ESTIMATE.disclaimer);
  expect(root.querySelector('a')!.textContent).toContain('PVGIS');
});

test('un texto del servidor nunca se interpreta como HTML', () => {
  expect(render({ ...ESTIMATE, intro: '<img src=x>' }).querySelector('img')).toBeNull();
});

test('el resumen hablado cabe en una frase por propuesta', () => {
  expect(spokenSummary(ESTIMATE)).toBe(
    `Sin batería: ahorro al año, ${without!.saving}; amortización, ${without!.payback}. ` +
    `Con batería: ahorro al año, ${withBattery!.saving}; amortización, ${withBattery!.payback}.`);
});

test('cada gráfico tiene nombre y una tabla con los mismos datos', () => {
  for (const [chart, rows] of [[monthsChart(without!.months), 12], [balanceChart(without!.years), 26]] as const) {
    const svg = chart.querySelector('svg')!;
    expect(svg.getAttribute('role')).toBe('img');
    expect(svg.getAttribute('aria-label')).toBeTruthy();
    expect(chart.querySelectorAll('tbody tr').length).toBe(rows);
    expect(chart.innerHTML).not.toContain('style=');
    expect(chart.innerHTML).not.toContain('NaN');
  }
});

test('las barras del saldo bajan de la línea del cero mientras no se recupera la inversión', () => {
  const chart = balanceChart(without!.years);
  const zero = Number(chart.querySelector('.calc-chart__axis')!.getAttribute('y1'));
  const bars = [...chart.querySelectorAll('rect')];

  expect(Number(bars[0]!.getAttribute('y'))).toBeCloseTo(zero);
  const last = bars.at(-1)!;
  expect(Number(last.getAttribute('y')) + Number(last.getAttribute('height'))).toBeCloseTo(zero);
  expect(chart.querySelectorAll('.calc-chart__mark').length).toBe(without!.years.filter(y => y.year > 0 && y.note).length);
});
