(function () {
    'use strict';

    /* ---------- Show / hide password ---------- */
    document.querySelectorAll('[data-toggle-password]').forEach(btn => {
        btn.addEventListener('click', () => {
            const input = btn.parentElement.querySelector('input');
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.innerHTML = show ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>';
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
        });
    });

    /* ---------- Password strength meter ---------- */
    const pw = document.getElementById('pw');
    const meter = document.getElementById('strength');
    const label = document.getElementById('strengthLabel');
    if (pw && meter) {
        const names = ['Enter a password', 'Weak', 'Okay', 'Good', 'Strong'];
        const score = v => {
            if (!v) return 0;
            let s = 0;
            if (v.length >= 8) s++;
            if (/[a-z]/.test(v) && /[A-Z]/.test(v)) s++;
            if (/\d/.test(v)) s++;
            if (/[^A-Za-z0-9]/.test(v) || v.length >= 12) s++;
            return Math.max(s, 1);
        };
        pw.addEventListener('input', () => {
            const s = score(pw.value);
            meter.dataset.level = s;
            label.textContent = names[s];
        });
    }

    /* ---------- Live menu-link preview (instant locally, then confirmed by the server with AJAX) ---------- */
    const rn = document.getElementById('restaurantName');
    const slugText = document.getElementById('slugText');
    if (rn && slugText) {
        const box = slugText.closest('.slug-preview');
        let status = box.querySelector('.slug-status');
        if (!status) {
            status = document.createElement('small');
            status.className = 'slug-status';
            box.appendChild(status);
        }

        // Same rules as SlugService.Slugify on the server
        const slugify = s => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '')
            .toLowerCase().trim()
            .replace(/&/g, ' and ')
            .replace(/[^a-z0-9\s-]/g, '')
            .replace(/\s+/g, '-')
            .replace(/-+/g, '-')
            .replace(/^-|-$/g, '');

        const show = (slug, note, tone) => {
            slugText.textContent = location.host + '/m/' + slug;
            status.textContent = note || '';
            status.dataset.tone = tone || '';
        };

        let timer = null, controller = null;

        const update = () => {
            const local = slugify(rn.value);
            show(local || 'your-restaurant', '', '');   // instant answer, no waiting

            clearTimeout(timer);
            controller?.abort();                         // a newer keystroke cancels the older request
            if (!local) return;

            timer = setTimeout(async () => {             // debounce: ask the server 0.4 s after typing stops
                controller = new AbortController();
                try {
                    const res = await fetch('/Account/PreviewSlug?name=' + encodeURIComponent(rn.value), {
                        signal: controller.signal,
                        headers: { 'X-Requested-With': 'XMLHttpRequest' }
                    });
                    if (!res.ok) return;
                    const data = await res.json();

                    if (data.taken) show(data.slug, '"' + data.baseSlug + '" is already taken, so yours gets a number.', 'warn');
                    else show(data.slug, '✓ This link is available.', 'ok');
                } catch (err) {
                    /* aborted or offline: the local preview stays */
                }
            }, 400);
        };

        rn.addEventListener('input', update);
        update();
    }
})();