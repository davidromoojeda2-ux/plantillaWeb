"""Verifica los prototipos del rediseño y regenera sus capturas.

Abre cada vista en visor.html con Playwright (sin servidor: sirve los archivos de esta carpeta),
comprueba que no haya errores de JavaScript ni desbordes horizontales en celular, recorre la
calculadora y el menú, y guarda capturas JPEG en capturas/.

Uso (desde cualquier carpeta):
    python docs/prototipos/rediseno-vistas/verificar.py            # verifica y regenera capturas
    python docs/prototipos/rediseno-vistas/verificar.py --sin-capturas

Requisitos: pip install playwright. Usa Microsoft Edge instalado; si no, el Chromium de Playwright
(python -m playwright install chromium).
"""
import mimetypes
import os
import sys

from playwright.sync_api import sync_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'capturas')
BASE = 'http://prototipos.localhost'
CAPTURAS = '--sin-capturas' not in sys.argv

ESCRITORIO = ['Main', 'Articulos', 'Editor', 'Portada', 'Categoria', 'Articulo', 'Calculadora']
CELULAR = ['MovilPortada', 'MovilCategoria', 'MovilArticulo', 'MovilCalculadora', 'MovilMenu']

DESBORDES_JS = """(w) => {
  const root = document.getElementById('root'), base = root.getBoundingClientRect().left, out = [];
  root.querySelectorAll('*').forEach(e => {
    const r = e.getBoundingClientRect();
    if (r.width === 0 || r.left - base < -100) return;  // ignora textos ocultos para lectores de pantalla
    let p = e.parentElement;
    while (p && p !== root) { const o = getComputedStyle(p).overflowX; if (o !== 'visible') return; p = p.parentElement; }
    if (r.right - base > w + 0.5) out.push(e.tagName + ' «' + (e.textContent || '').trim().slice(0, 30) + '»');
  });
  return out.slice(0, 5);
}"""

fallos = []


def comprobar(cond, msg):
    print(('  ok   ' if cond else '  FALLO ') + msg)
    if not cond:
        fallos.append(msg)


def servir(route):
    path = route.request.url.split(BASE, 1)[1].split('?', 1)[0].lstrip('/') or 'visor.html'
    full = os.path.normpath(os.path.join(HERE, path))
    if full.startswith(HERE) and os.path.isfile(full):
        with open(full, 'rb') as fh:
            route.fulfill(status=200, body=fh.read(),
                          headers={'content-type': mimetypes.guess_type(full)[0] or 'application/octet-stream'})
    else:
        route.fulfill(status=404, body='')


def lanzar(p):
    try:
        return p.chromium.launch(channel='msedge')
    except Exception:
        return p.chromium.launch()


with sync_playwright() as p:
    browser = lanzar(p)
    errores = []

    def pagina(ancho, alto, movil=False):
        pg = browser.new_page(viewport={'width': ancho, 'height': alto}, is_mobile=movil, has_touch=movil)
        pg.on('pageerror', lambda e: errores.append(str(e)))
        pg.route(BASE + '/**', servir)
        return pg

    def abrir(pg, vista):
        pg.goto(f'{BASE}/visor.html?f={vista}')
        pg.wait_for_function('window.__ready >= 1')
        pg.wait_for_timeout(700)

    def captura(pg, nombre):
        if CAPTURAS:
            pg.screenshot(path=os.path.join(OUT, nombre + '.jpg'), full_page=True, type='jpeg', quality=72)

    print('Escritorio (1440 px)')
    esc = pagina(1440, 1000)
    for v in ESCRITORIO:
        abrir(esc, v)
        alto = esc.evaluate('document.getElementById("root").scrollHeight')
        comprobar(alto > 600, f'{v}: se dibuja ({alto} px de alto)')
        captura(esc, 'escritorio-' + v)

    print('Celular (390 px)')
    cel = pagina(390, 844, movil=True)
    for v in CELULAR:
        abrir(cel, v)
        alto = cel.evaluate('document.getElementById("root").scrollHeight')
        desb = cel.evaluate(DESBORDES_JS, 390)
        comprobar(not desb, f'{v}: {alto} px de alto, sin desbordes horizontales {desb or ""}')
        captura(cel, 'celular-' + v)

    print('Interacciones')
    abrir(cel, 'MovilPortada')
    cel.get_by_role('button', name='Abrir menú').click()
    cel.get_by_role('button', name='Categorías').click()
    comprobar(cel.locator('#menu-movil a').count() == 10, 'menú: abre y despliega las 7 categorías')
    cel.get_by_role('button', name='Cerrar menú').click()
    comprobar(cel.locator('#menu-movil').count() == 0, 'menú: se cierra')

    abrir(cel, 'MovilArticulo')
    cel.locator('#toc').click()
    comprobar(cel.locator('.toc li').count() == 5, 'artículo: el índice se despliega con 5 secciones')

    abrir(esc, 'Calculadora')
    comprobar('481,55 €' in esc.locator('aside').inner_text(), 'calculadora: estimación inicial 481,55 € (supuestos de ejemplo)')
    for paso in range(4):
        esc.get_by_role('button', name='Ver mi estimación' if paso == 3 else 'Siguiente').click()
    res = esc.locator('dl.res').inner_text()
    comprobar('2,70 kWp' in res and '3.510,00 €' in res and '7,3 años' in res, 'calculadora: resultado por defecto 2,70 kWp, 3.510,00 €, 7,3 años')
    esc.locator('.sn').nth(3).click()
    comprobar('PASO 4 DE 4' in esc.locator('.q-meta').inner_text().upper(), 'calculadora: el flujo vuelve a un paso ya visto')
    esc.get_by_role('button', name='Ver mi estimación').click()
    esc.get_by_role('button', name='Empezar de nuevo').click()
    esc.locator('.sn').nth(3).click()
    comprobar('PASO 1 DE 4' in esc.locator('.q-meta').inner_text().upper(), 'calculadora: no deja saltar a un paso sin ver')

    abrir(cel, 'MovilCalculadora')
    cel.get_by_role('button', name='Piso').click()
    cel.get_by_role('button', name='Siguiente').click()
    cel.eval_on_selector('#bill', "e => { e.value = 150; e.dispatchEvent(new Event('input', { bubbles: true })) }")
    cel.get_by_role('button', name='De día').click()
    cel.get_by_role('button', name='Siguiente').click()
    cel.get_by_role('button', name='Norte Galicia').click()
    cel.get_by_role('button', name='Siguiente').click()
    cel.get_by_role('button', name='Ver resultado').click()
    res = cel.locator('dl.res').inner_text()
    comprobar('1,80 kWp' in res and '298,08 €' in res and '7,9 años' in res, 'calculadora móvil: piso, 150 €, de día, norte → 1,80 kWp, 298,08 €, 7,9 años')
    captura(cel, 'celular-MovilCalculadora-resultado')

    comprobar(not errores, f'sin errores de JavaScript {errores or ""}')
    browser.close()

print('\n' + ('Todo correcto.' if not fallos else f'{len(fallos)} fallos.'))
sys.exit(1 if fallos else 0)
