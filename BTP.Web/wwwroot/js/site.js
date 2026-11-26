// BTP · scripts generales del sitio

// Pide confirmación en formularios marcados con data-confirmar="mensaje"
document.addEventListener("submit", function (evento) {
    const formulario = evento.target;
    const mensaje = formulario.getAttribute("data-confirmar");

    if (mensaje && !window.confirm(mensaje)) {
        evento.preventDefault();
    }
});

// Muestra el nombre del archivo elegido en los campos de tipo file
document.addEventListener("change", function (evento) {
    const campo = evento.target;

    if (campo.matches("input[type=file][data-nombre-archivo]")) {
        const destino = document.getElementById(campo.getAttribute("data-nombre-archivo"));

        if (destino) {
            destino.textContent = campo.files.length > 0 ? campo.files[0].name : "";
        }
    }
});
