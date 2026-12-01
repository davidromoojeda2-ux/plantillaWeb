/**
 * Fondo del hero de la Home: alterna las portadas destacadas con un fundido.
 * - Carga cada imagen (data-src) justo antes de mostrarla.
 * - Se detiene con la pestaña oculta y no rota con "movimiento reducido".
 */
(function () {
    'use strict';

    var DELAY = 6000;

    function load(img) {
        if (!img || !img.hasAttribute('data-src')) return;
        if (img.hasAttribute('data-srcset')) {
            img.setAttribute('srcset', img.getAttribute('data-srcset'));
            img.removeAttribute('data-srcset');
        }
        img.setAttribute('src', img.getAttribute('data-src'));
        img.removeAttribute('data-src');
    }

    function init(root) {
        var slides = Array.prototype.slice.call(root.querySelectorAll('.hero__slide'));
        if (slides.length <= 1) return;
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;

        var current = 0;
        var timer = null;

        load(slides[1]);

        function next() {
            var target = (current + 1) % slides.length;
            load(slides[target]);
            load(slides[(target + 1) % slides.length]);
            slides[current].classList.remove('is-active');
            slides[target].classList.add('is-active');
            current = target;
        }

        function stop() {
            if (timer) clearInterval(timer);
            timer = null;
        }

        function start() {
            stop();
            timer = setInterval(next, DELAY);
        }

        document.addEventListener('visibilitychange', function () {
            if (document.hidden) stop(); else start();
        });

        start();
    }

    function boot() {
        var root = document.querySelector('[data-hero-slides]');
        if (root) init(root);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }
})();
