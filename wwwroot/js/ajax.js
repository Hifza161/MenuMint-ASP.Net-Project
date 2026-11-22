(function () {
    'use strict';

    // Forms marked  data-ajax  data-ajax-target="#selector"  [data-ajax-close="#modalSelector"]
    document.addEventListener('submit', async e => {
        const form = e.target.closest('form[data-ajax]');
        if (!form || e.defaultPrevented) return;      // defaultPrevented: client-side validation said no
        e.preventDefault();

        const target = document.querySelector(form.dataset.ajaxTarget);
        if (!target) { form.submit(); return; }

        const buttons = form.querySelectorAll('button, input[type=submit]');
        buttons.forEach(b => b.disabled = true);      // no double submits
        target.classList.add('ajax-busy');

        try {
            const res = await fetch(form.action, {
                method: 'POST',
                body: new FormData(form),             // includes the anti-forgery token
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                credentials: 'same-origin'
            });

            if (res.redirected) { window.location.href = res.url; return; }   // session expired: go to the login page
            if (!res.ok) throw new Error('HTTP ' + res.status);

            target.innerHTML = await res.text();
            target.querySelectorAll('[data-reveal]').forEach(el => el.classList.add('revealed'));

            const message = res.headers.get('X-Toast');
            const isError = res.headers.get('X-Toast-Error') === '1';
            if (message) MM.toast(decodeURIComponent(message), isError ? 4500 : 2600);

            if (!isError && form.dataset.ajaxClose) {
                const modalEl = document.querySelector(form.dataset.ajaxClose);
                if (modalEl) bootstrap.Modal.getInstance(modalEl)?.hide();
            }
            target.dispatchEvent(new CustomEvent('ajax:updated', { bubbles: true, detail: { headers: res.headers } }));
        } catch (err) {
            MM.toast('⚠️ Something went wrong. Please try again.');
        } finally {
            target.classList.remove('ajax-busy');
            buttons.forEach(b => b.disabled = false);
        }
    });
})();