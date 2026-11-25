/**
 * Scripts para la Vista Detalle de Artículo
 * - Barra de progreso de lectura interactiva.
 * - Generación dinámica del índice de contenido ("En esta página") con IntersectionObserver.
 * - Copiar enlace con feedback visual tipo Toast.
 */
(function () {
    'use strict';

    // 1. Barra de progreso de lectura
    function initReadingProgress() {
        var bar = document.getElementById('readingProgress');
        if (!bar) return;

        window.addEventListener('scroll', function () {
            var docHeight = document.documentElement.scrollHeight - document.documentElement.clientHeight;
            var scrolled = docHeight > 0 ? (window.scrollY / docHeight) * 100 : 0;
            bar.style.width = scrolled + '%';
        }, { passive: true });
    }

    // 2. Índice Interactivo ("En esta página")
    function initTableOfContents() {
        var body = document.getElementById('articleBody');
        // Índice de escritorio (sidebar) + índice plegable para móviles/tablets.
        var tocs = Array.prototype.filter.call(
            [document.getElementById('tableOfContents'), document.getElementById('tableOfContentsMobile')],
            Boolean);
        if (!body || tocs.length === 0) return;

        var headings = body.querySelectorAll('h2, h3');
        if (headings.length === 0) {
            tocs.forEach(function (toc) {
                toc.innerHTML = '<span class="block px-3 text-blue-100 italic text-sm">Lectura corrida continua</span>';
            });
            var mobileWrapper = document.getElementById('mobileTocWrapper');
            if (mobileWrapper) mobileWrapper.classList.add('hidden');
            return;
        }

        // Clases pensadas para fondo azul marino (#00296B): alto contraste.
        var activeClasses = ['bg-white/5', 'text-[#FDC500]!', 'border-[#FDC500]!'];
        // La sección padre (H2) de un subtítulo activo queda marcada de forma más tenue.
        var parentClasses = ['border-[#FDC500]/40!'];
        var baseClass = 'flex items-start gap-3 -ml-px border-l-2 border-transparent rounded-r-md py-1.5 pr-2 text-sm leading-snug font-body transition-colors duration-200 hover:text-[#FDC500] focus-visible:outline-2 focus-visible:outline-[#FDC500] ';
        var numberClass = 'shrink-0 w-5 pt-px text-[11px] font-bold tabular-nums text-[#FDC500]/70';

        headings.forEach(function (h, idx) {
            // El renderizador de bloques genera ids deterministas; se conservan
            // para que los enlaces profundos y la tabla de contenido coincidan.
            if (!h.id) {
                h.id = 'seccion-' + idx;
            }
        });

        tocs.forEach(function (toc) {
            toc.innerHTML = '';
            var sectionNumber = 0;
            headings.forEach(function (h) {
                var link = document.createElement('a');
                link.href = '#' + h.id;
                var isSub = h.tagName === 'H3';
                link.className = baseClass +
                    (isSub ? 'pl-12 text-[13px] font-medium text-blue-100' : 'pl-4 font-semibold text-white');
                // Las secciones principales (H2) llevan número 01, 02…; los subtítulos van sangrados.
                if (!isSub) {
                    sectionNumber++;
                    var number = document.createElement('span');
                    number.className = numberClass;
                    number.setAttribute('aria-hidden', 'true');
                    number.textContent = (sectionNumber < 10 ? '0' : '') + sectionNumber;
                    link.appendChild(number);
                }
                var text = document.createElement('span');
                text.className = 'min-w-0';
                text.textContent = h.innerText;
                link.appendChild(text);
                link.addEventListener('click', function () {
                    var details = toc.closest('details');
                    if (details) details.open = false;
                });
                toc.appendChild(link);
            });
        });

        // Resaltar sección activa al hacer scroll.
        // Se calcula de forma exacta: la sección activa es el último encabezado cuyo
        // borde superior ya cruzó la línea de lectura (justo bajo la barra fija).
        var headingList = Array.prototype.slice.call(headings);
        var currentId; // undefined: fuerza la primera actualización aunque no haya sección activa

        function readingLine() {
            return Math.min(160, window.innerHeight * 0.3);
        }

        function findActiveHeading() {
            var line = readingLine();
            var active = null;
            for (var i = 0; i < headingList.length; i++) {
                if (headingList[i].getBoundingClientRect().top - line <= 1) {
                    active = headingList[i];
                } else {
                    break;
                }
            }
            // Al final de la página, el último encabezado siempre queda activo.
            var atBottom = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 4;
            if (atBottom) active = headingList[headingList.length - 1];
            return active;
        }

        // H2 al que pertenece un H3 (para marcar también la sección padre).
        function parentSectionOf(heading) {
            if (!heading || heading.tagName !== 'H3') return null;
            for (var i = headingList.indexOf(heading) - 1; i >= 0; i--) {
                if (headingList[i].tagName === 'H2') return headingList[i];
            }
            return null;
        }

        // Desplaza el índice (no la página) para mantener visible y centrado el enlace activo.
        function keepLinkInView(toc, link) {
            if (toc.scrollHeight <= toc.clientHeight) return;
            var target = link.offsetTop - (toc.clientHeight / 2) + (link.offsetHeight / 2);
            toc.scrollTo({ top: Math.max(0, target), behavior: 'smooth' });
        }

        function setActive(heading) {
            var id = heading ? heading.id : null;
            if (id === currentId) return;
            currentId = id;
            var parent = parentSectionOf(heading);

            // Contador "3 / 12" en la cabecera del índice.
            var counter = document.getElementById('tocCounter');
            if (counter) {
                counter.textContent = heading
                    ? (headingList.indexOf(heading) + 1) + ' / ' + headingList.length
                    : headingList.length + ' secciones';
            }

            tocs.forEach(function (toc) {
                toc.querySelectorAll('a').forEach(function (l) {
                    activeClasses.forEach(function (c) { l.classList.remove(c); });
                    parentClasses.forEach(function (c) { l.classList.remove(c); });
                    l.removeAttribute('aria-current');
                });
                if (!id) {
                    toc.scrollTo({ top: 0, behavior: 'smooth' });
                    return;
                }
                if (parent) {
                    var parentLink = toc.querySelector('a[href="#' + CSS.escape(parent.id) + '"]');
                    if (parentLink) parentClasses.forEach(function (c) { parentLink.classList.add(c); });
                }
                var activeLink = toc.querySelector('a[href="#' + CSS.escape(id) + '"]');
                if (activeLink) {
                    activeClasses.forEach(function (c) { activeLink.classList.add(c); });
                    activeLink.setAttribute('aria-current', 'location');
                    keepLinkInView(toc, activeLink);
                }
            });
        }

        var ticking = false;
        function onScroll() {
            if (ticking) return;
            ticking = true;
            window.requestAnimationFrame(function () {
                setActive(findActiveHeading());
                ticking = false;
            });
        }

        window.addEventListener('scroll', onScroll, { passive: true });
        window.addEventListener('resize', onScroll, { passive: true });
        onScroll();
    }

    // 3. Copiar enlace al portapapeles con Toast
    function initCopyLink() {
        var btn = document.getElementById('copyLinkBtn');
        var toast = document.getElementById('copyToast');
        if (!btn || !toast) return;

        btn.addEventListener('click', async function () {
            var url = window.location.href;
            try {
                await navigator.clipboard.writeText(url);
            } catch (err) {
                var ta = document.createElement('textarea');
                ta.value = url;
                ta.style.position = 'fixed';
                ta.style.opacity = '0';
                document.body.appendChild(ta);
                ta.focus();
                ta.select();
                document.execCommand('copy');
                document.body.removeChild(ta);
            }

            toast.classList.remove('opacity-0', 'pointer-events-none');
            toast.classList.add('opacity-100');
            setTimeout(function () {
                toast.classList.remove('opacity-100');
                toast.classList.add('opacity-0', 'pointer-events-none');
            }, 2800);
        });
    }

    // 4. Tablas responsivas automáticas
    function initResponsiveTables() {
        var body = document.getElementById('articleBody');
        if (!body) return;

        var tables = body.querySelectorAll('table');
        tables.forEach(function (table) {
            if (!table.parentElement.classList.contains('table-responsive-wrapper')) {
                var wrapper = document.createElement('div');
                wrapper.className = 'table-responsive-wrapper';
                table.parentNode.insertBefore(wrapper, table);
                wrapper.appendChild(table);
            }
        });
    }

    // 5. Botón de copiado en bloques de código
    function initCodeCopy() {
        var body = document.getElementById('articleBody');
        if (!body) return;

        var pres = body.querySelectorAll('pre');
        pres.forEach(function (pre) {
            var wrapper = pre.closest('.article-code-wrapper');
            var btn = wrapper ? wrapper.querySelector('[data-copy-code]') : null;
            var copyIcon = '<svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 16H6a2 2 0 01-2-2V6a2 2 0 012-2h8a2 2 0 012 2v2m-6 12h8a2 2 0 002-2v-8a2 2 0 00-2-2h-8a2 2 0 00-2 2v8a2 2 0 002 2z"/></svg><span>Copiar</span>';

            if (!btn) {
                btn = document.createElement('button');
                btn.type = 'button';
                btn.setAttribute('data-copy-code', '');
                btn.className = 'absolute top-2.5 right-2.5 px-2.5 py-1 text-[11px] font-semibold text-slate-300 hover:text-white bg-slate-800/80 hover:bg-slate-700/80 rounded-md border border-slate-700 transition flex items-center gap-1 shadow-sm';
                btn.innerHTML = copyIcon;
                pre.classList.add('relative', 'group');
                pre.appendChild(btn);
            }

            btn.addEventListener('click', async function () {
                var code = pre.querySelector('code')?.innerText || pre.innerText;
                try {
                    await navigator.clipboard.writeText(code);
                    btn.innerHTML = '<svg class="w-3.5 h-3.5 text-emerald-400" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7"/></svg><span class="text-emerald-400 font-bold">¡Copiado!</span>';
                    setTimeout(function () {
                        btn.innerHTML = copyIcon;
                    }, 2000);
                } catch (e) {
                    console.error('Error al copiar código', e);
                }
            });
        });
    }

    // 6. Navegación por teclado entre artículos (Flecha izquierda / Flecha derecha)
    function initKeyboardNav() {
        document.addEventListener('keydown', function (e) {
            var tag = (e.target && e.target.tagName) ? e.target.tagName.toUpperCase() : '';
            if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' ||
                e.ctrlKey || e.metaKey || e.altKey ||
                (e.target && e.target.isContentEditable)) {
                return;
            }
            if (e.key === 'ArrowLeft') {
                var prevLink = document.getElementById('nav-prev-article') || document.getElementById('nav-prev-quick');
                if (prevLink && prevLink.href) {
                    window.location.href = prevLink.href;
                }
            } else if (e.key === 'ArrowRight') {
                var nextLink = document.getElementById('nav-next-article') || document.getElementById('nav-next-quick');
                if (nextLink && nextLink.href) {
                    window.location.href = nextLink.href;
                }
            }
        });
    }

    function initAll() {
        initReadingProgress();
        initTableOfContents();
        initCopyLink();
        initResponsiveTables();
        initCodeCopy();
        initKeyboardNav();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initAll);
    } else {
        initAll();
    }
})();

