"""Mide los espacios de anuncio, el CLS y el LCP de una página, para comparar antes y después de un cambio de diseño.

Uso (con Python 3.12 y Playwright):
    python tools/publicidad/prueba_anuncios.py medir https://pruebas.ejemplo.com/articulos/x --salida antes.json
    python tools/publicidad/prueba_anuncios.py comparar antes.json despues.json

Nunca hace clic. Solo deja que la página pida anuncios si todas sus unidades están en modo de prueba
(data-adtest="on"): cargar anuncios de verdad con un programa genera impresiones artificiales, que AdSense prohíbe.
No hay opción para saltárselo.

Código de salida: 0 bien, 1 si la comparación encuentra un empeoramiento, 2 si no se pudo medir o comparar.
"""

from __future__ import annotations

import argparse
import json
import re
import sys
from datetime import datetime, timezone
from html.parser import HTMLParser
from pathlib import Path
from statistics import median
from urllib.parse import urlsplit

PASADAS = 3
DISPOSITIVOS = {
    "movil": {"viewport": {"width": 390, "height": 844}, "is_mobile": True, "has_touch": True, "device_scale_factor": 3},
    "escritorio": {"viewport": {"width": 1366, "height": 768}},
}

DOMINIOS_ANUNCIOS = (
    "googlesyndication.com", "doubleclick.net", "googleadservices.com", "googletagservices.com", "2mdn.net",
    "adtrafficquality.google", "fundingchoicesmessages.google.com",
)
# Se cortan siempre: las visitas de esta herramienta no son visitas.
DOMINIOS_ANALITICA = ("google-analytics.com", "analytics.google.com")
RE_ANUNCIOS_GOOGLE = re.compile(r"^(www\.|adservice\.)?google\.[a-z.]+$")

# ad-slots.js quita los huecos si AdSense no carga. Este sustituto local los conserva sin pedir nada a Google.
SUSTITUTO_ADSENSE = "window.adsbygoogle = window.adsbygoogle || []; window.adsbygoogle.loaded = true;"

OBSERVADOR = """
(() => {
  const m = (window.__medicion = { cls: 0, lcp: null });
  let ventana = 0, inicio = 0, ultimo = 0;
  new PerformanceObserver(lista => {
    for (const e of lista.getEntries()) {
      if (e.hadRecentInput) continue;
      if (ventana && e.startTime - ultimo < 1000 && e.startTime - inicio < 5000) ventana += e.value;
      else { ventana = e.value; inicio = e.startTime; }
      ultimo = e.startTime;
      m.cls = Math.max(m.cls, ventana);
    }
  }).observe({ type: 'layout-shift', buffered: true });
  new PerformanceObserver(lista => {
    for (const e of lista.getEntries()) m.lcp = e.startTime;
  }).observe({ type: 'largest-contentful-paint', buffered: true });
})();
"""

# Un hueco cuenta si se ve o si Google lo dejó sin llenar (el CSS lo oculta después). Llenar es cosa de «llenos».
CONTAR = """
() => {
  const visible = e => e.getClientRects().length > 0 && e.getBoundingClientRect().height > 0;
  const unidades = [...document.querySelectorAll('.ad-slot__unit')];
  const muestras = [...document.querySelectorAll('.ad-slot__box--sample')].filter(visible).length;
  const sinLlenar = e => e.dataset.adStatus === 'unfilled';
  const pedido = e => e.classList.contains('adsbygoogle');
  return {
    espacios: muestras + unidades.filter(e => sinLlenar(e) || visible(e.closest('.ad-slot') ?? e) && pedido(e)).length,
    llenos: unidades.filter(e => visible(e) && (e.dataset.adStatus === 'filled'
      || !sinLlenar(e) && [...e.querySelectorAll('iframe')].some(visible))).length,
  };
}
"""


class ErrorDePrueba(Exception):
    """No se pudo medir o comparar."""


class _Unidades(HTMLParser):
    def __init__(self) -> None:
        super().__init__()
        self.unidades: list[bool] = []

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        datos = dict(attrs)
        clases = (datos.get("class") or "").split()
        if "data-ad-slot" in datos or "adsbygoogle" in clases or "ad-slot__unit" in clases:
            self.unidades.append((datos.get("data-adtest") or "").strip().lower() == "on")


def en_modo_de_prueba(html: str) -> bool:
    """Hay unidades y todas están en modo de prueba."""
    lector = _Unidades()
    lector.feed(html)
    return bool(lector.unidades) and all(lector.unidades)


def _es_de(host: str, dominios: tuple[str, ...]) -> bool:
    return any(host == d or host.endswith("." + d) for d in dominios)


