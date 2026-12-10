"""Genera Infrastructure/Solar/Data/produccion-solar.json con datos de PVGIS 5.3.

Solo biblioteca estándar (en Windows, además, el paquete `tzdata`). Uso y condiciones: README.md.

    python tools/solar/generar_produccion.py                  # todas las localidades
    python tools/solar/generar_produccion.py madrid las-palmas --salida prueba.json
"""

import argparse
import json
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from collections import defaultdict
from concurrent.futures import ThreadPoolExecutor
from datetime import date, datetime, timezone
from pathlib import Path
from zoneinfo import ZoneInfo

API = "https://re.jrc.ec.europa.eu/api/v5_3"
PERDIDAS = 14
DESCARGAS_A_LA_VEZ = 4  # muy por debajo del límite de PVGIS: 30 peticiones por segundo
PRIMER_ANO, ULTIMO_ANO = 2019, 2023
DIAS_DEL_MES = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
RAIZ = Path(__file__).resolve().parents[2]
CACHE = Path(__file__).resolve().parent / ".cache"
SALIDA = RAIZ / "Infrastructure" / "Solar" / "Data" / "produccion-solar.json"

# Acimut de PVGIS: 0 sur, -90 este, 90 oeste.
ORIENTACIONES = {"sur": 0, "sureste": -45, "suroeste": 45, "este": -90, "oeste": 90}
SUPERFICIES = {"plana": (10, 0)} | {
    f"{nombre}-{inclinacion}": (inclinacion, acimut)
    for inclinacion in (30, 45)
    for nombre, acimut in ORIENTACIONES.items()
}

# id, provincia, localidad, latitud, longitud
LOCALIDADES = [
    ("a-coruna", "A Coruña", "A Coruña", 43.362, -8.412),
    ("alava", "Álava", "Vitoria-Gasteiz", 42.847, -2.673),
    ("albacete", "Albacete", "Albacete", 38.994, -1.858),
    ("alicante", "Alicante", "Alicante", 38.346, -0.491),
    ("almeria", "Almería", "Almería", 36.840, -2.468),
    ("asturias", "Asturias", "Oviedo", 43.362, -5.845),
    ("avila", "Ávila", "Ávila", 40.656, -4.700),
    ("badajoz", "Badajoz", "Badajoz", 38.879, -6.970),
    ("barcelona", "Barcelona", "Barcelona", 41.388, 2.170),
    ("bizkaia", "Bizkaia", "Bilbao", 43.263, -2.935),
    ("burgos", "Burgos", "Burgos", 42.344, -3.697),
    ("caceres", "Cáceres", "Cáceres", 39.476, -6.372),
    ("cadiz", "Cádiz", "Cádiz", 36.527, -6.289),
    ("cantabria", "Cantabria", "Santander", 43.462, -3.810),
    ("castellon", "Castellón", "Castellón de la Plana", 39.986, -0.037),
    ("ceuta", "Ceuta", "Ceuta", 35.889, -5.316),
    ("ciudad-real", "Ciudad Real", "Ciudad Real", 38.986, -3.927),
    ("cordoba", "Córdoba", "Córdoba", 37.888, -4.779),
    ("cuenca", "Cuenca", "Cuenca", 40.070, -2.137),
    ("gipuzkoa", "Gipuzkoa", "Donostia-San Sebastián", 43.318, -1.981),
    ("girona", "Girona", "Girona", 41.979, 2.821),
    ("granada", "Granada", "Granada", 37.177, -3.599),
    ("guadalajara", "Guadalajara", "Guadalajara", 40.633, -3.167),
    ("huelva", "Huelva", "Huelva", 37.261, -6.945),
    ("huesca", "Huesca", "Huesca", 42.136, -0.409),
    ("illes-balears", "Illes Balears", "Palma", 39.570, 2.650),
    ("jaen", "Jaén", "Jaén", 37.780, -3.785),
    ("la-rioja", "La Rioja", "Logroño", 42.466, -2.450),
    ("las-palmas", "Las Palmas", "Las Palmas de Gran Canaria", 28.124, -15.430),
    ("leon", "León", "León", 42.599, -5.567),
    ("lleida", "Lleida", "Lleida", 41.618, 0.620),
    ("lugo", "Lugo", "Lugo", 43.010, -7.556),
    ("madrid", "Madrid", "Madrid", 40.4168, -3.7038),
    ("malaga", "Málaga", "Málaga", 36.721, -4.421),
    ("melilla", "Melilla", "Melilla", 35.292, -2.938),
    ("murcia", "Murcia", "Murcia", 37.992, -1.131),
    ("navarra", "Navarra", "Pamplona", 42.813, -1.646),
    ("ourense", "Ourense", "Ourense", 42.336, -7.864),
    ("palencia", "Palencia", "Palencia", 42.010, -4.532),
    ("pontevedra", "Pontevedra", "Pontevedra", 42.431, -8.644),
    ("salamanca", "Salamanca", "Salamanca", 40.965, -5.664),
    ("santa-cruz-de-tenerife", "Santa Cruz de Tenerife", "Santa Cruz de Tenerife", 28.464, -16.262),
    ("segovia", "Segovia", "Segovia", 40.943, -4.109),
    ("sevilla", "Sevilla", "Sevilla", 37.389, -5.984),
    ("soria", "Soria", "Soria", 41.764, -2.465),
    ("tarragona", "Tarragona", "Tarragona", 41.119, 1.245),
    ("teruel", "Teruel", "Teruel", 40.346, -1.106),
    ("toledo", "Toledo", "Toledo", 39.863, -4.027),
    ("valencia", "Valencia", "València", 39.470, -0.376),
    ("valladolid", "Valladolid", "Valladolid", 41.652, -4.724),
    ("zamora", "Zamora", "Zamora", 41.503, -5.744),
    ("zaragoza", "Zaragoza", "Zaragoza", 41.649, -0.889),
]


