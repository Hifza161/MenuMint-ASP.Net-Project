// ajax.js
// Sends any <form data-ajax> in the background (AJAX) using jQuery, then puts the
// HTML that the server sends back into the page. The page is NOT reloaded.

$(function () {

    // Meaning: "whenever a form that has the attribute data-ajax is submitted, run this function".
    // We attach it to the document so it also works for forms that appear later.
    $(document).on('submit', 'form[data-ajax]', function (e) {

        // 1. Get what we need
        var form = $(this);

        if (e.isDefaultPrevented()) return;       // the page's own validation already stopped this submit
        e.preventDefault();                        // stop the normal submit (it would reload the page)

        var target = $(form.data('ajaxTarget'));   // data-ajax-target="#catList": the area to refresh
        var buttons = form.find('button, input[type=submit]');

        // 2. Show that we are working
        buttons.prop('disabled', true);            // so the user cannot click twice
        target.addClass('ajax-busy');              // fades the area while waiting

        // 3. Send the request in the background
        $.ajax({
            url: form.attr('action'),              // where the form posts to, e.g. /Owner/SaveCategory
            type: 'POST',
            data: form.serialize(),                // all fields as text, including the anti-forgery token

            // 4a. The server answered successfully
            success: function (html, status, xhr) {

                // A normal partial view never contains <html>. If we got a whole page,
                // the session expired and we were sent to the login page, so reload.
                if (html.indexOf('<html') !== -1) { window.location.reload(); return; }

                target.html(html);                                   // replace the old content with the new
                target.find('[data-reveal]').addClass('revealed');   // make sure new cards are visible

                // The server sends the toast text in a response header
                var message = xhr.getResponseHeader('X-Toast');
                var isError = xhr.getResponseHeader('X-Toast-Error') === '1';
                if (message) MM.toast(decodeURIComponent(message), isError ? 4500 : 2600);

                // Close the modal window if the action worked
                var modalSelector = form.data('ajaxClose');          // data-ajax-close="#catModal"
                if (modalSelector && !isError) {
                    bootstrap.Modal.getInstance($(modalSelector)[0])?.hide();
                }

                // Tell the page "this area changed" (the Items and Admin pages listen for it)
                target.trigger('ajax:updated', [xhr]);
            },

            // 4b. The request failed
            error: function () {
                MM.toast('⚠️ Something went wrong. Please try again.');
            },

            // 5. Runs in both cases: switch the buttons back on
            complete: function () {
                target.removeClass('ajax-busy');
                buttons.prop('disabled', false);
            }
        });
    });
});