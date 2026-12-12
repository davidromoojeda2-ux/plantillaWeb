/**
 * JavaScript Global del Sitio — Portal Noticias
 * - Inicialización de clase JS en el documento.
 * - Comportamiento del Navbar global (efecto scroll, menú desplegable, drawer móvil).
 * - Selector «Ordenar» de los listados.
 * - Vídeos de YouTube que se cargan al pulsarlos.
 * - Widget de WhatsApp y preferencias de interfaz (el consentimiento vive en site-preferences.js).
 */
(function () {
    'use strict';

    // 1. Marca soporte de JavaScript en el elemento raíz
    document.documentElement.classList.add('js');

    // 2. Navbar Global
    function initNavbar() {
        var nav = document.querySelector('[data-nav]');
        if (!nav) return;

        var toggle = nav.querySelector('#nav-toggle');
        var dropdowns = Array.prototype.slice.call(nav.querySelectorAll('[data-dropdown]'));
        var SCROLL_THRESHOLD = 8;

        // Estado con sombra al hacer scroll
        var ticking = false;
        function updateScrolled() {
            nav.classList.toggle('is-scrolled', window.scrollY > SCROLL_THRESHOLD);
            ticking = false;
        }

        window.addEventListener('scroll', function () {
            if (!ticking) {
                ticking = true;
                window.requestAnimationFrame(updateScrolled);
            }
        }, { passive: true });
        updateScrolled();

        // Control del menú móvil
        function setMenu(open) {
            nav.classList.toggle('is-open', open);
            if (toggle) {
                toggle.setAttribute('aria-expanded', String(open));
                toggle.setAttribute('aria-label', open ? 'Cerrar menú' : 'Abrir menú');
            }
        }

        if (toggle) {
            toggle.addEventListener('click', function () {
                setMenu(!nav.classList.contains('is-open'));
            });
        }

        // Control de menús desplegables. Con JavaScript solo manda is-open: así aria-expanded dice siempre lo que se ve.
        var desktop = window.matchMedia('(min-width: 900px)');
        var OPEN_DELAY = 140;   // cruzar el botón con el ratón no abre el menú
        var CLOSE_DELAY = 280;  // da tiempo a llegar al panel
        var CLICK_GUARD = 300;  // el clic que llega justo tras abrirlo con el ratón no lo cierra

        function setDropdown(dropdown, open) {
            dropdown.classList.toggle('is-open', open);
            var btn = dropdown.querySelector('[aria-expanded]');
            if (btn) btn.setAttribute('aria-expanded', String(open));
        }

        function closeDropdowns(except) {
            dropdowns.forEach(function (d) {
                if (d !== except) setDropdown(d, false);
            });
        }

        dropdowns.forEach(function (dropdown) {
            var btn = dropdown.querySelector('button');
            if (!btn) return;
            var timer = null;
            var openedByMouse = 0;

            btn.addEventListener('click', function (event) {
                event.stopPropagation();
                window.clearTimeout(timer);
                if (Date.now() - openedByMouse < CLICK_GUARD) return;
                var willOpen = !dropdown.classList.contains('is-open');
                closeDropdowns(dropdown);
                setDropdown(dropdown, willOpen);
            });
            dropdown.addEventListener('pointerenter', function (event) {
                if (event.pointerType !== 'mouse' || !desktop.matches) return;
                window.clearTimeout(timer);
                timer = window.setTimeout(function () {
                    if (dropdown.classList.contains('is-open')) return;
                    closeDropdowns(dropdown);
                    setDropdown(dropdown, true);
                    openedByMouse = Date.now();
                }, OPEN_DELAY);
            });
            dropdown.addEventListener('pointerleave', function (event) {
                if (event.pointerType !== 'mouse') return;
                window.clearTimeout(timer);
                timer = window.setTimeout(function () { setDropdown(dropdown, false); }, CLOSE_DELAY);
            });
            dropdown.addEventListener('focusout', function (event) {
                if (event.relatedTarget && !dropdown.contains(event.relatedTarget)) setDropdown(dropdown, false);
            });
        });

        // Cierre al hacer clic fuera
        document.addEventListener('click', function (event) {
            if (!nav.contains(event.target)) {
                closeDropdowns();
                setMenu(false);
            } else if (!event.target.closest('[data-dropdown]')) {
                closeDropdowns();
            }
        });

        // Cierre con tecla Escape
        document.addEventListener('keydown', function (event) {
            if (event.key !== 'Escape') return;
            var openDropdown = dropdowns.filter(function (d) { return d.classList.contains('is-open'); })[0];
            if (openDropdown) {
                setDropdown(openDropdown, false);
                var btn = openDropdown.querySelector('button');
                if (btn) btn.focus();
            } else if (nav.classList.contains('is-open')) {
                setMenu(false);
                if (toggle) toggle.focus();
            }
        });

        // Cierre y actualización al pulsar anclas internas
        nav.querySelectorAll('a[href^="#"]').forEach(function (link) {
            link.addEventListener('click', function () {
                closeDropdowns();
                setMenu(false);
                nav.querySelectorAll('.site-nav__link[aria-current]').forEach(function (el) {
                    el.removeAttribute('aria-current');
                });
                link.setAttribute('aria-current', 'page');
            });
        });

        // Reset al cambiar entre móvil y escritorio
        var onChange = function () { setMenu(false); closeDropdowns(); };
        if (desktop.addEventListener) desktop.addEventListener('change', onChange);
        else if (desktop.addListener) desktop.addListener(onChange);
    }

    // 4. Modal público de grupos de WhatsApp
    function initWhatsAppGroupsModal() {
        var modal = document.getElementById('whatsAppGroupsPublicModal');
        var openButtons = Array.prototype.slice.call(document.querySelectorAll('[data-open-whatsapp-groups]'));
        if (!modal || openButtons.length === 0) return;

        var lastTrigger = null;

        function open(event) {
            lastTrigger = event && event.currentTarget ? event.currentTarget : openButtons[0];
            modal.classList.remove('hidden');
            modal.classList.add('flex');
            document.body.classList.add('overflow-hidden');
            var closeBtn = modal.querySelector('[data-close-whatsapp-public]');
            if (closeBtn) closeBtn.focus();
        }

        function close() {
            modal.classList.add('hidden');
            modal.classList.remove('flex');
            document.body.classList.remove('overflow-hidden');
            if (lastTrigger) lastTrigger.focus();
        }

        openButtons.forEach(function (btn) {
            btn.addEventListener('click', open);
        });
        modal.querySelectorAll('[data-close-whatsapp-public]').forEach(function (btn) {
            btn.addEventListener('click', close);
        });
        modal.addEventListener('click', function (event) {
            if (event.target === modal) close();
        });
        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape' && !modal.classList.contains('hidden')) close();
        });
    }

    // 5. Plegar/desplegar el botón flotante de WhatsApp
    function initWhatsAppFloatToggle() {
        var widget = document.getElementById('whatsAppFloat');
        var toggle = document.getElementById('btnToggleWhatsAppFloat');
        var fab = document.getElementById('btnWhatsAppFloat');
        if (!widget || !toggle || !fab) return;

        var storageKey = 'whatsapp_float_hidden';
        var chevron = toggle.querySelector('svg');

        function canPersistPreferences() {
            return !window.UnacConsent || window.UnacConsent.isAllowed('preferences');
        }

        function setCollapsed(collapsed, persist) {
            fab.style.display = collapsed ? 'none' : '';
            toggle.setAttribute('aria-expanded', String(!collapsed));
            toggle.setAttribute('aria-label', collapsed ? 'Mostrar botón de WhatsApp' : 'Ocultar botón de WhatsApp');
            toggle.setAttribute('title', collapsed ? 'Mostrar WhatsApp' : 'Ocultar WhatsApp');
            if (chevron) chevron.classList.toggle('rotate-180', collapsed);

            if (persist && canPersistPreferences()) {
                try {
                    if (collapsed) localStorage.setItem(storageKey, 'true');
                    else localStorage.removeItem(storageKey);
                } catch (error) { /* almacenamiento no disponible */ }
            }
        }

        var hidden = false;
        try {
            if (canPersistPreferences()) hidden = localStorage.getItem(storageKey) === 'true';
        } catch (error) { }
        setCollapsed(hidden, false);

        toggle.addEventListener('click', function () {
            setCollapsed(fab.style.display !== 'none', true);
        });
    }

    // 6. Vídeos de YouTube: el enlace se cambia por el reproductor al pulsarlo
    function initVideos() {
        document.addEventListener('click', function (event) {
            var link = event.target.closest ? event.target.closest('[data-youtube]') : null;
            if (!link || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return;
            event.preventDefault();

            var player = document.createElement('iframe');
            player.src = 'https://www.youtube-nocookie.com/embed/' + encodeURIComponent(link.dataset.youtube) + '?autoplay=1&rel=0';
            player.title = link.querySelector('.article-video__title').lastChild.textContent.trim();
            player.allow = 'autoplay; encrypted-media; fullscreen; picture-in-picture';
            player.referrerPolicy = 'strict-origin-when-cross-origin'; // YouTube no reproduce sin referente
            link.replaceWith(player);
            player.focus();
        });
    }

    // 7. Selector «Ordenar»: se aplica al cambiarlo. El orden por fecha vuelve a la dirección sin parámetro
    function initSortForms() {
        document.querySelectorAll('[data-sort-form]').forEach(function (form) {
            form.addEventListener('change', function () {
                // Sin enviar el formulario: la etiqueta de Google le añadiría su parámetro _gl
                var url = new URL(form.action);
                new FormData(form).forEach(function (value, name) {
                    if (value) url.searchParams.set(name, value);
                });
                window.location.assign(url);
            });
            // Al volver atrás, el navegador puede conservar la opción elegida en lugar de la que se muestra
            window.addEventListener('pageshow', function () { form.reset(); });
        });
    }

    // 8. Barra de filtros: en móvil, deja a la vista el filtro activo
    function initFilterBars() {
        document.querySelectorAll('[data-filter-bar]').forEach(function (bar) {
            var active = bar.querySelector('[aria-current]');
            if (active) bar.scrollLeft += active.getBoundingClientRect().left - bar.getBoundingClientRect().left - 16;
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () {
            initNavbar();
            initWhatsAppGroupsModal();
            initWhatsAppFloatToggle();
            initVideos();
            initSortForms();
            initFilterBars();
        });
    } else {
        initNavbar();
        initWhatsAppGroupsModal();
        initWhatsAppFloatToggle();
        initVideos();
        initSortForms();
        initFilterBars();
    }
})();
