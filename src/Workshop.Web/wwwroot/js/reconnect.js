// Buttons of the Persian reconnect message (Components/Layout/ReconnectModal.razor).
(function () {
    document.addEventListener('click', function (event) {
        var target = event.target.closest ? event.target.closest('[data-ws-reconnect]') : null;
        if (!target) {
            return;
        }

        if (target.getAttribute('data-ws-reconnect') === 'reload') {
            window.location.reload();
            return;
        }

        // Blazor.reconnect resolves to false when the server no longer knows the circuit.
        Promise.resolve(window.Blazor.reconnect()).then(function (reconnected) {
            if (!reconnected) {
                window.location.reload();
            }
        });
    });
})();
