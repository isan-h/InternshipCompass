(() => {
    'use strict';
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const desktop = matchMedia('(min-width: 641px)');
    const fine = matchMedia('(hover: hover) and (pointer: fine)');
    const shell = document.querySelector('.shell');
    const nav = document.querySelector('#navigation');
    const toggle = document.querySelector('.nav-toggle');
    const all = selector => document.querySelectorAll(selector);

    // The navigation remains fully expanded without JS.
    let compact = false;
    try { compact = localStorage.getItem('compass.compact') === 'true'; } catch {}
    let mobileOpen = false;
    for (const link of nav.querySelectorAll('a')) {
        link.setAttribute('aria-label', link.lastChild.textContent.trim());
        if (link.classList.contains('active')) link.setAttribute('aria-current', 'page');
    }
    function layout() {
        shell.classList.toggle('compact-nav', desktop.matches && compact);
        nav.hidden = !desktop.matches && !mobileOpen;
        toggle.setAttribute('aria-expanded', desktop.matches ? !compact : mobileOpen);
    }
    toggle.hidden = false;
    toggle.addEventListener('click', () => {
        if (desktop.matches) {
            compact = !compact;
            try { localStorage.setItem('compass.compact', compact); } catch {}
        } else mobileOpen = !mobileOpen;
        layout();
    });
    desktop.addEventListener('change', layout);
    nav.addEventListener('keydown', event => {
        if (event.key === 'Escape' && !desktop.matches) {
            mobileOpen = false;
            layout();
            toggle.focus();
        }
    });
    layout();

    // Only update the hovered surface, at most once per frame.
    for (const card of all('.hero,.job-card,.company-card,.stat,.post-card,.review-card')) {
        let frame;
        card.addEventListener('pointermove', event => {
            if (!fine.matches || reduced.matches || event.pointerType === 'touch') return;
            cancelAnimationFrame(frame);
            frame = requestAnimationFrame(() => {
                const rect = card.getBoundingClientRect();
                const x = event.clientX - rect.left;
                const y = event.clientY - rect.top;
                card.classList.add('lit');
                card.style.setProperty('--x', x + 'px');
                card.style.setProperty('--y', y + 'px');
                if (card.matches('.hero')) {
                    card.style.setProperty('--bearing', (9 + 46 * x / rect.width) + 'deg');
                } else if (card.matches('.stat,.main > .cards-grid .job-card')) {
                    card.style.setProperty('--rx', (1 - 2 * y / rect.height) + 'deg');
                    card.style.setProperty('--ry', (2 * x / rect.width - 1) + 'deg');
                }
            });
        });
        card.addEventListener('pointerleave', () => {
            cancelAnimationFrame(frame);
            for (const name of ['--rx','--ry','--bearing']) card.style.removeProperty(name);
        });
    }

    // Keep the actual values available to assistive technology throughout.
    function countUp(node) {
        const original = node.textContent;
        const value = Number(original);
        if (!Number.isInteger(value) || value <= 0) return;
        node.setAttribute('aria-label', original);
        const start = performance.now();
        function tick(now) {
            const fraction = Math.min(1, Math.max(0, (now - start) / 550));
            if (fraction === 1 || reduced.matches) {
                node.textContent = original;
                return;
            }
            node.textContent = Math.floor(value * (1 - (1 - fraction) ** 3));
            requestAnimationFrame(tick);
        }
        tick(start);
    }
    if ('IntersectionObserver' in window && !reduced.matches) {
        const reveal = new IntersectionObserver(entries => {
            let order = 0;
            for (const entry of entries) {
                if (!entry.isIntersecting) continue;
                const item = entry.target;
                reveal.unobserve(item);
                item.style.setProperty('--delay', Math.min(order++, 3) * 45 + 'ms');
                item.classList.add('enter');
                if (item.matches('.stat')) countUp(item.querySelector('strong'));
            }
        });
        all('.cards-grid > .card,.stat,.post-card,.review-card,meter,.company-header,.score-summary').forEach(item => reveal.observe(item));
    }

    for (const input of all('.auth input[type=password]')) {
        const field = document.createElement('div');
        field.className = 'password-field';
        input.before(field);
        const button = document.createElement('button');
        button.type = 'button';
        button.setAttribute('aria-label', 'Show ' + (input.labels[0]?.textContent || 'password'));
        button.setAttribute('aria-pressed', 'false');
        button.innerHTML = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><path d="M2 12Q12 -3 22 12Q12 27 2 12Z"/><circle cx="12" cy="12" r="3"/><path d="M3 3L21 21"/></svg>';
        button.addEventListener('click', () => {
            input.type = input.type === 'password' ? 'text' : 'password';
            button.setAttribute('aria-pressed', input.type === 'text');
        });
        field.append(input, button);
    }

    // Keep native navigation, validation, CSRF tokens and submitter values intact.
    document.addEventListener('submit', event => {
        if (event.defaultPrevented) return;
        const form = event.target;
        form.setAttribute('aria-busy', 'true');
        event.submitter?.classList.add('pending');
        if (form.querySelector('.bookmark[data-save]')) {
            try { sessionStorage.setItem('compass.saved', form.elements.internshipId.value); } catch {}
        }
        const status = form.querySelector('#Status');
        if (status && status.value === 'Completed' && !document.querySelector('[data-stage="Completed"]')) {
            try { sessionStorage.setItem('compass.finish', location.pathname); } catch {}
        }
    });
    window.addEventListener('pageshow', () => {
        all('form[aria-busy]').forEach(form => form.removeAttribute('aria-busy'));
        all('.pending').forEach(button => button.classList.remove('pending'));
    });
    try {
        const saved = sessionStorage.getItem('compass.saved');
        const timeline = document.querySelector('.timeline[data-stage="Saved"]');
        if (saved && timeline?.parentElement.dataset.internship === saved) timeline.classList.add('saved');
        sessionStorage.removeItem('compass.saved');
        if (sessionStorage.getItem('compass.finish') === location.pathname && document.querySelector('.alert.success')) {
            document.querySelector('[data-stage="Completed"] [aria-current]')?.classList.add('celebrate');
        }
        sessionStorage.removeItem('compass.finish');
    } catch {}
})();
