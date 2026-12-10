window.numericInput = {
    preventNonNumeric: function (event) {
        if (event.ctrlKey || event.metaKey || event.altKey) {
            return;
        }

        const key = event.key;
        // Permitir teclas de control
        if (key === 'Backspace' || key === 'Delete' || key === 'Tab' ||
            key === 'ArrowLeft' || key === 'ArrowRight' || key === 'Home' || key === 'End') {
            return;
        }
        // Prevenir si no es dígito
        if (!/^\d$/.test(key)) {
            event.preventDefault();
        }
    },

    sanitizeDigitsInput: function (event) {
        const input = event.target;
        if (!input) {
            return;
        }

        const raw = input.value || '';
        const selectionStart = input.selectionStart ?? raw.length;
        const maxLength = input.maxLength > 0 ? input.maxLength : null;

        let digitsBeforeCaret = 0;
        for (let i = 0; i < Math.min(selectionStart, raw.length); i++) {
            if (/\d/.test(raw[i])) {
                digitsBeforeCaret++;
            }
        }

        let cleaned = raw.replace(/\D/g, '');
        if (maxLength !== null) {
            cleaned = cleaned.slice(0, maxLength);
            digitsBeforeCaret = Math.min(digitsBeforeCaret, cleaned.length);
        }

        if (cleaned !== raw) {
            input.value = cleaned;
            input.setSelectionRange(digitsBeforeCaret, digitsBeforeCaret);
        }
    },

    // Capture phase: limpia el valor en el navegador antes de que Blazor lo lea.
    attachSanitize: function (element) {
        if (!element || element.dataset.numericSanitize === '1') {
            return;
        }
        element.dataset.numericSanitize = '1';
        element.addEventListener('input', function (e) {
            window.numericInput.sanitizeDigitsInput(e);
        }, true);
    },

    pasteDigitsOnly: function (event) {
        event.preventDefault();

        const input = event.target;
        const pasted = (event.clipboardData || window.clipboardData).getData('text') || '';
        const digits = pasted.replace(/\D/g, '');
        if (!digits) {
            return;
        }

        const maxLength = input.maxLength > 0 ? input.maxLength : null;
        const start = input.selectionStart ?? input.value.length;
        const end = input.selectionEnd ?? input.value.length;
        const before = input.value.slice(0, start).replace(/\D/g, '');
        const after = input.value.slice(end).replace(/\D/g, '');
        let next = before + digits + after;

        if (maxLength !== null) {
            next = next.slice(0, maxLength);
        }

        const caret = Math.min(before.length + digits.length, next.length);
        input.value = next;
        input.setSelectionRange(caret, caret);
        input.dispatchEvent(new Event('input', { bubbles: true }));
        // Un valor asignado por script no dispara change al salir del campo: avisarlo acá
        // para los inputs que actualizan el modelo en @onchange.
        input.dispatchEvent(new Event('change', { bubbles: true }));
    },

    // Reglas de teléfono (solo dígitos, área sin 0, número sin 15, longitudes) duplicadas en
    // Components/Shared/InputPhoneField.razor; lógica similar en RegistrarTurnoTeleconsultaConfirmar.razor
    // y MisDatosFormModel.cs. Si cambiás una, tenés que cambiar la otra.
    // Limpieza, límites y saltos de foco en el navegador; Blazor recibe el valor en change.
    attachPhone: function (area, tel) {
        if (!area || !tel || area.dataset.phoneAttached === '1') {
            return;
        }
        area.dataset.phoneAttached = '1';

        const TOTAL = 10, AREA_MIN = 2, AREA_MAX = 4, TEL_MAX = 8;
        const maxArea = () => Math.max(AREA_MIN, Math.min(AREA_MAX, TOTAL - tel.value.length));
        const maxTel = () => Math.min(TEL_MAX, TOTAL - area.value.length);

        area.addEventListener('input', function () {
            const sinCeros = area.value.replace(/^0+/, '');
            if (sinCeros !== area.value) {
                area.value = sinCeros;
            }
            const max = maxArea();
            if (area.value.length > max) {
                area.value = area.value.slice(0, max);
            }
            tel.maxLength = maxTel();
            if (tel.value.length > tel.maxLength) {
                tel.value = tel.value.slice(0, tel.maxLength);
            }
            if (area.value.length >= max) {
                tel.focus();
            }
        }, true);

        tel.addEventListener('input', function () {
            const sinQuince = tel.value.replace(/^15/, '');
            if (sinQuince !== tel.value) {
                tel.value = sinQuince;
            }
            const max = maxTel();
            if (tel.value.length > max) {
                tel.value = tel.value.slice(0, max);
            }
            area.maxLength = maxArea();
            if (area.value.length > area.maxLength) {
                area.value = area.value.slice(0, area.maxLength);
            }
            if (tel.value.length === 0) {
                area.focus();
            }
        }, true);
    },

    setCaret: function (element, position) {
        if (!element || typeof element.setSelectionRange !== 'function') {
            return;
        }

        // No robar el foco (p. ej. al hacer click en "Crear Cuenta").
        if (document.activeElement !== element) {
            return;
        }

        const max = element.value ? element.value.length : 0;
        const caret = Math.max(0, Math.min(position, max));
        element.setSelectionRange(caret, caret);
    }
};
