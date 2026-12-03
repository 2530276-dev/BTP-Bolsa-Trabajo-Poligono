// Arma el PDF del reporte mensual en el navegador (jsPDF + AutoTable) y lo descarga.
// Los datos vienen en <script type="application/json" id="datosReporte">.

(function () {
    const boton = document.getElementById("descargarPdf");
    const fuente = document.getElementById("datosReporte");

    if (!boton || !fuente) {
        return;
    }

    // Colores de la marca BTP
    const VERDE = [105, 28, 50]; // guinda institucional (#691C32); el nombre se conserva
    const VERDE_CLARO = [246, 231, 235]; // guinda claro (#F6E7EB)
    const GRIS = [94, 80, 83]; // texto secundario (#5E5053)
    const TEXTO = [35, 25, 28]; // texto principal (#23191C)

    const MARGEN = 15;

    boton.addEventListener("click", function () {
        const datos = JSON.parse(fuente.textContent);
        const { jsPDF } = window.jspdf;
        const doc = new jsPDF({ unit: "mm", format: "letter" });
        const ancho = doc.internal.pageSize.getWidth();

        let y = encabezado(doc, datos, ancho);
        y = indicadores(doc, datos, y);
        y = graficaPorDia(doc, datos, y, ancho);
        y = tablasDelMes(doc, datos, y);
        actividad(doc, datos, y);
        piePagina(doc, datos, ancho);

        doc.save(datos.archivo);
    });

    // ----- Encabezado con franja verde -----
    function encabezado(doc, datos, ancho) {
        doc.setFillColor(...VERDE);
        doc.rect(0, 0, ancho, 30, "F");

        doc.setTextColor(255, 255, 255);
        doc.setFont("helvetica", "bold");
        doc.setFontSize(18);
        doc.text("Reporte mensual · " + datos.mes, MARGEN, 14);

        doc.setFont("helvetica", "normal");
        doc.setFontSize(10);
        doc.text("BTP Bolsa de Trabajo Polígono · Centro de Desarrollo Comunitario Polígono Guadalupe, Tulancingo, Hgo.", MARGEN, 22);

        return 40;
    }

    // ----- Indicadores comparados con el mes anterior -----
    function indicadores(doc, datos, y) {
        titulo(doc, "Indicadores del mes", y);

        const filas = datos.indicadores.map(function (i) {
            const diferencia = i.actual - i.anterior;
            const texto = diferencia > 0 ? "+" + diferencia : String(diferencia);

            return [
                i.detalle ? i.titulo + "\n" + i.detalle : i.titulo,
                i.actual,
                i.anterior,
                diferencia === 0 ? "Igual" : texto
            ];
        });

        window.autoTable(doc, {
            startY: y + 3,
            head: [["Indicador", "Este mes", "Mes anterior", "Diferencia"]],
            body: filas,
            theme: "grid",
            margin: { left: MARGEN, right: MARGEN },
            headStyles: { fillColor: VERDE, textColor: 255 },
            styles: { fontSize: 10, textColor: TEXTO, cellPadding: 2.5 },
            columnStyles: {
                1: { halign: "center", fontStyle: "bold" },
                2: { halign: "center" },
                3: { halign: "center" }
            },
            didParseCell: function (celda) {
                // Verde si subió, rojo si bajó
                if (celda.section === "body" && celda.column.index === 3) {
                    const valor = String(celda.cell.raw);

                    if (valor.startsWith("+")) {
                        celda.cell.styles.textColor = [21, 128, 61];
                    } else if (valor.startsWith("-")) {
                        celda.cell.styles.textColor = [185, 28, 28];
                    }
                }
            }
        });

        return doc.lastAutoTable.finalY + 10;
    }

    // ----- Gráfica de barras: postulaciones por día -----
    function graficaPorDia(doc, datos, y, ancho) {
        const alto = 45;

        if (y + alto + 20 > doc.internal.pageSize.getHeight() - 20) {
            doc.addPage();
            y = 20;
        }

        titulo(doc, "Postulaciones por día", y);

        const dias = datos.postulacionesPorDia;
        const total = dias.reduce(function (suma, valor) { return suma + valor; }, 0);
        const maximo = Math.max(1, ...dias);
        const inicioY = y + 5;
        const base = inicioY + alto;
        const anchoGrafica = ancho - MARGEN * 2;
        const anchoColumna = anchoGrafica / dias.length;

        // Fondo y línea base
        doc.setFillColor(...VERDE_CLARO);
        doc.rect(MARGEN, inicioY, anchoGrafica, alto, "F");
        doc.setDrawColor(...GRIS);
        doc.line(MARGEN, base, MARGEN + anchoGrafica, base);

        doc.setFontSize(7);
        doc.setTextColor(...GRIS);

        dias.forEach(function (valor, indice) {
            const x = MARGEN + indice * anchoColumna;

            if (valor > 0) {
                const altura = (valor / maximo) * (alto - 8);
                doc.setFillColor(...VERDE);
                doc.rect(x + anchoColumna * 0.15, base - altura, anchoColumna * 0.7, altura, "F");
                doc.text(String(valor), x + anchoColumna / 2, base - altura - 1.5, { align: "center" });
            }

            const dia = indice + 1;
            if (dia === 1 || dia % 5 === 0) {
                doc.text(String(dia), x + anchoColumna / 2, base + 4, { align: "center" });
            }
        });

        doc.setFontSize(9);
        doc.text(total === 0 ? "No hubo postulaciones en este mes." : "Total del mes: " + total + (total === 1 ? " postulación" : " postulaciones"), MARGEN, base + 10);

        return base + 18;
    }

    // ----- Categorías y vacantes más solicitadas -----
    function tablasDelMes(doc, datos, y) {
        y = espacio(doc, y);
        titulo(doc, "Postulaciones por taller", y);

        window.autoTable(doc, {
            startY: y + 3,
            head: [["Taller", "Postulaciones"]],
            body: datos.categorias.length
                ? datos.categorias.map(function (c) { return [c.nombre, c.total]; })
                : [["Sin datos en este mes", ""]],
            theme: "striped",
            margin: { left: MARGEN, right: MARGEN },
            headStyles: { fillColor: VERDE, textColor: 255 },
            styles: { fontSize: 10, textColor: TEXTO },
            columnStyles: { 1: { halign: "center", cellWidth: 35 } }
        });

        y = espacio(doc, doc.lastAutoTable.finalY + 10);
        titulo(doc, "Vacantes más solicitadas", y);

        window.autoTable(doc, {
            startY: y + 3,
            head: [["Vacante", "Empresa", "Postulaciones"]],
            body: datos.vacantes.length
                ? datos.vacantes.map(function (v) { return [v.titulo, v.empresa, v.total]; })
                : [["Sin postulaciones en este mes", "", ""]],
            theme: "striped",
            margin: { left: MARGEN, right: MARGEN },
            headStyles: { fillColor: VERDE, textColor: 255 },
            styles: { fontSize: 10, textColor: TEXTO },
            columnStyles: { 2: { halign: "center", cellWidth: 35 } }
        });

        return doc.lastAutoTable.finalY + 10;
    }

    // ----- Bitácora de actividad -----
    function actividad(doc, datos, y) {
        y = espacio(doc, y);
        titulo(doc, "Actividad del mes (" + datos.actividad.length + ")", y);

        window.autoTable(doc, {
            startY: y + 3,
            head: [["Fecha", "Tipo", "Qué pasó"]],
            body: datos.actividad.length
                ? datos.actividad.map(function (e) { return [e.fecha, e.tipo, e.descripcion]; })
                : [["", "", "No hubo actividad registrada en este mes."]],
            theme: "striped",
            rowPageBreak: "avoid",
            margin: { left: MARGEN, right: MARGEN, bottom: 20 },
            headStyles: { fillColor: VERDE, textColor: 255 },
            styles: { fontSize: 9, textColor: TEXTO, cellPadding: 2 },
            columnStyles: {
                0: { cellWidth: 30 },
                1: { cellWidth: 28, fontStyle: "bold" }
            }
        });
    }

    // ----- Pie de página en todas las hojas -----
    function piePagina(doc, datos, ancho) {
        const paginas = doc.getNumberOfPages();
        const alto = doc.internal.pageSize.getHeight();

        for (let pagina = 1; pagina <= paginas; pagina++) {
            doc.setPage(pagina);
            doc.setDrawColor(220, 224, 228);
            doc.line(MARGEN, alto - 13, ancho - MARGEN, alto - 13);
            doc.setFontSize(8);
            doc.setTextColor(...GRIS);
            doc.text("Generado el " + datos.generado + " · BTP Bolsa de Trabajo Polígono", MARGEN, alto - 8);
            doc.text("Página " + pagina + " de " + paginas, ancho - MARGEN, alto - 8, { align: "right" });
        }
    }

    // Si un título quedaría solo al final de la hoja, empieza en una hoja nueva
    function espacio(doc, y) {
        if (y > doc.internal.pageSize.getHeight() - 45) {
            doc.addPage();
            return 20;
        }

        return y;
    }

    function titulo(doc, texto, y) {
        doc.setFont("helvetica", "bold");
        doc.setFontSize(12);
        doc.setTextColor(...VERDE);
        doc.text(texto, MARGEN, y);
        doc.setFont("helvetica", "normal");
    }
})();
