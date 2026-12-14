// Amount fields (PRD §11.8): a comma every three digits while typing, e.g. 10400000 → 10,400,000.
// Put data-ws-amount on an element around the field's input. Persian and Arabic digits become 0-9,
// so the field can read them. Runs on window in the capture phase, before Blazor reads the value.
(function () {
    var PERSIAN_ZERO = 0x06F0;
    var ARABIC_ZERO = 0x0660;

    function toLatinDigits(text) {
        var result = '';
        for (var i = 0; i < text.length; i++) {
            var code = text.charCodeAt(i);
            if (code >= PERSIAN_ZERO && code <= PERSIAN_ZERO + 9) {
                result += String(code - PERSIAN_ZERO);
            } else if (code >= ARABIC_ZERO && code <= ARABIC_ZERO + 9) {
                result += String(code - ARABIC_ZERO);
            } else {
                result += text[i];
            }
        }
        return result;
    }

    function addCommas(digits) {
        return digits.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
    }

    // How many digits stand before the caret; after formatting the caret goes back after the same digit.
    function caretAfterDigits(text, digitCount) {
        if (digitCount === 0) {
            return 0;
        }
        var seen = 0;
        for (var i = 0; i < text.length; i++) {
            if (/\d/.test(text[i]) && ++seen === digitCount) {
                return i + 1;
            }
        }
        return text.length;
    }

    window.addEventListener('input', function (event) {
        var input = event.target;
        if (!input.closest || input.tagName !== 'INPUT' || !input.closest('[data-ws-amount]')) {
            return;
        }

        var caret = input.selectionStart === null ? input.value.length : input.selectionStart;
        var digitsBeforeCaret = toLatinDigits(input.value.slice(0, caret)).replace(/\D/g, '').length;
        var formatted = addCommas(toLatinDigits(input.value).replace(/\D/g, ''));

        if (formatted !== input.value) {
            input.value = formatted;
            var position = caretAfterDigits(formatted, digitsBeforeCaret);
            input.setSelectionRange(position, position);
        }
    }, true);
})();
