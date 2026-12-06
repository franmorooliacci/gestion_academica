using GestionAcademica.Application.Models;

namespace GestionAcademica.Application.Interfaces;

/// <summary>
/// Genera el PDF de un acta de examen a partir de un modelo ya armado. La
/// implementación concreta vive en Infrastructure/FileStorage (QuestPDF).
/// </summary>
public interface IActaExamenPdfGenerator
{
    byte[] Generar(ActaExamenPdfModel model);
}
