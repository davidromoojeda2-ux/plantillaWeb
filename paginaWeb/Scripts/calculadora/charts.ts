import type { Month, Year } from './contract.ts';
import { h, svg } from './dom.ts';

const WIDTH = 480;
const HEIGHT = 190;
const TOP = 10;
const BOTTOM = HEIGHT - 22; // deja sitio a los nombres del eje

/** Producción y consumo de cada mes, en barras emparejadas. */
export function monthsChart(months: Month[]): HTMLElement {
  const top = Math.max(1, ...months.flatMap(m => [m.production, m.consumption]));
  const slot = WIDTH / months.length;
  const bar = slot * 0.36;
  const height = (value: number) => (value / top) * (BOTTOM - TOP);

  const drawing = svg('svg', { viewBox: `0 0 ${WIDTH} ${HEIGHT}`, role: 'img', 'aria-label': 'Gráfico de barras: producción y consumo de cada mes. Los datos están en la tabla siguiente.' });
  months.forEach((month, i) => {
    const x = i * slot + slot * 0.12;
    drawing.append(
      svg('rect', { class: 'calc-bar--production', x, y: BOTTOM - height(month.production), width: bar, height: height(month.production) }),
      svg('rect', { class: 'calc-bar--consumption', x: x + bar + 1, y: BOTTOM - height(month.consumption), width: bar, height: height(month.consumption) }),
      label(i * slot + slot / 2, month.name.slice(0, 3))
    );
  });
  drawing.append(axis(BOTTOM));

  return figure(
    'Producción y consumo por mes',
    drawing,
    h('p', { class: 'calc-chart__legend' }, h('span', {}, 'Producción'), h('span', { class: 'is-consumption' }, 'Consumo')),
    ['Mes', 'Producción', 'Consumo'],
    months.map(m => [m.name, m.productionText, m.consumptionText])
  );
}

/** Dinero ganado o por recuperar cada año. Un punto señala los cambios de equipo. */
export function balanceChart(years: Year[]): HTMLElement {
  const highest = Math.max(0, ...years.map(y => y.balance));
  const lowest = Math.min(0, ...years.map(y => y.balance));
  const scale = (BOTTOM - TOP) / (highest - lowest || 1);
  const zero = TOP + highest * scale;
  const slot = WIDTH / years.length;

  const drawing = svg('svg', { viewBox: `0 0 ${WIDTH} ${HEIGHT}`, role: 'img', 'aria-label': 'Gráfico de barras: saldo acumulado de cada año durante 25 años, caso central. Los datos están en la tabla siguiente.' });
  years.forEach(({ year, balance, note }, i) => {
    const size = Math.abs(balance) * scale;
    const x = i * slot + slot * 0.15;
    drawing.append(svg('rect', {
      class: balance < 0 ? 'calc-bar--negative' : 'calc-bar--positive',
      x, y: balance < 0 ? zero : zero - size, width: slot * 0.7, height: size
    }));
    if (year > 0 && note !== null)
      drawing.append(svg('circle', { class: 'calc-chart__mark', cx: i * slot + slot / 2, cy: zero, r: 5 }));
    if (year % 5 === 0) drawing.append(label(i * slot + slot / 2, String(year)));
  });
  drawing.append(axis(zero));

  const changes = years.filter(y => y.year > 0 && y.note !== null).map(y => `Año ${y.year}: ${y.note!.toLowerCase()}`);
  return figure(
    'Saldo acumulado en 25 años, caso central',
    drawing,
    changes.length > 0 ? h('p', { class: 'calc-chart__legend' }, h('span', {}, `${changes.join('. ')}.`)) : null,
    ['Año', 'Saldo', 'Qué pasa'],
    years.map(y => [String(y.year), y.balanceText, y.note ?? ''])
  );
}

const axis = (y: number) => svg('line', { class: 'calc-chart__axis', x1: 0, x2: WIDTH, y1: y, y2: y });
const label = (x: number, text: string) =>
  svg('text', { class: 'calc-chart__label', x, y: HEIGHT - 6, 'text-anchor': 'middle' }, text);

function figure(title: string, drawing: SVGElement, legend: HTMLElement | null, head: string[], rows: string[][]): HTMLElement {
  return h('div', { class: 'calc-chart' },
    h('h4', { class: 'calc-chart__title' }, title),
    drawing,
    legend,
    h('details', { class: 'calc-details' }, h('summary', {}, 'Ver los datos en una tabla'), table(title, head, rows)));
}

export function table(name: string, head: string[], rows: (Node | string)[][], className = 'calc-table'): HTMLElement {
  return h('div', { class: className, role: 'region', 'aria-label': name, tabindex: 0 },
    h('table', {},
      h('thead', {}, h('tr', {}, ...head.map(text => h('th', { scope: 'col' }, text)))),
      h('tbody', {}, ...rows.map(([first, ...rest]) =>
        h('tr', {}, h('th', { scope: 'row' }, first), ...rest.map(cell => h('td', {}, cell)))))));
}
