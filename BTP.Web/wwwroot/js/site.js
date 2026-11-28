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