def es_anuncio(url: str) -> bool:
    partes = urlsplit(url)
    host = (partes.hostname or "").lower()
    if _es_de(host, DOMINIOS_ANUNCIOS):
        return True
    return bool(RE_ANUNCIOS_GOOGLE.match(host)) and (
        host.startswith("adservice.") or partes.path.startswith(("/ads", "/pagead", "/adsense", "/ccm", "/rmkt")))


def es_analitica(url: str) -> bool:
    return _es_de((urlsplit(url).hostname or "").lower(), DOMINIOS_ANALITICA)


def resumir(pasadas: list[dict]) -> dict:
    def mediana(clave: str) -> float | None:
        valores = [p[clave] for p in pasadas if p[clave] is not None]
        return median(valores) if len(valores) == len(pasadas) else None

    return {clave: mediana(clave) for clave in ("espacios", "llenos", "cls", "lcp_ms")} | {"pasadas": pasadas}


def _pasada(navegador, url: str, opciones: dict) -> tuple[dict, bool]:
    contexto = navegador.new_context(**opciones, locale="es-ES", service_workers="block")
    try:
        contexto.add_init_script(OBSERVADOR)
        pagina = contexto.new_page()
        estado = {"anuncios": False, "error": None}

        def filtrar(ruta) -> None:
            peticion = ruta.request
            if peticion.is_navigation_request() and peticion.frame == pagina.main_frame:
                # Se decide con el mismo HTML que recibe el navegador, antes de que pida nada más.
                try:
                    respuesta = ruta.fetch(max_redirects=0)
                    if not respuesta.ok:
                        estado["error"] = f"responde {respuesta.status}; usa la dirección final de una página que exista"
                        ruta.abort()
                        return
                    estado["anuncios"] = en_modo_de_prueba(respuesta.text())
                    ruta.fulfill(response=respuesta)
                except Exception as error:  # noqa: BLE001 - se cuenta como fallo de la medición
                    estado["error"] = estado["error"] or str(error).splitlines()[0]
                    ruta.abort()
            elif es_analitica(peticion.url):
                ruta.abort()
            elif es_anuncio(peticion.url) and not estado["anuncios"]:
                if urlsplit(peticion.url).path.endswith("/adsbygoogle.js"):
                    ruta.fulfill(status=200, content_type="text/javascript", body=SUSTITUTO_ADSENSE,
                                 headers={"Access-Control-Allow-Origin": "*"})
                else:
                    ruta.abort()
            else:
                ruta.continue_()

        contexto.route("**/*", filtrar)
        try:
            pagina.goto(url, wait_until="load", timeout=60_000)
        except Exception as error:
            raise ErrorDePrueba(f"No se pudo cargar {url}: {estado['error'] or str(error).splitlines()[0]}") from error

        pagina.wait_for_timeout(1500)
        # Antes de bajar: al desplazarse, el navegador deja de buscar el elemento más grande.
        lcp = pagina.evaluate("() => window.__medicion.lcp")
        for _ in range(200):
            abajo = pagina.evaluate(
                "() => { scrollBy(0, innerHeight / 2); return scrollY + innerHeight >= document.documentElement.scrollHeight - 2; }")
            pagina.wait_for_timeout(250)
            if abajo:
                break
        pagina.wait_for_timeout(3000 if estado["anuncios"] else 500)

        # Con unidades pero sin AdSense, ad-slots.js quita los huecos: saldrían cero y parecería que todo sigue igual.
        if estado["anuncios"] and not pagina.evaluate("() => Boolean(window.adsbygoogle?.loaded)"):
            raise ErrorDePrueba("AdSense no cargó en la página. Revisa la conexión y repite la medición.")

        cuenta = pagina.evaluate(CONTAR)
        cls = pagina.evaluate("() => window.__medicion.cls")
        return {
            "espacios": cuenta["espacios"],
            "llenos": cuenta["llenos"] if estado["anuncios"] else None,
            "cls": round(cls, 4),
            "lcp_ms": None if lcp is None else round(lcp),
        }, estado["anuncios"]
    finally:
        contexto.unroute_all(behavior="ignoreErrors")
        contexto.close()


def medir(url: str) -> dict:
    if urlsplit(url).scheme not in ("http", "https"):
        raise ErrorDePrueba("La dirección debe empezar por http:// o https://.")
    try:
        from playwright.sync_api import sync_playwright
    except ImportError as error:
        raise ErrorDePrueba("Falta Playwright: pip install playwright y python -m playwright install chromium.") from error

    con_anuncios: set[bool] = set()
    dispositivos = {}
    with sync_playwright() as playwright:
        navegador = playwright.chromium.launch()
        try:
            for nombre, opciones in DISPOSITIVOS.items():
                pasadas = []
                for _ in range(PASADAS):
                    pasada, anuncios = _pasada(navegador, url, opciones)
                    pasadas.append(pasada)
                    con_anuncios.add(anuncios)
                dispositivos[nombre] = resumir(pasadas)
        finally:
            navegador.close()

    if len(con_anuncios) != 1:
        raise ErrorDePrueba("La página cambió de modo de prueba durante la medición. Repítela.")
    return {
        "url": url,
        "fecha": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "anuncios": con_anuncios.pop(),
        "dispositivos": dispositivos,
    }


