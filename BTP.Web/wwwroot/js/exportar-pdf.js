// BTP-RI-05: pide al servidor la tabla filtrada y la convierte en PDF (jsPDF + AutoTable)

(function () {
    const VERDE = [105, 28, 50]; // guinda institucional (#691C32); el nombre se conserva
    const GRIS = [94, 80, 83]; // texto secundario (#5E5053)
    const TEXTO = [35, 25, 28]; // texto principal (#23191C)
    const MARGEN = 12;

    document.querySelectorAll("form[data-exportacion] [data-exportar-pdf]").forEach(function (boton) {
        boton.addEventListener("click", async function () {
            const formulario = boton.closest("form");
            const textoOriginal = boton.innerHTML;

            boton.disabled = true;
            boton.textContent = "Generando…";

            try {
                const respuesta = await fetch("/Admin/Exportaciones/Datos", {
                    method: "POST",
                    body: new FormData(formulario),
                    credentials: "same-origin"
                });

                const datos = await respuesta.json();

                if (!respuesta.ok) {
                    alertar(formulario, datos.error || "No se pudo generar el PDF.");
                    return;
                }

                generarPdf(datos);
            } catch (error) {
                alertar(formulario, "No se pudo generar el PDF. Revisa tu conexión e intenta de nuevo.");
            } finally {
                boton.disabled = false;
                boton.innerHTML = textoOriginal;
            }
        });
    });

    function alertar(formulario, mensaje) {
        let aviso = formulario.querySelector("[data-aviso-exportacion]");

        if (!aviso) {
            aviso = document.createElement("div");
            aviso.className = "alert theme-danger mb-0";
            aviso.setAttribute("role", "alert");
            aviso.setAttribute("data-aviso-exportacion", "");
            formulario.querySelector(".card-body").appendChild(aviso);
        }

        aviso.textContent = mensaje;
    }

    function generarPdf(datos) {
        const { jsPDF } = window.jspdf;
        const doc = new jsPDF({ unit: "mm", format: "letter", orientation: "landscape" });
        const ancho = doc.internal.pageSize.getWidth();
        const alto = doc.internal.pageSize.getHeight();

        // Encabezado
        doc.setFillColor(...VERDE);
        doc.rect(0, 0, ancho, 24, "F");
        doc.setTextColor(255, 255, 255);
        doc.setFont("helvetica", "bold");
        doc.setFontSize(16);
        doc.text("BTP · " + datos.titulo, MARGEN, 11);
        doc.setFont("helvetica", "normal");
        doc.setFontSize(9);
        doc.text(datos.periodo + " · Estatus: " + datos.estatus + " · " + datos.filas.length + " registros", MARGEN, 18);

        window.autoTable(doc, {
            startY: 30,
            head: [datos.columnas],
            body: datos.filas.length ? datos.filas : [[{ content: "No hay registros con esos filtros.", colSpan: datos.columnas.length }]],
            theme: "striped",
            rowPageBreak: "avoid",
            margin: { left: MARGEN, right: MARGEN, bottom: 16 },
            headStyles: { fillColor: VERDE, textColor: 255 },
            styles: { fontSize: 8, textColor: TEXTO, cellPadding: 1.8 }
        });

        // Pie de página
        const paginas = doc.getNumberOfPages();

        for (let pagina = 1; pagina <= paginas; pagina++) {
            doc.setPage(pagina);
            doc.setFontSize(8);
            doc.setTextColor(...GRIS);
            doc.text("Centro de Desarrollo Comunitario Polígono Guadalupe · Generado el " + datos.generado, MARGEN, alto - 7);
            doc.text("Página " + pagina + " de " + paginas, ancho - MARGEN, alto - 7, { align: "right" });
        }

        doc.save(datos.archivo);
    }
})();
