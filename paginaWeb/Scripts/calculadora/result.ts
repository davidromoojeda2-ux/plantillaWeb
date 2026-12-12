import { balanceChart, monthsChart, table } from './charts.ts';
import type { Aid, Assumption, EstimateResponse, Proposal, Quote, Sensitivity, SensitivityCase, SensitivityRow } from './contract.ts';
import { h } from './dom.ts';

/** Pinta la estimación tal como llega: no redondea ni calcula nada. */
export function renderResult(estimate: EstimateResponse): DocumentFragment {
  const fragment = document.createDocumentFragment();
  fragment.append(
    h('p', { class: 'calc-hint' }, estimate.intro),
    h('div', { class: `calc-proposals${estimate.proposals.length > 1 ? ' calc-proposals--two' : ''}` }, ...estimate.proposals.map(proposal)),
    h('p', { class: 'calc-note' }, estimate.disclaimer),
    h('details', { class: 'calc-details' },
      h('summary', {}, 'Supuestos de este cálculo'),
      table('Supuestos de este cálculo', ['Supuesto', 'Valor', 'Fuente'], estimate.assumptions.map(assumption), 'calc-table calc-table--assumptions')),
    h('p', { class: 'calc-hint calc-note' }, link(estimate.attributionUrl, estimate.attribution))
  );
  return fragment;
}

/** Lo que anuncia el lector de pantalla al llegar un resultado. */
export function spokenSummary(estimate: EstimateResponse): string {
  return estimate.proposals.map(p => `${p.title}: ahorro al año, ${p.saving}; amortización, ${p.payback}.`).join(' ');
}

// Las cuatro cifras y la explicación de la amortización repiten Views/Calculadora/_Proposal.cshtml.
function proposal(data: Proposal): HTMLElement {
  return h('section', { class: 'calc-proposal', 'aria-label': data.title },
    h('h3', { class: 'calc-proposal__title' }, data.title),
    h('dl', { class: 'calc-figures' },
      figure('Ahorro al año', data.saving, data.savingNote),
      figure('Amortización', data.payback, data.paybackNote),
      figure('Inversión', data.investment, data.investmentNote),
      figure('Instalación', data.size, data.panels)),
    data.paybackDelay ? h('p', { class: 'calc-delay' }, data.paybackDelay) : null,
    data.quote ? quote(data.quote) : null,
    data.warnings.length > 0 ? h('ul', { class: 'calc-warnings', role: 'list' }, ...data.warnings.map(text => h('li', {}, text))) : null,
    data.batteryBreakEven ? h('p', { class: 'calc-break-even' }, data.batteryBreakEven) : null,
    data.aid ? aid(data.aid) : null,
    h('p', { class: 'calc-coverage' }, `${data.coverage}.`),
    data.sensitivity ? sensitivity(data.sensitivity, data.title) : null,
    monthsChart(data.months),
    balanceChart(data.years));
}

const quote = (data: Quote) =>
  h('div', { class: 'calc-quote' },
    h('p', {}, data.price, ' ', data.reference),
    h('p', { class: 'calc-quote__verdict' }, data.verdict));

function sensitivity(data: Sensitivity, title: string): HTMLElement {
  const cell = (c: SensitivityCase) =>
    h('span', {}, c.value, h('small', {}, c.payback), h('small', {}, `${c.benefit} a 25 años`));
  const name = (row: SensitivityRow) => h('span', {}, row.name, h('small', {}, `Ahora: ${row.value}`));
  return h('div', { class: 'calc-sensitivity' },
    h('p', { class: 'calc-sensitivity__headline' }, data.headline),
    h('details', { class: 'calc-details' },
      h('summary', {}, 'Qué pesa más en el resultado'),
      h('p', { class: 'calc-hint' }, data.explanation),
      table(
        `Qué pesa más: ${title.toLowerCase()}`,
        ['Dato', 'Si empeora un 20 %', 'Si mejora un 20 %'],
        data.rows.map(row => [name(row), cell(row.worse), cell(row.better)]),
        'calc-table calc-table--sensitivity')));
}

const figure = (name: string, value: string, note: string) =>
  h('div', {}, h('dt', {}, name), h('dd', {}, value, h('small', {}, note)));

const aid = (data: Aid) =>
  h('div', { class: 'calc-aid' },
    h('h4', { class: 'calc-aid__title' }, `Ayuda posible: ${data.amount}`),
    h('p', {}, `${data.name}. ${data.payback} ${data.validity}`));

const assumption = ({ label, value, source, sourceUrl }: Assumption) =>
  [label, value, sourceUrl ? link(sourceUrl, source) : source];

const link = (href: string, text: string) => h('a', { href, target: '_blank', rel: 'noopener noreferrer' }, text);
