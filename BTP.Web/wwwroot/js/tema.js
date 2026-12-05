// Modo oscuro de BTP.
// El <head> del layout ya pone el tema antes de pintar la página (para que no parpadee);
// este archivo solo conecta el botón de luna/sol y recuerda la elección en este navegador.
(function () {
    "use strict";

    const CLAVE = "btp-tema";
    const raiz = document.documentElement;
    const botones = document.querySelectorAll("[data-cambiar-tema]");

    function estaOscuro() {
        return raiz.getAttribute("data-tema") === "oscuro";
    }

    function aplicar(oscuro) {
        if (oscuro) {
            raiz.setAttribute("data-tema", "oscuro");
            raiz.setAttribute("data-bs-theme", "dark");
        } else {
            raiz.removeAttribute("data-tema");
            raiz.setAttribute("data-bs-theme", "light");
        }

        botones.forEach(function (boton) {
            const icono = boton.querySelector(".bi");
            const texto = oscuro ? "Usar modo claro" : "Usar modo oscuro";

            boton.setAttribute("aria-pressed", oscuro ? "true" : "false");
            boton.setAttribute("aria-label", texto);
            boton.setAttribute("title", texto);

            if (icono) {
                icono.classList.toggle("bi-sun", oscuro);
                icono.classList.toggle("bi-moon-stars", !oscuro);
            }
        });
    }

    function guardar(oscuro) {
        try {
            localStorage.setItem(CLAVE, oscuro ? "oscuro" : "claro");
        } catch (e) {
            // Sin almacenamiento (modo privado): el tema dura solo esta página
        }
    }

    botones.forEach(function (boton) {
        boton.addEventListener("click", function () {
            const oscuro = !estaOscuro();
            aplicar(oscuro);
            guardar(oscuro);
        });
    });

    // Deja los botones con el ícono y el texto correctos al cargar
    aplicar(estaOscuro());
})();
