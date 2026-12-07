$(function () {

    /* ---------- Show / hide password ---------- */
    $('[data-toggle-password]').on('click', function () {
        var button = $(this);
        var input = button.parent().find('input');
        var show = input.attr('type') === 'password';

        input.attr('type', show ? 'text' : 'password');
        button.html(show ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>');
        button.attr('aria-label', show ? 'Hide password' : 'Show password');
    });

    /* ---------- Password strength meter ---------- */
    var names = ['Enter a password', 'Weak', 'Okay', 'Good', 'Strong'];

    function score(v) {
        if (!v) return 0;
        var s = 0;
        if (v.length >= 8) s++;
        if (/[a-z]/.test(v) && /[A-Z]/.test(v)) s++;
        if (/\d/.test(v)) s++;
        if (/[^A-Za-z0-9]/.test(v) || v.length >= 12) s++;
        return Math.max(s, 1);
    }

    $('#pw').on('input', function () {
        var s = score($(this).val());
        $('#strength').attr('data-level', s);
        $('#strengthLabel').text(names[s]);
    });

    /* ---------- Live menu-link preview ---------- */
    var restaurantName = $('#restaurantName');
    var slugText = $('#slugText');

    if (restaurantName.length && slugText.length) {
        var box = slugText.closest('.slug-preview');
        var note = box.find('.slug-status');
        if (note.length === 0) note = $('<small class="slug-status"></small>').appendTo(box);

        // Same rules as SlugService.Slugify on the server
        function slugify(s) {
            return s.normalize('NFD').replace(/[\u0300-\u036f]/g, '')
                .toLowerCase().trim()
                .replace(/&/g, ' and ')
                .replace(/[^a-z0-9\s-]/g, '')
                .replace(/\s+/g, '-')
                .replace(/-+/g, '-')
                .replace(/^-|-$/g, '');
        }

        function showSlug(slug, message, tone) {
            slugText.text(location.host + '/m/' + slug);
            note.text(message || '').attr('data-tone', tone || '');
        }

        var timer = null;

        function update() {
            var local = slugify(restaurantName.val());
            showSlug(local || 'your-restaurant', '', '');       // instant preview, no waiting

            clearTimeout(timer);
            if (!local) return;

            // AJAX: 0.4 s after typing stops, ask the server for the real final link
            timer = setTimeout(function () {
                $.getJSON('/Account/PreviewSlug', { name: restaurantName.val() }, function (data) {
                    if (data.taken) {
                        showSlug(data.slug, '"' + data.baseSlug + '" is already taken, so yours gets a number.', 'warn');
                    } else {
                        showSlug(data.slug, '✓ This link is available.', 'ok');
                    }
                });
            }, 400);
        }

        restaurantName.on('input', update);
        update();
    }
});