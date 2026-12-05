// Formulario de entrevista (empresa): muestra solo el campo que pide la modalidad elegida.
//   Presencial -> Lugar
//   En línea   -> Enlace de la reunión
//   Telefónica -> ninguno de los dos
// Sin JavaScript se ven los dos campos y el servidor valida igual.
(function () {
    "use strict";

    const opciones = document.querySelectorAll("input[data-modalidad]");
    const campos = document.querySelectorAll("[data-campo-modalidad]");

    if (opciones.length === 0 || campos.length === 0) {
        return;
    }

    function modalidadElegida() {
        const elegida = document.querySelector("input[data-modalidad]:checked");
        return elegida ? elegida.value : "";
    }

    function actualizarCampos() {
        const modalidad = modalidadElegida();

        campos.forEach(function (campo) {
            const corresponde = campo.getAttribute("data-campo-modalidad") === modalidad;
            const entrada = campo.querySelector("input, textarea");

            campo.hidden = !corresponde;

            if (entrada) {
                entrada.required = corresponde;
            }
        });
    }

    opciones.forEach(function (opcion) {
        opcion.addEventListener("change", actualizarCampos);
    });

    actualizarCampos();
})();
