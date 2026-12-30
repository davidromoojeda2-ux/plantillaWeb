"""python -m unittest discover tools/publicidad"""

import copy
import unittest

from prueba_anuncios import ErrorDePrueba, comparar, en_modo_de_prueba, es_analitica, es_anuncio, resumir


def medicion(anuncios=True, **cambios):
    datos = {"espacios": 3, "llenos": 2 if anuncios else None, "cls": 0.05, "lcp_ms": 1500} | cambios
    return {"url": "x", "anuncios": anuncios, "dispositivos": {"movil": datos, "escritorio": copy.deepcopy(datos)}}


class ModoDePrueba(unittest.TestCase):
    def test_solo_si_hay_unidades_y_todas_lo_llevan(self):
        prueba = '<ins class="ad-slot__unit" data-ad-slot="1" data-adtest="on"></ins>'
        self.assertTrue(en_modo_de_prueba(prueba * 2))
        self.assertFalse(en_modo_de_prueba(prueba + '<ins class="ad-slot__unit" data-ad-slot="2"></ins>'))
        self.assertFalse(en_modo_de_prueba(prueba + '<ins class="adsbygoogle" data-adtest="off"></ins>'))
        self.assertFalse(en_modo_de_prueba("<p>Sin anuncios</p>"))
        self.assertFalse(en_modo_de_prueba(f"<!-- {prueba} -->"))


class Peticiones(unittest.TestCase):
    def test_reconoce_los_servidores_de_anuncios(self):
        for url in ("https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js", "https://doubleclick.net/x",
                    "https://ep1.adtrafficquality.google/x", "https://www.google.com/pagead/1p", "https://adservice.google.es/x"):
            self.assertTrue(es_anuncio(url), url)
        for url in ("https://unautonomo.com/articulos/x", "https://www.googletagmanager.com/gtm.js",
                    "https://midoubleclick.net/x", "https://www.google.com/recaptcha/api.js"):
            self.assertFalse(es_anuncio(url), url)
        self.assertTrue(es_analitica("https://region1.google-analytics.com/g/collect"))


class Comparacion(unittest.TestCase):
    def assert_empeora(self, antes, despues, texto):
        problemas = comparar(antes, despues)
        self.assertEqual(2, len(problemas), problemas)
        self.assertIn(texto, problemas[0])

    def test_sin_cambios_y_variacion_normal(self):
        self.assertEqual([], comparar(medicion(), medicion()))
        self.assertEqual([], comparar(medicion(), medicion(lcp_ms=1600)))
        self.assertEqual([], comparar(medicion(), medicion(lcp_ms=1700, cls=0.06)))
        self.assertEqual([], comparar(medicion(), medicion(espacios=4, llenos=3, cls=0, lcp_ms=900)))
        self.assertEqual([], comparar(medicion(cls=0.2), medicion(cls=0.205)))

    def test_empeoramientos(self):
        self.assert_empeora(medicion(), medicion(espacios=2), "de 3 a 2")
        self.assert_empeora(medicion(), medicion(llenos=1), "llenos")
        self.assert_empeora(medicion(), medicion(cls=0.07), "CLS")
        self.assert_empeora(medicion(cls=0.099), medicion(cls=0.101), "CLS")
        self.assert_empeora(medicion(), medicion(lcp_ms=1701), "LCP")
        self.assert_empeora(medicion(), medicion(lcp_ms=None), "LCP")

    def test_un_lcp_alto_necesita_empeorar_mas_de_un_diez_por_ciento(self):
        self.assertEqual([], comparar(medicion(lcp_ms=4000), medicion(lcp_ms=4390)))
        self.assert_empeora(medicion(lcp_ms=4000), medicion(lcp_ms=4401), "LCP")

    def test_no_compara_si_solo_una_pidio_anuncios(self):
        with self.assertRaises(ErrorDePrueba):
            comparar(medicion(), medicion(anuncios=False))

    def test_sin_anuncios_no_compara_los_llenos(self):
        self.assertEqual([], comparar(medicion(anuncios=False), medicion(anuncios=False)))


class Resumen(unittest.TestCase):
    def test_guarda_la_mediana_y_las_pasadas(self):
        pasadas = [{"espacios": 3, "llenos": None, "cls": c, "lcp_ms": l} for c, l in ((0.3, 900), (0.01, 1200), (0.02, 5000))]
        resumen = resumir(pasadas)
        self.assertEqual((3, None, 0.02, 1200), tuple(resumen[k] for k in ("espacios", "llenos", "cls", "lcp_ms")))
        self.assertEqual(3, len(resumen["pasadas"]))


if __name__ == "__main__":
    unittest.main()
