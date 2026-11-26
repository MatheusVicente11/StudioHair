// StudioHair — comportamentos de interface (sem dependência de framework além do Bootstrap).
(function () {
    'use strict';

    // Confirmação antes de enviar formulários sensíveis (cancelar, excluir...).
    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!(form instanceof HTMLFormElement)) { return; }

        var message = form.getAttribute('data-confirm');
        if (message && !window.confirm(message)) {
            event.preventDefault();
            return;
        }

        // Evita duplo envio (ex.: duplo clique em "Confirmar reserva").
        // A verificação ocorre depois dos demais handlers (ex.: validação do jQuery), que podem cancelar o envio.
        window.setTimeout(function () {
            if (event.defaultPrevented || (form.method || '').toLowerCase() !== 'post') { return; }
            form.querySelectorAll('button[type="submit"]').forEach(function (button) {
                var loading = button.getAttribute('data-loading-text');
                button.disabled = true;
                if (loading) { button.textContent = loading; }
            });
        }, 0);
    }, true);

    // Ao voltar pelo histórico (cache do navegador), reabilita os botões desativados pelo envio.
    window.addEventListener('pageshow', function (event) {
        if (event.persisted) {
            document.querySelectorAll('form button[type="submit"][disabled]').forEach(function (button) {
                button.disabled = false;
            });
        }
    });

    document.addEventListener('DOMContentLoaded', function () {
        // Tooltips do Bootstrap.
        if (window.bootstrap && bootstrap.Tooltip) {
            document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (element) {
                new bootstrap.Tooltip(element);
            });
        }

        // Alertas de sucesso/informação somem sozinhos após alguns segundos.
        document.querySelectorAll('.sh-alert[data-autodismiss="true"]').forEach(function (alert) {
            window.setTimeout(function () {
                if (window.bootstrap && bootstrap.Alert) {
                    bootstrap.Alert.getOrCreateInstance(alert).close();
                }
            }, 7000);
        });

        // Destaque do agendamento recém-criado em "Meus agendamentos".
        var highlighted = document.querySelector('.sh-highlight, .sh-highlight-row');
        if (highlighted) {
            highlighted.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }

        // Pré-visualização da imagem no formulário de serviços.
        var preview = document.getElementById('imagePreview');
        if (preview) {
            document.querySelectorAll('input[name="GalleryImage"]').forEach(function (radio) {
                radio.addEventListener('change', function () {
                    if (radio.checked) { preview.src = radio.getAttribute('data-preview') || preview.getAttribute('data-placeholder'); }
                });
            });

            var fileInput = document.querySelector('[data-image-input="true"]');
            if (fileInput) {
                fileInput.addEventListener('change', function () {
                    var file = fileInput.files && fileInput.files[0];
                    if (file && file.type.indexOf('image/') === 0) {
                        preview.src = URL.createObjectURL(file);
                    } else {
                        preview.src = preview.getAttribute('data-current');
                    }
                });
            }
        }
    });
})();