def pedir(herramienta, **parametros):
    """GET a PVGIS, con espera creciente ante 429, 5xx y cortes de red."""
    url = f"{API}/{herramienta}?{urllib.parse.urlencode(parametros | {'outputformat': 'json'})}"
    peticion = urllib.request.Request(url, headers={"User-Agent": "generador-datos-solares/1.0"})
    for intento in range(6):
        try:
            with urllib.request.urlopen(peticion, timeout=120) as respuesta:
                return json.load(respuesta)
        except urllib.error.HTTPError as error:
            if error.code != 429 and error.code < 500:
                raise
            motivo = f"HTTP {error.code}"
        except (urllib.error.URLError, TimeoutError, ConnectionError, json.JSONDecodeError) as error:
            motivo = str(error)
        espera = 5 * 2**intento
        print(f"    {motivo}; reintento en {espera} s", flush=True)
        time.sleep(espera)
    raise RuntimeError(f"PVGIS no responde: {url}")


def dias_por_mes(horas, zona):
    """Producción horaria (Wh por kWp) de cada día local, agrupada por mes."""
    dias = defaultdict(lambda: [0.0] * 24)
    for hora in horas:
        local = (
            datetime.strptime(hora["time"], "%Y%m%d:%H%M").replace(tzinfo=timezone.utc).astimezone(zona)
        )
        dias[local.date()][local.hour] += hora["P"]
    meses = [[] for _ in range(12)]
    for dia, produccion in dias.items():
        if PRIMER_ANO <= dia.year <= ULTIMO_ANO:
            meses[dia.month - 1].append(produccion)
    return meses


