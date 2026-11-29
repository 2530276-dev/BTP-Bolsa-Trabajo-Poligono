// BTP · scripts generales del sitio

// ===== Botón "Regresar" =====
// Regresa a la pantalla anterior del historial si venía de BTP;
// si se abrió directo (por ejemplo desde un correo), va a la dirección del enlace.
document.addEventListener("click", function (evento) {
    const boton = evento.target.closest("[data-regresar]");

    if (!boton) {
        return;
    }

    let vieneDeBtp = false;

    try {
        vieneDeBtp = document.referrer !== "" && new URL(document.referrer).origin === window.location.origin;
    } catch (error) {
        vieneDeBtp = false;
    }

    if (vieneDeBtp && window.history.length > 1) {
        evento.preventDefault();
        window.history.back();
    }
});

// ===== Ventana de confirmación =====
// Los formularios con data-confirmar="mensaje" piden confirmación antes de enviarse.
// Opcionales: data-confirmar-titulo, data-confirmar-boton y data-confirmar-tema (theme-danger, theme-warning...).
document.addEventListener("submit", function (evento) {
    const formulario = evento.target;
    const mensaje = formulario.getAttribute("data-confirmar");

    if (!mensaje || formulario.dataset.confirmado === "si") {
        return;
    }

    evento.preventDefault();

    const dialogo = document.getElementById("dialogoConfirmar");

    // Si el navegador no soporta <dialog>, usa la confirmación normal
    if (!dialogo || typeof dialogo.showModal !== "function") {
        if (window.confirm(mensaje)) {
            formulario.dataset.confirmado = "si";
            formulario.requestSubmit();
        }
        return;
    }

    const aceptar = dialogo.querySelector('[data-dialogo="aceptar"]');

    dialogo.querySelector('[data-dialogo="titulo"]').textContent =
        formulario.getAttribute("data-confirmar-titulo") || "¿Estás seguro?";
    dialogo.querySelector('[data-dialogo="mensaje"]').textContent = mensaje;
    aceptar.textContent = formulario.getAttribute("data-confirmar-boton") || "Sí, continuar";
    aceptar.className = "btn-solid " + (formulario.getAttribute("data-confirmar-tema") || "theme-danger");

    dialogo.formularioPendiente = formulario;
    dialogo.showModal();
    dialogo.querySelector('[data-dialogo="cancelar"]').focus();
});

document.addEventListener("click", function (evento) {
    const dialogo = document.getElementById("dialogoConfirmar");

    if (!dialogo || !dialogo.open) {
        return;
    }

    const accion = evento.target.closest("[data-dialogo]")?.getAttribute("data-dialogo");

    if (accion === "aceptar") {
        const formulario = dialogo.formularioPendiente;
        dialogo.close();
        formulario.dataset.confirmado = "si";
        formulario.requestSubmit();
    } else if (accion === "cancelar" || evento.target === dialogo) {
        // Cancelar o clic fuera de la ventana
        dialogo.close();
    }
});

