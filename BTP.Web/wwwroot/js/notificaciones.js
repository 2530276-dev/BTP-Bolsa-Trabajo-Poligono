// ---------- Campanita de notificaciones ----------
// Cada 30 segundos pregunta al servidor si hay avisos nuevos y actualiza
// el número de la campana y la lista. Solo revisa mientras la pestaña está
// visible y la persona ha tenido actividad reciente (así no mantiene viva
// una sesión abandonada, BTP-RNN-07).
(function () {
    const campanita = document.querySelector("[data-notificaciones]");

    if (!campanita) {
        return;
    }

    const segundosEntreRevisiones = 30;
    const urlLista = campanita.getAttribute("data-url-lista");
    const boton = campanita.querySelector("[data-notificaciones-boton]");
    const contador = campanita.querySelector("[data-notificaciones-contador]");
    const lista = campanita.querySelector("[data-notificaciones-lista]");
    const aviso = campanita.querySelector("[data-notificaciones-aviso]");

    // Mismos datos que usa el cierre de sesión por inactividad (site.js)
    const minutosSesion = Number(document.body.getAttribute("data-sesion-minutos")) || 15;
    const llaveActividad = "btp-ultima-actividad";

    let noLeidas = Number(contador?.textContent.replace("+", "")) || 0;
    let revisando = false;

    function huboActividadReciente() {
        try {
            const ultima = Number(localStorage.getItem(llaveActividad));

            if (!ultima) {
                return true;
            }

            return (Date.now() - ultima) / 60000 < minutosSesion - 1;
        } catch (error) {
            return true;
        }
    }

    function menuAbierto() {
        return boton?.getAttribute("aria-expanded") === "true";
    }

    function mostrarContador(cantidad) {
        if (!contador || !boton) {
            return;
        }

        contador.textContent = cantidad > 99 ? "99+" : String(cantidad);
        contador.hidden = cantidad === 0;
        boton.setAttribute("aria-label", "Notificaciones (" + cantidad + " sin leer)");
    }

    async function revisar() {
        if (revisando || document.hidden || !huboActividadReciente()) {
            return;
        }

        revisando = true;

        try {
            const respuesta = await fetch(urlLista, {
                credentials: "same-origin",
                cache: "no-store",
                headers: { "X-Requested-With": "fetch" }
            });

            // Si la sesión ya terminó, el servidor manda a Iniciar sesión: se deja de revisar
            if (!respuesta.ok || respuesta.redirected) {
                return;
            }

            const cantidad = Number(respuesta.headers.get("X-Notificaciones-NoLeidas")) || 0;
            const html = await respuesta.text();

            // No se cambia la lista mientras la persona la está viendo
            if (lista && !menuAbierto()) {
                lista.innerHTML = html;
            }

            if (cantidad > noLeidas) {
                const nuevas = cantidad - noLeidas;

                if (aviso) {
                    aviso.textContent = nuevas === 1
                        ? "Tienes una notificación nueva."
                        : "Tienes " + nuevas + " notificaciones nuevas.";
                }

                boton?.classList.remove("campana-nueva");
                void boton?.offsetWidth;
                boton?.classList.add("campana-nueva");
            }

            noLeidas = cantidad;
            mostrarContador(cantidad);
        } catch (error) {
            // Sin conexión: se intenta de nuevo en la siguiente vuelta
        } finally {
            revisando = false;
        }
    }

    setInterval(revisar, segundosEntreRevisiones * 1000);

    // Al regresar a la pestaña revisa de inmediato
    document.addEventListener("visibilitychange", function () {
        if (!document.hidden) {
            revisar();
        }
    });
})();
