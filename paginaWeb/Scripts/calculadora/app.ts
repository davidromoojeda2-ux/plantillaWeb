import { type AnswerProblem, readAnswers } from './answers.ts';
import { createEstimator, type Fetcher, type Outcome } from './api.ts';
import type { EstimateRequest, EstimateResponse, Field } from './contract.ts';
import { findProvince, type Geolocator, locate, type Province } from './location.ts';
import { parseSpanishNumber } from './numbers.ts';
import { createReportDownloader } from './report.ts';
import { renderResult, spokenSummary } from './result.ts';
import { advance, back, FIELD_STEPS, goTo, type Progress, RESULT_STEP, START } from './steps.ts';

export interface CalculatorServices {
  fetcher?: Fetcher | undefined;
  geolocator?: Geolocator | undefined;
  copy?: ((text: string) => Promise<void>) | undefined;
  save?: ((file: Blob, name: string) => void) | undefined;
}

const DEBOUNCE_MS = 200;

/** Da vida a la página de Views/Calculadora/Index.cshtml. No guarda nada: las respuestas están en el formulario. */
export function startCalculator(root: HTMLElement, { fetcher, geolocator, copy, save }: CalculatorServices): void {
  const find = <T extends HTMLElement>(selector: string): T => {
    const element = root.querySelector<T>(selector);
    if (element === null) throw new Error(`Falta ${selector} en la página.`);
    return element;
  };

  const form = find<HTMLFormElement>('.calc-form');
  const panels = [...form.querySelectorAll<HTMLElement>('[data-panel]')];
  const nextButton = find('[data-next]');
  const backButton = find('[data-back]');
  const copyButton = find('[data-copy]');
  const reportButton = find('[data-report]');
  const copied = find('[data-copied]');
  const result = find('[data-result]');
  const summary = find('[data-summary]');
  const failure = find('[data-failure]');
  const bill = find<HTMLInputElement>('[name="monthlyBill"]');
  const billRange = find<HTMLInputElement>('#calc-bill-range');
  const province = find<HTMLSelectElement>('[name="locationId"]');
  const locateButton = find<HTMLButtonElement>('[data-locate]');
  const locationStatus = find('[data-location-status]');

  const estimate = createEstimator(form.dataset['endpoint'] ?? '', fetcher);
  const downloadReport = createReportDownloader(form.dataset['reportEndpoint'] ?? '', fetcher);
  let progress: Progress = START;
  let shown: { request: EstimateRequest; estimate: EstimateResponse } | null = null;
  let timer: ReturnType<typeof setTimeout> | undefined;

  form.addEventListener('submit', event => {
    event.preventDefault();
    if (progress.current === RESULT_STEP) void calculate();
    else tryMove(advance(progress), progress.current);
  });
  form.addEventListener('input', event => onAnswer(event.target as HTMLElement));
  form.addEventListener('change', () => refreshAnswers());
  backButton.addEventListener('click', () => move(back(progress)));
  find('[data-retry]').addEventListener('click', () => void calculate());
  for (const button of root.querySelectorAll<HTMLElement>('[data-go]'))
    button.addEventListener('click', () => {
      const target = goTo(progress, Number(button.dataset['go']));
      // Hacia delante se comprueba todo lo que queda atrás; para corregir se puede volver siempre.
      if (target.current > progress.current) tryMove(target, target.current - 1);
      else move(target);
    });

  if (copy) copyButton.addEventListener('click', () => void copySummary(copy));
  if (save) reportButton.addEventListener('click', () => void saveReport(save));
  if (geolocator) {
    locateButton.hidden = false;
    locateButton.addEventListener('click', () => void useLocation(geolocator));
  }
  refreshAnswers();

  // ─── Pasos ───────────────────────────────────────────────────────────────

  function tryMove(target: Progress, lastStepToCheck: number): void {
    const problem = readAnswers(new FormData(form)).problems
      .filter(p => FIELD_STEPS[p.field] <= lastStepToCheck)
      .sort((a, b) => FIELD_STEPS[a.field] - FIELD_STEPS[b.field])[0];
    if (problem) showProblem(problem);
    else move(target);
  }

  function move(target: Progress): void {
    clearTimeout(timer);
    progress = target;
    refreshSteps();
    // Inmediato: el desplazamiento suave del sitio se corta si la página cambia de alto a la vez.
    const title = panels[progress.current - 1]?.querySelector<HTMLElement>('.calc-panel__title');
    title?.focus({ preventScroll: true });
    title?.scrollIntoView({ block: 'start', behavior: 'instant' });
    if (progress.current === RESULT_STEP) void calculate();
  }

  function refreshSteps(): void {
    const { current, reached } = progress;
    for (const panel of panels) panel.hidden = Number(panel.dataset['panel']) !== current;
    for (const item of root.querySelectorAll<HTMLElement>('[data-step-item]')) {
      const step = Number(item.dataset['stepItem']);
      item.dataset['state'] = step === current ? 'current' : step < current ? 'done' : '';
      const button = item.querySelector('button')!;
      button.disabled = step > reached;
      if (step === current) button.setAttribute('aria-current', 'step');
      else button.removeAttribute('aria-current');
    }
    backButton.hidden = current === 1;
    nextButton.hidden = current === RESULT_STEP;
    nextButton.textContent = current === RESULT_STEP - 1 ? 'Ver mi estimación' : 'Siguiente';
    refreshResultButtons();
    refreshTrail();
  }

  function refreshResultButtons(): void {
    const ready = progress.current === RESULT_STEP && shown !== null;
    copyButton.hidden = !ready || !copy;
    reportButton.hidden = !ready || !save;
    copied.textContent = '';
  }

  // ─── Respuestas ──────────────────────────────────────────────────────────

  function onAnswer(target: HTMLElement): void {
    if (target === billRange) bill.value = billRange.value;
    if (target === bill) {
      const value = parseSpanishNumber(bill.value);
      if (value !== null) billRange.value = String(value);
    }
    if (target === province) locationStatus.textContent = '';
    const field = target.closest<HTMLElement>('[data-field]')?.dataset['field'];
    if (field) clearProblem(field as Field);

    refreshAnswers();
    if (progress.current === RESULT_STEP) {
      clearTimeout(timer);
      timer = setTimeout(() => void calculate({ typing: true }), DEBOUNCE_MS);
    }
  }

  function refreshAnswers(): void {
    const inKwh = checked('usage')?.value === 'kwh';
    fieldBox('monthlyBill').hidden = inKwh;
    fieldBox('annualKwh').hidden = !inKwh;
    fieldBox('orientation').hidden = checked('pitch')?.value === 'flat';

    const battery = (checked('battery')?.value ?? 'without') !== 'without';
    offer('batteryCost', battery);
    offer('batteryCapacityKwh', battery);
    const withAid = (fieldBox('meetsAidRequirements').dataset['aidProperties'] ?? '').split(' ');
    offer('meetsAidRequirements', withAid.includes(checked('property')?.value ?? ''));
    refreshTrail();
  }

  /** Un dato que no sirve para estas respuestas no se ve ni se envía. */
  function offer(field: Field, useful: boolean): void {
    const box = fieldBox(field);
    box.hidden = !useful;
    for (const control of box.querySelectorAll<HTMLInputElement>('input')) control.disabled = !useful;
  }

  function refreshTrail(): void {
    const label = (name: string) => checked(name)?.dataset['label'] ?? '';
    const usage = checked('usage')?.value === 'kwh'
      ? `${find<HTMLInputElement>('[name="annualKwh"]').value} kWh al año`
      : `${bill.value} € al mes`;
    const roof = checked('pitch')?.value === 'flat' ? label('pitch') : label('orientation');
    const values = [
      label('property'),
      `${usage} · ${label('pattern').toLowerCase()}`,
      `${province.options[province.selectedIndex]?.textContent ?? ''} · ${roof.toLowerCase()}`,
      label('battery')
    ];
    values.forEach((value, i) => {
      const item = find(`[data-trail-item="${i + 1}"]`);
      const answered = i + 1 < progress.reached;
      item.dataset['state'] = answered ? 'done' : '';
      item.querySelector('dd')!.textContent = answered ? value : 'Sin responder';
    });
  }

  function checked(name: string): HTMLInputElement | undefined {
    return [...form.querySelectorAll<HTMLInputElement>(`input[name="${name}"]`)].find(input => input.checked);
  }

  // ─── Errores de un dato ──────────────────────────────────────────────────

  function fieldBox(field: Field): HTMLElement {
    return find(`[data-field="${field}"]`);
  }

  /** Con `typing` no se mueve el foco: quien está escribiendo no debe perder su sitio. */
  function showProblem({ field, message }: AnswerProblem, { typing } = { typing: false }): void {
    const step = FIELD_STEPS[field];
    const elsewhere = step !== progress.current;
    if (elsewhere) {
      clearTimeout(timer);
      progress = { current: step, reached: Math.max(step, progress.reached) };
      refreshSteps();
    }
    const box = fieldBox(field);
    const details = box.closest('details');
    if (details) details.open = true;

    const error = box.querySelector<HTMLElement>('.calc-error')!;
    error.textContent = message;
    error.hidden = false;
    const control = box.querySelector<HTMLElement>(`[name="${field}"]`)!;
    control.setAttribute('aria-invalid', 'true');
    if (typing && !elsewhere) {
      summary.textContent = message;
      return;
    }
    control.focus({ preventScroll: true });
    box.scrollIntoView({ block: 'start', behavior: 'instant' });
  }

  function clearProblem(field: Field): void {
    const box = fieldBox(field);
    box.querySelector<HTMLElement>('.calc-error')!.hidden = true;
    box.querySelector('[aria-invalid]')?.removeAttribute('aria-invalid');
  }

  // ─── Cálculo ─────────────────────────────────────────────────────────────

  async function calculate(options = { typing: false }): Promise<void> {
    clearTimeout(timer);
    const { request, problems } = readAnswers(new FormData(form));
    if (problems[0]) {
      show(null);
      showProblem(problems[0], options);
      return;
    }

    failure.hidden = true;
    result.setAttribute('aria-busy', 'true');
    if (shown === null) result.textContent = 'Calculando…';

    const outcome = await estimate(request);
    if (outcome.kind === 'replaced') return;
    result.removeAttribute('aria-busy');
    // Si ya está cambiando una respuesta, no se le interrumpe: al volver se calcula otra vez.
    if (progress.current === RESULT_STEP) showOutcome(request, outcome, options);
  }

  function showOutcome(
    request: EstimateRequest, outcome: Exclude<Outcome, { kind: 'replaced' }>, options: { typing: boolean }
  ): void {
    show(outcome.kind === 'ok' ? { request, estimate: outcome.estimate } : null);
    if (outcome.kind === 'invalid') showProblem(outcome, options);
    if (outcome.kind === 'failed') {
      find('[data-failure-text]').textContent = outcome.message;
      failure.hidden = false;
    }
  }

  function show(next: typeof shown): void {
    shown = next;
    const estimate = next?.estimate;
    if (estimate) for (const field of Object.keys(FIELD_STEPS)) clearProblem(field as Field);
    result.replaceChildren(...(estimate ? [renderResult(estimate)] : []));
    summary.textContent = estimate ? spokenSummary(estimate) : '';
    refreshResultButtons();
  }

  async function copySummary(write: (text: string) => Promise<void>): Promise<void> {
    if (shown === null) return;
    try {
      await write(shown.estimate.summary);
      copied.textContent = 'Resumen copiado.';
    } catch {
      copied.textContent = 'No se ha podido copiar. Selecciona el texto y cópialo a mano.';
    }
  }

  /** Con `aria-disabled` el botón conserva el foco mientras se prepara el archivo. */
  async function saveReport(save: (file: Blob, name: string) => void): Promise<void> {
    if (shown === null || reportButton.hasAttribute('aria-disabled')) return;
    reportButton.setAttribute('aria-disabled', 'true');
    copied.textContent = 'Preparando el PDF…';

    const outcome = await downloadReport(shown.request);
    reportButton.removeAttribute('aria-disabled');
    if (outcome.kind === 'ok') save(outcome.file, outcome.name);
    copied.textContent = outcome.kind === 'ok' ? 'PDF descargado.' : outcome.message;
    if (outcome.kind === 'invalid') showProblem(outcome);
  }

  // ─── Ubicación ───────────────────────────────────────────────────────────

  /** La posición no sale de aquí: solo se usa para elegir una opción de la lista. */
  async function useLocation(source: Geolocator): Promise<void> {
    locateButton.disabled = true;
    locationStatus.textContent = 'Buscando tu provincia…';
    const point = await locate(source);
    locateButton.disabled = false;

    if (typeof point === 'string') {
      locationStatus.textContent = point === 'denied'
        ? 'No tenemos permiso para ver tu ubicación. Elige la provincia en la lista.'
        : 'No hemos podido saber dónde estás. Elige la provincia en la lista.';
      return;
    }

    const found = findProvince(point, readProvinces());
    if (found === null) {
      locationStatus.textContent = 'Parece que estás fuera de España. Elige en la lista la provincia de la instalación.';
      return;
    }
    province.value = found.id;
    clearProblem('locationId');
    refreshAnswers();
    locationStatus.textContent = `Hemos elegido ${found.name}. ¿Es correcto? Si no, cámbiala en la lista.`;
  }

  function readProvinces(): Province[] {
    return [...province.options].filter(option => option.value !== '').map(option => ({
      id: option.value,
      name: option.textContent ?? '',
      latitude: Number(option.dataset['latitude']),
      longitude: Number(option.dataset['longitude'])
    }));
  }
}
