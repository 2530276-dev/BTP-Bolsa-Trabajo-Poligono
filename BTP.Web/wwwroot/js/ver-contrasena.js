// Ver contraseña: agrega un botón de ojo a cada campo de contraseña del sitio
// (iniciar sesión, crear cuenta, restablecer contraseña...).
// Sin JavaScript los campos siguen funcionando igual, solo sin el botón.
(function () {
    "use strict";

    const campos = document.querySelectorAll('input[type="password"]');

    campos.forEach(function (campo, indice) {
        // Envuelve el campo para poner el botón encima, a la derecha
        const envoltura = document.createElement("div");
        envoltura.className = "campo-contrasena";
        campo.parentNode.insertBefore(envoltura, campo);
        envoltura.appendChild(campo);

        if (!campo.id) {
            campo.id = "contrasena-" + indice;
        }

        const boton = document.createElement("button");
        boton.type = "button";
        boton.className = "boton-ver-contrasena";
        boton.setAttribute("aria-controls", campo.id);
        boton.innerHTML = '<i class="bi bi-eye" aria-hidden="true"></i>';
        envoltura.appendChild(boton);

        function actualizar(visible) {
            const texto = visible ? "Ocultar contraseña" : "Mostrar contraseña";
            const icono = boton.querySelector(".bi");

            campo.type = visible ? "text" : "password";
            boton.setAttribute("aria-pressed", visible ? "true" : "false");
            boton.setAttribute("aria-label", texto);
            boton.setAttribute("title", texto);
            icono.classList.toggle("bi-eye", !visible);
            icono.classList.toggle("bi-eye-slash", visible);
        }

        boton.addEventListener("click", function () {
            actualizar(campo.type === "password");
            campo.focus();
        });

        // Al enviar el formulario la contraseña vuelve a ocultarse
        // (para que el navegador no la guarde como texto en el historial de formularios)
        if (campo.form) {
            campo.form.addEventListener("submit", function () {
                actualizar(false);
            });
        }

        actualizar(false);
    });
})();
