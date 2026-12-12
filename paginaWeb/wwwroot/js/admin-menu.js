/* Menú del panel en pantallas estrechas: se despliega con su botón y se pliega con Escape,
   al pulsar fuera o cuando el foco sale de él. Desde md siempre está visible (solo CSS). */
(function () {
    'use strict';

    var toggle = document.getElementById('adminMenuToggle');
    var menu = document.getElementById('adminMenu');
    if (!toggle || !menu) return;
    var sidebar = toggle.closest('aside');

    function isOpen() {
        return toggle.getAttribute('aria-expanded') === 'true';
    }

    function setOpen(open) {
        toggle.setAttribute('aria-expanded', String(open));
        menu.classList.toggle('hidden', !open);
        menu.classList.toggle('flex', open);
    }

    toggle.addEventListener('click', function () {
        setOpen(!isOpen());
    });

    document.addEventListener('keydown', function (event) {
        if (event.key !== 'Escape' || !isOpen()) return;
        setOpen(false);
        toggle.focus();
    });

    document.addEventListener('pointerdown', function (event) {
        if (isOpen() && !sidebar.contains(event.target)) setOpen(false);
    });

    sidebar.addEventListener('focusout', function (event) {
        if (isOpen() && event.relatedTarget && !sidebar.contains(event.relatedTarget)) setOpen(false);
    });
})();