// ===== Comodines de captura =====
// Cada campo con data-comodin="..." solo acepta ciertos caracteres mientras se escribe.
// El servidor vuelve a validar con los mismos patrones (Helpers/Comodines.cs).
const comodines = {
    // Solo dígitos 0-9
    numerico: /[^0-9]/g,

    // Solo letras (con acentos y ñ), espacios, punto, guion y apóstrofo
    alfabetico: /[^A-Za-zÁÉÍÓÚÜÑáéíóúüñ .'\-]/g,

    // Letras, números, espacios y signos comunes de una dirección o nombre comercial
    alfanumerico: /[^A-Za-z0-9ÁÉÍÓÚÜÑáéíóúüñ .,#&'()\/\-]/g,

    // RFC: letras y números en mayúsculas
    rfc: /[^A-ZÑ&0-9]/g
};

document.addEventListener("input", function (evento) {
    const campo = evento.target;
    const tipo = campo.getAttribute && campo.getAttribute("data-comodin");

    if (!tipo || !comodines[tipo]) {
        return;
    }

    let valor = campo.value;

    if (tipo === "rfc") {
        valor = valor.toUpperCase();
    }

    const limpio = valor.replace(comodines[tipo], "");

    if (limpio !== campo.value) {
        // Conserva la posición del cursor al quitar caracteres no permitidos
        const posicion = campo.selectionStart - (campo.value.length - limpio.length);
        campo.value = limpio;

        if (campo.setSelectionRange && posicion >= 0) {
            campo.setSelectionRange(posicion, posicion);
        }
    }
});

// ===== Máscaras de captura =====
// data-mascara="666-666-6666"  ->  6 = un dígito, X = una letra o número
// data-mascara="DD/MM/AAAA"    ->  fecha: D, M y A son dígitos
// Cualquier otro carácter de la máscara (/ - espacio) se escribe solo.
const espaciosMascara = {
    "6": /[0-9]/,
    "D": /[0-9]/,
    "M": /[0-9]/,
    "A": /[0-9]/,
    "X": /[A-Za-z0-9ÁÉÍÓÚÜÑáéíóúüñ]/
};

function aplicarMascara(valor, mascara) {
    const separadores = mascara.split("").filter(c => !espaciosMascara[c]);
    const caracteres = valor.split("").filter(c => !separadores.includes(c));

    let resultado = "";
    let i = 0;

    for (const espacio of mascara) {
        if (i >= caracteres.length) {
            break;
        }

        const permitido = espaciosMascara[espacio];

        if (permitido) {
            // Salta los caracteres que no van en esta posición
            while (i < caracteres.length && !permitido.test(caracteres[i])) {
                i++;
            }

            if (i < caracteres.length) {
                resultado += caracteres[i];
                i++;
            }
        } else {
            // Separador: se agrega automáticamente
            resultado += espacio;
        }
    }

    return resultado;
}

function formatearCampo(campo) {
    const mascara = campo.getAttribute("data-mascara");
    const nuevo = aplicarMascara(campo.value, mascara);

    if (nuevo !== campo.value) {
        campo.value = nuevo;
    }
}

document.addEventListener("input", function (evento) {
    const campo = evento.target;

    if (campo.matches && campo.matches("input[data-mascara]")) {
        // Al borrar no se reformatea, para que la tecla Retroceso funcione normal
        if (evento.inputType && evento.inputType.startsWith("delete")) {
            return;
        }

        formatearCampo(campo);
    }
});

// Da formato a los datos que ya venían guardados (por ejemplo 7751234567 -> 775-123-4567)
document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("input[data-mascara]").forEach(formatearCampo);
});

// ===== Requisitos de la contraseña =====
// Cada regla de la lista <ul data-reglas-para="Password"> se palomea mientras se escribe.
const reglasContrasena = {
    largo: valor => valor.length >= 8,
    minuscula: valor => /[a-zñ]/.test(valor),
    mayuscula: valor => /[A-ZÑ]/.test(valor),
    numero: valor => /[0-9]/.test(valor),
    especial: valor => /[^A-Za-z0-9ÑñÁÉÍÓÚáéíóú]/.test(valor)
};

document.addEventListener("input", function (evento) {
    const campo = evento.target;

    if (!campo.id) {
        return;
    }

    const lista = document.querySelector(`[data-reglas-para="${campo.id}"]`);

    if (!lista) {
        return;
    }

    lista.querySelectorAll("[data-regla]").forEach(function (elemento) {
        const cumple = reglasContrasena[elemento.getAttribute("data-regla")](campo.value);
        const icono = elemento.querySelector("i");

        elemento.classList.toggle("fg-success", cumple);
        elemento.classList.toggle("fg-3", !cumple);
        icono.className = cumple ? "bi bi-check-circle-fill" : "bi bi-circle";
    });
});

