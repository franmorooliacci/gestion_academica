using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Shared.Contracts.DTOs;

/// <summary>
/// Estado académico del propio alumno autenticado. Es una vista acotada del expediente:
/// datos de la carrera, cursadas y notas, sin asignaciones docentes ni datos de terceros.
/// </summary>
public sealed record EstadoAcademicoDto(
    EstadoAcademicoResumenDto Resumen,
    IReadOnlyList<InscripcionCarreraDto> InscripcionesCarrera,
    IReadOnlyList<InscripcionComisionDto> Cursadas,
    IReadOnlyList<NotaFinalDto> Notas)
{
    /// <summary>
    /// Estadísticas por inscripción a carrera. Es una propiedad con valor por defecto
    /// para tolerar respuestas de una API previa mientras se actualiza el backend.
    /// </summary>
    public IReadOnlyList<EstadisticaCarreraDto> EstadisticasCarrera { get; init; } = [];
}

/// <summary>
/// Resumen académico calculado en el backend con las mismas reglas de dominio que el
/// resto del sistema (<c>EstadoAcademicoService</c>), para no duplicarlas en la web.
/// </summary>
public sealed record EstadoAcademicoResumenDto(
    int InscripcionesActivas,
    int MateriasRegularizadas,
    int MateriasAprobadas,
    int FinalesAprobados,
    decimal? PromedioAprobadas,
    decimal? PromedioGeneral = null);

/// <summary>
/// Estadísticas de una inscripción a carrera concreta. Los conteos de materias salen de
/// la clasificación del plan con las mismas reglas que el avance; "Puede cursar" y
/// "Faltan correlativas" solo aplican a inscripciones activas.
/// </summary>
public sealed record EstadisticaCarreraDto(
    int IdInscripcionCarrera,
    int IdCarrera,
    string CarreraNombre,
    int MateriasAprobadas,
    int MateriasRegularizadas,
    int MateriasEnCurso,
    int MateriasLibres,
    int? PuedeCursar,
    int? FaltanCorrelativas,
    decimal? PromedioGeneral);

/// <summary>
/// Avance del alumno sobre el plan de una carrera: una fila por materia con su estado
/// (aprobada, regularizada, en curso, disponible o bloqueada) y sus correlatividades,
/// indicando cuáles ya cumple. Incluye materias inactivas en las que el alumno ya tiene
/// historial, marcadas con <see cref="MateriaAvanceDto.Activa"/> = false.
/// </summary>
public sealed record AvanceCarreraDto(
    int IdCarrera,
    string CarreraNombre,
    ResumenCarreraDto Resumen,
    IReadOnlyList<MateriaAvanceDto> Materias);

/// <summary>
/// Avance sobre el plan vigente (solo materias activas de la carrera).
/// </summary>
public sealed record ResumenCarreraDto(
    int TotalMaterias,
    int MateriasAprobadas,
    decimal PorcentajeAvance);

public sealed record MateriaAvanceDto(
    int IdMateria,
    string Codigo,
    string Nombre,
    short AnioEnCarrera,
    Cuatrimestre? Cuatrimestre,
    RegimenCursada RegimenCursada,
    bool Activa,
    EstadoMateria Estado,
    IReadOnlyList<CorrelatividadEstadoDto> Correlatividades);

public sealed record CorrelatividadEstadoDto(
    int IdMateriaRequisito,
    string MateriaRequisitoNombre,
    bool Cumple);
