// Theme preference cookies (read on the server by Theme/ThemePreference.cs).
// Loaded synchronously in <head> so the first paint already uses the right theme.
(function () {
    var CHOICE = 'ws-theme';
    var SYSTEM = 'ws-system-theme';
    var MAX_AGE = 60 * 60 * 24 * 365;

    function read(name) {
        var match = document.cookie.match(new RegExp('(?:^|; )' + name + '=(light|dark)'));
        return match ? match[1] : null;
    }

    function write(name, value) {
        document.cookie = name + '=' + value + '; path=/; max-age=' + MAX_AGE + '; samesite=lax';
    }

    // Default follows the system setting: when it changes and the user made no choice, re-render once.
    var system = window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    if (read(SYSTEM) !== system) {
        write(SYSTEM, system);
        if (read(SYSTEM) === system && !read(CHOICE)) {
            window.location.reload();
        }
    }

    // The theme switch carries the mode it switches to; remember it as the user's choice.
    document.addEventListener('click', function (event) {
        var target = event.target.closest ? event.target.closest('[data-ws-theme-next]') : null;
        if (target) {
            write(CHOICE, target.getAttribute('data-ws-theme-next'));
        }
    }, true);
})();