def dias_tipo(meses, totales_mensuales):
    """Tres días tipo por mes (tercios nublado, medio y soleado), escalados al total de PVcalc."""
    resultado = []
    for mes, (dias, total) in enumerate(zip(meses, totales_mensuales, strict=True)):
        dias = sorted(dias, key=sum)
        n = len(dias)
        grupos = [dias[t * n // 3 : (t + 1) * n // 3] for t in range(3)]
        pesos = [round(len(g) / n * DIAS_DEL_MES[mes], 3) for g in grupos]
        pesos[2] = round(DIAS_DEL_MES[mes] - pesos[0] - pesos[1], 3)
        medias = [[sum(d[h] for d in g) / len(g) for h in range(24)] for g in grupos]
        escala = total * 1000 / sum(p * sum(m) for p, m in zip(pesos, medias, strict=True))
        tipos = []
        for peso, media in zip(pesos, medias, strict=True):
            horas = [round(v * escala) for v in media]
            con_sol = [h for h, v in enumerate(horas) if v > 0]
            inicio, fin = con_sol[0], con_sol[-1] + 1
            tipos.append({"dias": peso, "desde": inicio, "wh": horas[inicio:fin]})
        resultado.append(tipos)
    return resultado


def superficie(lugar, clave):
    """Datos de una superficie; se guardan procesados para poder reanudar la descarga."""
    identificador, _, _, latitud, longitud = lugar
    archivo = CACHE / f"{identificador}_{clave}.json"
    if archivo.exists():
        return json.loads(archivo.read_text(encoding="utf-8"))

    inclinacion, acimut = SUPERFICIES[clave]
    comunes = {
        "lat": latitud, "lon": longitud, "peakpower": 1, "loss": PERDIDAS,
        "angle": inclinacion, "aspect": acimut,
    }
    mensual = pedir("PVcalc", **comunes)["outputs"]
    serie = pedir("seriescalc", pvcalculation=1, startyear=PRIMER_ANO, endyear=ULTIMO_ANO, **comunes)
    zona = ZoneInfo(zona_horaria(longitud))
    datos = {
        "anual": mensual["totals"]["fixed"]["E_y"],
        "meses": dias_tipo(
            dias_por_mes(serie["outputs"]["hourly"], zona),
            [m["E_m"] for m in mensual["monthly"]["fixed"]],
        ),
    }
    temporal = archivo.with_suffix(".tmp")
    temporal.write_text(json.dumps(datos), encoding="utf-8")
    temporal.replace(archivo)
    return datos


def zona_horaria(longitud):
    return "Atlantic/Canary" if longitud < -13 else "Europe/Madrid"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("localidades", nargs="*", help="identificadores; por defecto, todas")
    parser.add_argument("--salida", type=Path, default=SALIDA)
    args = parser.parse_args()

    conocidas = {lugar[0] for lugar in LOCALIDADES}
    if desconocidas := set(args.localidades) - conocidas:
        parser.error(f"localidades desconocidas: {', '.join(sorted(desconocidas))}")
    elegidas = [lugar for lugar in LOCALIDADES if not args.localidades or lugar[0] in args.localidades]
    if len(elegidas) < len(LOCALIDADES) and args.salida == SALIDA:
        parser.error("con una parte de las localidades usa --salida: no se sobrescribe el archivo completo")

    CACHE.mkdir(exist_ok=True)
    trabajos = [(lugar, clave) for lugar in elegidas for clave in SUPERFICIES]
    with ThreadPoolExecutor(DESCARGAS_A_LA_VEZ) as grupo:
        for hechas, (lugar, _) in enumerate(zip(trabajos, grupo.map(lambda t: superficie(*t), trabajos)), 1):
            if hechas % len(SUPERFICIES) == 0:
                print(f"[{hechas // len(SUPERFICIES)}/{len(elegidas)}] {lugar[0][1]}", flush=True)

    localidades = []
    for lugar in elegidas:
        identificador, provincia, nombre, latitud, longitud = lugar
        localidades.append({
            "id": identificador,
            "provincia": provincia,
            "localidad": nombre,
            "latitud": latitud,
            "longitud": longitud,
            "zonaHoraria": zona_horaria(longitud),
            "superficies": {clave: superficie(lugar, clave) for clave in SUPERFICIES},
        })

    documento = {
        "version": date.today().isoformat(),
        "fuente": {
            "nombre": "PVGIS 5.3, Centro Común de Investigación de la Comisión Europea",
            "atribucion": "Datos y cálculos basados en PVGIS – © Unión Europea, Centro Común de Investigación",
            "url": "https://joint-research-centre.ec.europa.eu/photovoltaic-geographical-information-system-pvgis_en",
            "fecha": date.today().isoformat(),
            "consulta": f"1 kWp, silicio cristalino, pérdidas del {PERDIDAS} %, horizonte incluido; "
                        f"forma del día con las series de {PRIMER_ANO} a {ULTIMO_ANO}",
        },
        "localidades": localidades,
    }
    args.salida.parent.mkdir(parents=True, exist_ok=True)
    # Una localidad por línea: el archivo ocupa poco y las diferencias se leen por provincia.
    cabecera = json.dumps({k: v for k, v in documento.items() if k != "localidades"}, ensure_ascii=False, indent=2)
    filas = ",\n".join(json.dumps(l, ensure_ascii=False, separators=(",", ":")) for l in localidades)
    args.salida.write_text(f'{cabecera[:-2]},\n  "localidades": [\n{filas}\n  ]\n}}\n', encoding="utf-8", newline="\n")
    print(f"{args.salida}: {args.salida.stat().st_size / 1e6:.2f} MB")


if __name__ == "__main__":
    sys.exit(main())