def comparar(antes: dict, despues: dict) -> list[str]:
    """Los empeoramientos. Lista vacía si no hay ninguno."""
    if antes["anuncios"] != despues["anuncios"]:
        raise ErrorDePrueba("Solo una de las dos mediciones pidió anuncios: no se pueden comparar. "
                            "Repite las dos en el mismo entorno.")
    problemas = []
    for nombre in DISPOSITIVOS:
        a, d = antes["dispositivos"][nombre], despues["dispositivos"][nombre]
        for clave, texto in (("espacios", "espacios de anuncio"), ("llenos", "espacios llenos")):
            if a[clave] is not None and d[clave] is not None and d[clave] < a[clave]:
                problemas.append(f"{nombre}: {texto}, de {a[clave]:g} a {d[clave]:g}.")
        if round(d["cls"] - a["cls"], 4) > 0.01 or a["cls"] <= 0.1 < d["cls"]:
            problemas.append(f"{nombre}: la página se mueve más (CLS, de {a['cls']:g} a {d['cls']:g}).")
        if a["lcp_ms"] is not None:
            if d["lcp_ms"] is None:
                problemas.append(f"{nombre}: la segunda medición no tiene LCP.")
            elif d["lcp_ms"] - a["lcp_ms"] > max(200, a["lcp_ms"] * 0.1):
                problemas.append(f"{nombre}: el contenido principal tarda más (LCP, de {a['lcp_ms']:g} a {d['lcp_ms']:g} ms).")
    return problemas


def _tabla(medicion: dict) -> str:
    lineas = [medicion["url"]]
    for nombre, datos in medicion["dispositivos"].items():
        llenos = "no medidos" if datos["llenos"] is None else f"{datos['llenos']:g}"
        lcp = "sin dato" if datos["lcp_ms"] is None else f"{datos['lcp_ms']:g} ms"
        lineas.append(f"  {nombre}: {datos['espacios']:g} espacios, llenos {llenos}, CLS {datos['cls']:g}, LCP {lcp}")
    if not medicion["anuncios"]:
        lineas.append("  Sin pedir anuncios: la página no tiene unidades o no están todas en modo de prueba.")
    return "\n".join(lineas)


def _leer(ruta: Path) -> dict:
    try:
        medicion = json.loads(ruta.read_text(encoding="utf-8"))
        medicion["url"], medicion["anuncios"]
        for nombre in DISPOSITIVOS:
            for clave in ("espacios", "llenos", "cls", "lcp_ms"):
                medicion["dispositivos"][nombre][clave]
        return medicion
    except (OSError, ValueError, KeyError, TypeError) as error:
        raise ErrorDePrueba(f"{ruta} no es una medición válida ({type(error).__name__}).") from error


def main(argumentos: list[str] | None = None) -> int:
    lector = argparse.ArgumentParser(description="Prueba de anuncios antes y después de un cambio de diseño.")
    ordenes = lector.add_subparsers(dest="orden", required=True)
    orden_medir = ordenes.add_parser("medir", help="mide una página y guarda el resultado")
    orden_medir.add_argument("url")
    orden_medir.add_argument("--salida", type=Path, required=True)
    orden_comparar = ordenes.add_parser("comparar", help="compara dos mediciones")
    orden_comparar.add_argument("antes", type=Path)
    orden_comparar.add_argument("despues", type=Path)
    opciones = lector.parse_args(argumentos)

    try:
        if opciones.orden == "medir":
            medicion = medir(opciones.url)
            opciones.salida.write_text(json.dumps(medicion, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            print(_tabla(medicion))
            return 0

        antes, despues = _leer(opciones.antes), _leer(opciones.despues)
        problemas = comparar(antes, despues)
        print("Antes:", _tabla(antes), "Después:", _tabla(despues), sep="\n")
        print("\n".join(["Ha empeorado:", *(f"  - {p}" for p in problemas)]) if problemas else "Sin empeoramientos.")
        return 1 if problemas else 0
    except ErrorDePrueba as error:
        print(f"Error: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    for salida in (sys.stdout, sys.stderr):
        salida.reconfigure(encoding="utf-8")
    sys.exit(main())
