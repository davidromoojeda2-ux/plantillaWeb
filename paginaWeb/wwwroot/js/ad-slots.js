/**
 * Unidades de AdSense y scripts de publicidad de unautonomo.com.
 *
 * - Pide cada anuncio solo cuando su hueco se ve. AdSense atiende cada petición con el primer .adsbygoogle libre de
 *   la página, aunque esté oculto: por eso la clase se pone aquí y no en el HTML.
 * - Carga los scripts de publicidad cuando el mensaje RGPD de Google informa de que hay permiso o no aplica.
 */
(function () {
    'use strict';

    function requestVisibleAds() {
        document.querySelectorAll('.ad-slot__unit:not(.adsbygoogle)').forEach(function (unit) {
            if (unit.offsetParent === null) return;
            unit.classList.add('adsbygoogle');
            try {
                (window.adsbygoogle = window.adsbygoogle || []).push({});
            } catch (error) {
                /* AdSense bloqueado o sin respuesta: el hueco queda vacío */
            }
        });
    }

    function loadAdScripts() {
        document.querySelectorAll('script[data-ads-consent-script]').forEach(function (placeholder) {
            var script = document.createElement('script');
            script.async = true;
            script.src = placeholder.getAttribute('src');
            placeholder.replaceWith(script);
        });
    }

    function waitForAdsConsent() {
        if (!document.querySelector('script[data-ads-consent-script]')) return;

        window.googlefc = window.googlefc || {};
        window.googlefc.callbackQueue = window.googlefc.callbackQueue || [];
        window.googlefc.callbackQueue.push({
            CONSENT_DATA_READY: function () {
                if (typeof window.__tcfapi !== 'function') return;
                window.__tcfapi('addEventListener', 2, function (data, success) {
                    if (!success || !data) return;
                    var storage = data.purpose && data.purpose.consents && data.purpose.consents[1];
                    var answered = data.eventStatus === 'tcloaded' || data.eventStatus === 'useractioncomplete';
                    if (data.gdprApplies === false || (answered && storage)) loadAdScripts();
                });
            }
        });
    }

    // Con AdSense bloqueado (extensión, red) ningún hueco se llenará: se quitan para no dejar cajas vacías.
    // Los scripts async retrasan el evento load, así que aquí AdSense ya cargó o ya falló.
    function removeSlotsIfAdSenseMissing() {
        if (window.adsbygoogle && window.adsbygoogle.loaded) return;
        document.querySelectorAll('.ad-slot').forEach(function (slot) {
            if (slot.querySelector('.ad-slot__unit')) slot.remove();
        });
    }

    requestVisibleAds();
    if (document.readyState === 'complete') removeSlotsIfAdSenseMissing();
    else window.addEventListener('load', removeSlotsIfAdSenseMissing);
    // Al girar una tableta puede aparecer un hueco que estaba oculto.
    window.matchMedia('(min-width: 1024px)').addEventListener('change', requestVisibleAds);
    waitForAdsConsent();
})();
