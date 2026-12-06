using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Application.Models;

/// <summary>
/// Modelo con los datos que se imprimen en el acta de un examen. Se arma en la capa
/// Application a partir de las entidades y lo consume el generador de PDF.
/// </summary>
public sealed record ActaExamenPdfModel(
    string MateriaCodigo,
    string MateriaNombre,
    string CarreraNombre,
    DateTime FechaExamen,
    string? Aula,
    short? PeriodoAnio,
    TipoPeriodo? PeriodoTipo,
    IReadOnlyList<string> Docentes,
    DateTime FechaGeneracion,
    IReadOnlyList<ActaExamenAlumnoPdf> Alumnos);

public sealed record ActaExamenAlumnoPdf(
    string NombreCompleto,
    string Dni,
    EstadoInscripcionExamen Estado,
    decimal? Nota);