// ===== Validación inmediata =====
// Si un campo ya tenía error, se vuelve a revisar mientras se escribe, pega o autocompleta.
// Así el mensaje desaparece antes de dar clic en "Guardar" y el botón no se mueve.
document.addEventListener("input", function (evento) {
    const campo = evento.target;

    if (!window.jQuery || !campo.form || !jQuery(campo.form).data("validator")) {
        return;
    }

    const conError = campo.getAttribute("aria-invalid") === "true";
    const confirmacion = campo.form.querySelector("[data-val-equalto]");

    if (conError) {
        jQuery(campo).valid();
    }

    // Al cambiar la contraseña, vuelve a revisar el campo "Confirmar contraseña"
    if (confirmacion && confirmacion !== campo && confirmacion.value && confirmacion.getAttribute("data-val-equalto-other")?.endsWith(campo.name)) {
        jQuery(confirmacion).valid();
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

// ---------- BTP-RNN-03 / BTP-RNN-04: revisión de archivos en el navegador ----------
// El servidor vuelve a revisar el contenido real; aquí solo se avisa antes de enviar.
function revisarArchivo(campo) {
    const maximo = Number(campo.getAttribute("data-tamanio-maximo"));
    const formatos = campo.getAttribute("data-formatos") || "";
    const permitidas = (campo.getAttribute("accept") || "")
        .split(",")
        .filter(function (parte) { return parte.startsWith("."); });

    if (campo.files.length === 0) {
        return "Selecciona un archivo " + formatos + ".";
    }

    const archivo = campo.files[0];
    const punto = archivo.name.lastIndexOf(".");
    const extension = punto >= 0 ? archivo.name.substring(punto).toLowerCase() : "";

    if (permitidas.length > 0 && !permitidas.includes(extension)) {
        return "Formato no permitido (" + (extension || "sin extensión") + "). Solo se acepta " + formatos + ".";
    }

    if (maximo && archivo.size > maximo) {
        const megas = function (bytes) { return (bytes / 1048576).toFixed(1).replace(".0", "") + " MB"; };
        return "El archivo pesa " + megas(archivo.size) + " y el máximo permitido es " + megas(maximo) + ".";
    }

    return "";
}

function mostrarErrorArchivo(campo, mensaje) {
    const destino = campo.form?.querySelector("[data-valmsg-for='" + campo.name + "']");

    if (destino) {
        destino.textContent = mensaje;
        destino.className = mensaje ? "field-validation-error" : "field-validation-valid";
    }

    campo.classList.toggle("input-validation-error", mensaje !== "");
}

document.addEventListener("change", function (evento) {
    const campo = evento.target;

    if (campo.matches("input[type=file][data-tamanio-maximo]")) {
        mostrarErrorArchivo(campo, revisarArchivo(campo));
    }
});

document.addEventListener("submit", function (evento) {
    const campos = evento.target.querySelectorAll("input[type=file][data-tamanio-maximo]");
    let hayError = false;

    campos.forEach(function (campo) {
        const mensaje = revisarArchivo(campo);
        mostrarErrorArchivo(campo, mensaje);
        hayError = hayError || mensaje !== "";
    });

    if (hayError) {
        evento.preventDefault();
        evento.stopImmediatePropagation();
    }
}, true);

// ---------- BTP-RNN-07: cierre de sesión por inactividad ----------
// A los 14 minutos sin actividad avisa; a los 15 cierra la sesión y manda a Iniciar sesión.
// La actividad se comparte entre pestañas (localStorage) para no cerrar la sesión si se usa otra pestaña.
(function () {
    const minutos = Number(document.body.getAttribute("data-sesion-minutos"));

    if (!minutos) {
        return;
    }

    const minutosAviso = Number(document.body.getAttribute("data-sesion-aviso")) || minutos - 1;
    const llave = "btp-ultima-actividad";
    const dialogo = document.getElementById("dialogoSesion");
    let ultimaRenovacion = Date.now();

    function leerUltimaActividad() {
        try {
            return Number(localStorage.getItem(llave)) || ultimaRenovacion;
        } catch (error) {
            return ultimaRenovacion;
        }
    }

    function guardarActividad() {
        try {
            localStorage.setItem(llave, String(Date.now()));
        } catch (error) {
            // Sin almacenamiento disponible: se usa solo el tiempo de esta pestaña
        }
    }

    // Avisa al servidor que la persona sigue aquí (como mucho una vez por minuto)
    function renovarSesion() {
        if (Date.now() - ultimaRenovacion < 60000) {
            return;
        }

        ultimaRenovacion = Date.now();
        fetch("/Cuenta/MantenerSesion", { credentials: "same-origin", cache: "no-store" }).catch(function () { });
    }

    function hayActividad() {
        guardarActividad();
        renovarSesion();

        if (dialogo?.open) {
            dialogo.close();
        }
    }

    ["click", "keydown", "input", "scroll", "touchstart"].forEach(function (evento) {
        document.addEventListener(evento, hayActividad, { passive: true });
    });

    dialogo?.querySelector("[data-sesion='seguir']")?.addEventListener("click", function () {
        ultimaRenovacion = 0;
        hayActividad();
    });

    guardarActividad();

    setInterval(function () {
        const minutosSinActividad = (Date.now() - leerUltimaActividad()) / 60000;

        if (minutosSinActividad >= minutos) {
            window.location.href = "/Cuenta/SesionExpirada";
        } else if (minutosSinActividad >= minutosAviso && dialogo && !dialogo.open) {
            dialogo.showModal();
        }
    }, 5000);
})();

// ---------- BTP-RNN-09: borradores de formularios largos ----------
// Mientras se escribe, guarda el formulario en sessionStorage. Si el envío falla por conexión,
// al volver se restauran los datos. Nunca guarda contraseñas ni archivos.
(function () {
    const prefijo = "btp-borrador:";

    function leer(llave) {
        try {
            return JSON.parse(sessionStorage.getItem(prefijo + llave) || "null");
        } catch (error) {
            return null;
        }
    }

    function guardar(llave, datos) {
        try {
            sessionStorage.setItem(prefijo + llave, JSON.stringify(datos));
        } catch (error) {
            // Almacenamiento lleno o bloqueado: no se guarda borrador
        }
    }

    function borrar(llave) {
        try {
            sessionStorage.removeItem(prefijo + llave);
        } catch (error) {
            // Nada que hacer
        }
    }

    function camposGuardables(formulario) {
        return Array.from(formulario.elements).filter(function (campo) {
            return campo.name
                && !campo.disabled
                && campo.type !== "password"
                && campo.type !== "file"
                && campo.type !== "hidden"
                && campo.type !== "submit"
                && campo.type !== "button";
        });
    }

    function leerFormulario(formulario) {
        const valores = {};

        camposGuardables(formulario).forEach(function (campo) {
            if (campo.type === "checkbox" || campo.type === "radio") {
                valores[campo.name] = valores[campo.name] || [];

                if (campo.checked) {
                    valores[campo.name].push(campo.value);
                }
            } else {
                valores[campo.name] = campo.value;
            }
        });

        return valores;
    }

    // Devuelve true si algún campo cambió
    function restaurar(formulario, valores) {
        let cambio = false;

        camposGuardables(formulario).forEach(function (campo) {
            if (!(campo.name in valores)) {
                return;
            }

            if (campo.type === "checkbox" || campo.type === "radio") {
                const marcado = valores[campo.name].includes(campo.value);
                cambio = cambio || campo.checked !== marcado;
                campo.checked = marcado;
            } else if (campo.value !== valores[campo.name]) {
                campo.value = valores[campo.name];
                cambio = true;
            }
        });

        return cambio;
    }

    function mostrarAviso(formulario, llave, enviando) {
        const aviso = document.createElement("div");
        aviso.className = "alert theme-info mb-6";
        aviso.setAttribute("role", "status");
        aviso.innerHTML = '<i class="bi bi-cloud-check" aria-hidden="true"></i><div class="flex-grow-1"></div>';
        aviso.querySelector("div").textContent = enviando
            ? "No pudimos confirmar el envío (quizá se cortó la conexión). Recuperamos lo que habías escrito: revísalo y vuelve a enviarlo."
            : "Recuperamos lo que habías escrito sin enviar.";

        const descartar = document.createElement("button");
        descartar.type = "button";
        descartar.className = "btn-text theme-secondary btn-sm";
        descartar.textContent = "Descartar";
        descartar.addEventListener("click", function () {
            borrar(llave);
            window.location.reload();
        });
        aviso.appendChild(descartar);

        formulario.parentNode.insertBefore(aviso, formulario);
    }

    // 1. Borra los borradores de formularios que el servidor confirmó como enviados
    document.querySelectorAll("meta[name='btp-borrador-enviado']").forEach(function (meta) {
        borrar(meta.getAttribute("content"));
    });

    // 2. Restaura y vigila cada formulario con data-borrador
    document.querySelectorAll("form[data-borrador]").forEach(function (formulario) {
        const llave = formulario.getAttribute("data-borrador");
        const borrador = leer(llave);

        if (borrador?.valores && restaurar(formulario, borrador.valores)) {
            mostrarAviso(formulario, llave, borrador.enviando === true);
        }

        const actualizar = function () {
            guardar(llave, { valores: leerFormulario(formulario), enviando: false });
        };

        formulario.addEventListener("input", actualizar);
        formulario.addEventListener("change", actualizar);

        formulario.addEventListener("submit", function () {
            guardar(llave, { valores: leerFormulario(formulario), enviando: true });
        });
    });
})();
