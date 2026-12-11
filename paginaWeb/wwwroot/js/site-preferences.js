/**
 * Gestor de consentimiento de cookies de unautonomo.com.
 *
 * Categorías:
 *  - necessary: siempre activas (seguridad, formularios y registro del consentimiento).
 *  - preferences: preferencias de interfaz (por ejemplo, el widget de WhatsApp).
 *  - analytics: medición agregada con Google Analytics (Consent Mode v2); desactivada por defecto.
 *
 * La publicidad (AdSense) no se gestiona aquí: la gestiona el mensaje RGPD certificado de Google.
 *
 * La elección se guarda durante 12 meses y puede modificarse desde el pie de página.
 */
(function () {
    'use strict';

    const STORAGE_KEY = 'unautonomo_cookie_consent_v1';
    const LEGACY_KEY = 'cookies_accepted';
    const WHATSAPP_PREF_KEY = 'whatsapp_float_hidden';
    const VERSION = 1;
    const TTL_MS = 365 * 24 * 60 * 60 * 1000;

    const banner = document.getElementById('siteNotice');
    const settings = document.getElementById('sitePreferences');
    const settingsDialog = settings?.querySelector('.site-preferences__dialog');
    const status = document.getElementById('siteNoticeStatus');
    const categoryInputs = Array.from(document.querySelectorAll('[data-preference-category]'));

    let memoryConsent = null;
    let lastFocusedElement = null;
    let previousBodyOverflow = '';
    let keydownHandler = null;
    let showTimer = null;
    let previousHash = '';

    function safeRead() {
        try {
            const raw = localStorage.getItem(STORAGE_KEY);
            if (!raw) return null;
            const data = JSON.parse(raw);
            if (!data || data.version !== VERSION) return null;
            if (!data.expiresAt || new Date(data.expiresAt).getTime() < Date.now()) {
                localStorage.removeItem(STORAGE_KEY);
                return null;
            }
            return {
                version: VERSION,
                necessary: true,
                preferences: !!data.preferences,
                analytics: !!data.analytics,
                date: data.date || null,
                expiresAt: data.expiresAt
            };
        } catch (error) {
            return memoryConsent;
        }
    }

    function safeWrite(data) {
        memoryConsent = data;
        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(data));
        } catch (error) {
            /* almacenamiento no disponible: se mantiene en memoria durante la sesión */
        }
    }

    function setToggleValues(data) {
        categoryInputs.forEach(input => {
            const category = input.dataset.preferenceCategory;
            input.checked = category === 'preferences'
                ? !!data?.preferences
                : category === 'analytics' ? !!data?.analytics : false;
        });
    }

    function activateConsentScripts(data) {
        document.querySelectorAll('script[type="text/plain"][data-preference-category]').forEach(script => {
            if (script.dataset.consentLoaded === 'true') return;
            const category = script.dataset.preferenceCategory;
            const allowed = category === 'necessary' || !!data?.[category];
            if (!allowed) return;

            const active = document.createElement('script');
            for (const attribute of Array.from(script.attributes)) {
                if (['type', 'data-preference-category', 'data-consent-loaded'].includes(attribute.name)) continue;
                active.setAttribute(attribute.name, attribute.value);
            }
            active.text = script.text || '';
            script.dataset.consentLoaded = 'true';
            script.after(active);
        });
    }

    function applyConsent(data) {
        if (!data?.preferences) {
            try { localStorage.removeItem(WHATSAPP_PREF_KEY); } catch (error) { /* noop */ }
        }

        activateConsentScripts(data);
        if (typeof window.gtag === 'function') {
            window.gtag('consent', 'update', {
                analytics_storage: data?.analytics ? 'granted' : 'denied'
            });
        }
        document.dispatchEvent(new CustomEvent('site-preferences:change', { detail: data }));
    }

    function showBanner() {
        if (!banner) return;
        clearTimeout(showTimer);
        banner.hidden = false;
        document.documentElement.classList.add('site-notice-open');
        showTimer = window.setTimeout(() => banner.classList.add('is-visible'), 30);
    }

    function hideBanner(immediate = false) {
        if (!banner) return;
        clearTimeout(showTimer);
        banner.classList.remove('is-visible');
        document.documentElement.classList.remove('site-notice-open');
        if (immediate) {
            banner.hidden = true;
            return;
        }
        window.setTimeout(() => {
            if (!banner.classList.contains('is-visible')) banner.hidden = true;
        }, 340);
    }

    function setStatus(message) {
        if (!status) return;
        status.textContent = '';
        window.setTimeout(() => { status.textContent = message; }, 10);
    }

    function saveConsent(categories) {
        const data = {
            version: VERSION,
            necessary: true,
            preferences: !!categories?.preferences,
            analytics: !!categories?.analytics,
            date: new Date().toISOString(),
            expiresAt: new Date(Date.now() + TTL_MS).toISOString()
        };

        safeWrite(data);
        setToggleValues(data);
        applyConsent(data);
        const opener = lastFocusedElement;
        if (settings && !settings.hidden) closeSettings(false);
        hideBanner();
        setStatus('Preferencias de cookies guardadas.');
        focusWithoutScrolling(opener);

        return data;
    }

    /**
     * Al cerrar el aviso, el foco vuelve al control que abrió el panel o, si no lo hay, al texto que
     * se está viendo, y la página no se mueve. El enlace del pie y `main` no sirven de destino: desde
     * ellos, el siguiente tabulador se iría lejos de lo que se lee.
     */
    function focusWithoutScrolling(opener) {
        const canReturn = opener?.isConnected && opener !== document.body && !banner?.contains(opener);
        const target = canReturn ? opener : textInView() ?? document.getElementById('contenido');
        if (!target) return;

        if (target.tabIndex < 0 && !target.hasAttribute('tabindex')) {
            target.tabIndex = -1;
            target.addEventListener('blur', () => target.removeAttribute('tabindex'), { once: true });
        }
        target.focus({ preventScroll: true });
    }

    /**
     * Primer título o párrafo a la vista cuyo siguiente control no ha quedado por encima, como pasa al
     * final de una columna con la siguiente. Si no hay ninguno, el último texto que queda por encima.
     */
    function textInView() {
        const top = document.querySelector('.site-nav')?.getBoundingClientRect().bottom ?? 0;
        const texts = 'h1, h2, h3, h4, p';
        const controls = 'a[href], button, input, select, textarea, summary';
        let candidate = null;
        let lastAbove = null;

        for (const element of document.querySelectorAll(`:is(main, .site-footer) :is(${texts}, ${controls})`)) {
            const rect = element.getBoundingClientRect();
            if (rect.height === 0) continue;
            const above = rect.top < top;

            if (element.matches(texts)) {
                if (above) lastAbove = element;
                else if (rect.top < window.innerHeight) candidate ??= element;
            } else if (element.tabIndex >= 0) {
                if (above) candidate = null;
                else if (candidate) return candidate;
            }
        }
        return candidate ?? lastAbove;
    }

    function focusableElements() {
        if (!settingsDialog) return [];
        return Array.from(settingsDialog.querySelectorAll(
            'button:not([disabled]), a[href], input:not([disabled]), [tabindex]:not([tabindex="-1"])'
        )).filter(element => element.offsetParent !== null || element === document.activeElement);
    }

    function wantsSettings() {
        return location.hash === '#preferencias'
            || new URLSearchParams(location.search).get('cookies') === 'config';
    }

    function syncSettingsUrl(open) {
        try {
            const base = location.pathname + location.search;
            if (open) {
                previousHash = location.hash && location.hash !== '#preferencias' ? location.hash : '';
                history.replaceState(null, '', `${base}#preferencias`);
            } else {
                history.replaceState(null, '', `${base}${previousHash || ''}`);
                previousHash = '';
            }
        } catch (error) {
            /* historial no disponible */
        }
    }

    function onDialogKeydown(event) {
        if (event.key === 'Escape') {
            event.preventDefault();
            closeSettings();
            return;
        }
        if (event.key !== 'Tab') return;

        const focusable = focusableElements();
        if (focusable.length === 0) {
            event.preventDefault();
            return;
        }

        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        // Al abrir el panel, el foco está en el propio diálogo, antes del primer control.
        const atStart = document.activeElement === first || document.activeElement === settingsDialog;
        if (event.shiftKey && atStart) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
            event.preventDefault();
            first.focus();
        }
    }

    function openSettings() {
        if (!settings || !settings.hidden) return;

        lastFocusedElement = document.activeElement;
        const data = safeRead();
        setToggleValues(data);

        settings.hidden = false;
        previousBodyOverflow = document.body.style.overflow;
        document.body.style.overflow = 'hidden';
        syncSettingsUrl(true);

        keydownHandler = onDialogKeydown;
        document.addEventListener('keydown', keydownHandler);
        settingsDialog?.focus();
    }

    function closeSettings(restoreFocus = true, syncUrl = true) {
        if (!settings) return;

        settings.hidden = true;
        document.body.style.overflow = previousBodyOverflow;
        if (syncUrl) syncSettingsUrl(false);
        if (keydownHandler) {
            document.removeEventListener('keydown', keydownHandler);
            keydownHandler = null;
        }

        if (restoreFocus && lastFocusedElement && typeof lastFocusedElement.focus === 'function' && lastFocusedElement.isConnected) {
            lastFocusedElement.focus();
        }
        lastFocusedElement = null;
    }

    function currentCategoryValues() {
        const values = { preferences: false, analytics: false };
        categoryInputs.forEach(input => {
            if (input.dataset.preferenceCategory in values) {
                values[input.dataset.preferenceCategory] = input.checked;
            }
        });
        return values;
    }

    function bindEvents() {
        document.addEventListener('click', event => {
            const settingsTrigger = event.target.closest('[data-site-preferences]');
            if (settingsTrigger) {
                event.preventDefault();
                openSettings();
                return;
            }

            if (event.target.closest('[data-preferences-accept-all]')) {
                event.preventDefault();
                saveConsent({ preferences: true, analytics: true });
                return;
            }

            if (event.target.closest('[data-preferences-necessary]')) {
                event.preventDefault();
                saveConsent({ preferences: false, analytics: false });
                return;
            }

            if (event.target.closest('[data-preferences-save]')) {
                event.preventDefault();
                saveConsent(currentCategoryValues());
                return;
            }

            if (event.target.closest('[data-preferences-close]')) {
                event.preventDefault();
                closeSettings();
                return;
            }

            if (event.target.closest('[data-ads-consent]')) {
                event.preventDefault();
                closeSettings();
                showGoogleRevocationMessage();
                return;
            }

            if (event.target === settings) {
                closeSettings();
            }
        });
    }

    /**
     * Reabre el mensaje RGPD de Google (AdSense > Privacidad y mensajes) para que el
     * usuario pueda revisar o retirar su consentimiento publicitario.
     */
    function showGoogleRevocationMessage() {
        window.googlefc = window.googlefc || {};
        window.googlefc.callbackQueue = window.googlefc.callbackQueue || [];
        window.googlefc.callbackQueue.push({
            CONSENT_API_READY: () => window.googlefc.showRevocationMessage()
        });
    }

    /** Muestra el botón «Publicidad de Google» solo si el mensaje de Google está activo. */
    function revealAdsConsentButton() {
        const buttons = document.querySelectorAll('[data-ads-consent]');
        if (buttons.length === 0) return;

        let attempts = 0;
        const timer = window.setInterval(() => {
            attempts++;
            const available = typeof window.__tcfapi === 'function'
                || typeof window.googlefc?.showRevocationMessage === 'function';
            if (available) {
                buttons.forEach(button => { button.hidden = false; });
                window.clearInterval(timer);
            } else if (attempts >= 20) {
                window.clearInterval(timer);
            }
        }, 500);
    }

    function init() {
        try { localStorage.removeItem(LEGACY_KEY); } catch (error) { /* noop */ }
        revealAdsConsentButton();

        bindEvents();

        const consent = safeRead();
        if (consent) {
            setToggleValues(consent);
            applyConsent(consent);
            hideBanner(true);
        } else {
            showBanner();
        }

        window.addEventListener('hashchange', () => {
            if (wantsSettings()) {
                openSettings();
            } else if (settings && !settings.hidden) {
                closeSettings(true, false);
            }
        });

        if (wantsSettings()) openSettings();
    }

    window.UnacConsent = {
        version: VERSION,
        get: safeRead,
        isAllowed: category => category === 'necessary' || !!(safeRead()?.[category]),
        open: openSettings,
        save: saveConsent,
        openAdsConsent: showGoogleRevocationMessage
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
