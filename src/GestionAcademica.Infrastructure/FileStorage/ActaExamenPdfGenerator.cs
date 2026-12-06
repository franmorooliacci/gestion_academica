using GestionAcademica.Application.Interfaces;
using GestionAcademica.Application.Models;
using GestionAcademica.Shared.Contracts.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GestionAcademica.Infrastructure.FileStorage;

/// <summary>
/// Genera el acta de examen en PDF con QuestPDF. Mismo lenguaje visual que los
/// certificados: encabezado institucional, tabla de alumnos y pie con paginación.
/// </summary>
public sealed class ActaExamenPdfGenerator : IActaExamenPdfGenerator
{
    public byte[] Generar(ActaExamenPdfModel model)
    {
        var fechaGeneracion = model.FechaGeneracion.Kind == DateTimeKind.Utc
            ? model.FechaGeneracion.ToLocalTime()
            : model.FechaGeneracion;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2.2f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10.5f).FontColor(Colors.Grey.Darken3));

                page.Header().Element(container => Encabezado(container, fechaGeneracion));
                page.Content().PaddingVertical(16).Element(container => Contenido(container, model));
                page.Footer().Element(container => Pie(container, fechaGeneracion));
            });
        }).GeneratePdf();
    }

    private static void Encabezado(IContainer container, DateTime fechaGeneracion)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("GESTIÓN ACADÉMICA").FontSize(17).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().Text("Sistema de Gestión Académica").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                });

                row.ConstantItem(180).AlignRight().Column(col =>
                {
                    col.Item().Text("ACTA DE EXAMEN").FontSize(11).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().Text($"Emitido: {fechaGeneracion:dd/MM/yyyy HH:mm}")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                });
            });

            column.Item().PaddingTop(8).LineHorizontal(1.2f).LineColor(Colors.Blue.Darken3);
        });
    }

    private static void Pie(IContainer container, DateTime fechaGeneracion)
    {
        container.Column(column =>
        {
            column.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
            column.Item().PaddingTop(4).Row(row =>
            {
                row.RelativeItem()
                    .Text($"Documento generado por el sistema académico el {fechaGeneracion:dd/MM/yyyy HH:mm}")
                    .FontSize(7.5f).FontColor(Colors.Grey.Darken2);

                row.ConstantItem(90).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(Colors.Grey.Darken2));
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        });
    }

    private static void Contenido(IContainer container, ActaExamenPdfModel model)
    {
        container.Column(column =>
        {
            column.Spacing(12);

            column.Item().AlignCenter().Text("ACTA DE EXAMEN")
                .FontSize(15).Bold().FontColor(Colors.Grey.Darken4);

            BloqueDatos(column, model);
            TablaAlumnos(column, model);
            Resumen(column, model);
        });
    }

    private static void BloqueDatos(ColumnDescriptor column, ActaExamenPdfModel model)
    {
        column.Item().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(10).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(110);
                columns.RelativeColumn();
            });

            FilaDato(table, "Materia", $"{model.MateriaCodigo} · {model.MateriaNombre}");
            FilaDato(table, "Carrera", model.CarreraNombre);
            FilaDato(table, "Fecha", model.FechaExamen.ToString("dd/MM/yyyy HH:mm"));
            FilaDato(table, "Aula", string.IsNullOrWhiteSpace(model.Aula) ? "A confirmar" : model.Aula!);
            if (model.PeriodoAnio.HasValue)
                FilaDato(table, "Período", $"{model.PeriodoAnio} · {EtiquetaPeriodo(model.PeriodoTipo)}");
            if (model.Docentes.Count > 0)
                FilaDato(table, "Docentes", string.Join("; ", model.Docentes));
        });
    }

    private static void FilaDato(TableDescriptor table, string etiqueta, string valor)
    {
        table.Cell().PaddingVertical(2).PaddingRight(8).Text(etiqueta).Bold().FontSize(9.5f)
            .FontColor(Colors.Grey.Darken2);
        table.Cell().PaddingVertical(2).Text(valor).FontSize(9.5f);
    }

    private static void TablaAlumnos(ColumnDescriptor column, ActaExamenPdfModel model)
    {
        if (model.Alumnos.Count == 0)
        {
            column.Item().PaddingVertical(8).Text("La mesa no registra alumnos inscriptos.")
                .Italic().FontColor(Colors.Grey.Darken1);
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(24);
                columns.RelativeColumn(3);
                columns.ConstantColumn(80);
                columns.ConstantColumn(80);
                columns.ConstantColumn(52);
            });

            table.Header(header =>
            {
                HeaderCell(header, "#");
                HeaderCell(header, "Alumno");
                HeaderCell(header, "DNI");
                HeaderCell(header, "Estado");
                HeaderCell(header, "Nota");
            });

            var indice = 1;
            foreach (var alumno in model.Alumnos)
            {
                BodyCell(table, indice.ToString(), alignRight: true);
                BodyCell(table, alumno.NombreCompleto, alignRight: false);
                BodyCell(table, alumno.Dni, alignRight: false);
                BodyCell(table, EtiquetaEstado(alumno.Estado), alignRight: false);
                BodyCell(table, alumno.Nota?.ToString("0.00") ?? "-", alignRight: true);
                indice++;
            }
        });
    }

    private static void Resumen(ColumnDescriptor column, ActaExamenPdfModel model)
    {
        var presentes = model.Alumnos.Count(a => a.Estado == EstadoInscripcionExamen.Presente);
        var ausentes = model.Alumnos.Count(a => a.Estado == EstadoInscripcionExamen.Ausente);
        var sinCerrar = model.Alumnos.Count(a => a.Estado == EstadoInscripcionExamen.Inscripto);

        column.Item().PaddingTop(6).Text(text =>
        {
            text.DefaultTextStyle(x => x.FontSize(9.5f));
            text.Span("Total de inscriptos: ").Bold();
            text.Span($"{model.Alumnos.Count}   ");
            text.Span("Presentes: ").Bold().FontColor(Colors.Green.Darken2);
            text.Span($"{presentes}   ");
            text.Span("Ausentes: ").Bold().FontColor(Colors.Red.Darken2);
            text.Span($"{ausentes}   ");
            text.Span("Sin cerrar: ").Bold().FontColor(Colors.Orange.Darken2);
            text.Span($"{sinCerrar}");
        });
    }

    private static void HeaderCell(TableCellDescriptor header, string texto)
    {
        header.Cell().Background(Colors.Blue.Darken3).PaddingVertical(4).PaddingHorizontal(4)
            .Text(texto).Bold().FontSize(8.5f).FontColor(Colors.White);
    }

    private static void BodyCell(TableDescriptor table, string texto, bool alignRight)
    {
        var cell = table.Cell().BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(3).PaddingHorizontal(4);

        if (alignRight)
            cell.AlignRight().Text(texto).FontSize(8.5f);
        else
            cell.Text(texto).FontSize(8.5f);
    }

    private static string EtiquetaEstado(EstadoInscripcionExamen estado) => estado switch
    {
        EstadoInscripcionExamen.Presente => "Presente",
        EstadoInscripcionExamen.Ausente => "Ausente",
        _ => "Sin cerrar",
    };

    private static string EtiquetaPeriodo(TipoPeriodo? tipo) => tipo switch
    {
        TipoPeriodo.PrimerCuatrimestre => "Primer cuatrimestre",
        TipoPeriodo.SegundoCuatrimestre => "Segundo cuatrimestre",
        TipoPeriodo.Anual => "Anual",
        _ => string.Empty,
    };
}
