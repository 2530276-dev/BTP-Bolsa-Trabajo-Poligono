// Reporte por empresa: cambia de periodo al elegirlo y abre la impresión (Guardar como PDF)
(function () {
    document.querySelectorAll("[data-formulario-periodo] [data-enviar-al-cambiar]").forEach(function (lista) {
        lista.addEventListener("change", function () {
            lista.closest("form").submit();
        });
    });

    document.querySelectorAll("[data-imprimir]").forEach(function (boton) {
        boton.addEventListener("click", function () {
            window.print();
        });
    });
})();
