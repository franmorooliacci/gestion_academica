namespace GestionAcademica.Shared.Contracts.DTOs;

/// <summary>
/// Estado académico del propio alumno autenticado. Es una vista acotada del expediente:
/// datos de la carrera, cursadas y notas, sin asignaciones docentes ni datos de terceros.
/// </summary>
public sealed record EstadoAcademicoDto(
    EstadoAcademicoResumenDto Resumen,
    IReadOnlyList<InscripcionCarreraDto> InscripcionesCarrera,
    IReadOnlyList<InscripcionComisionDto> Cursadas,
    IReadOnlyList<NotaFinalDto> Notas);

/// <summary>
/// Resumen académico calculado en el backend con las mismas reglas de dominio que el
/// resto del sistema (<c>EstadoAcademicoService</c>), para no duplicarlas en la web.
/// </summary>
public sealed record EstadoAcademicoResumenDto(
    int InscripcionesActivas,
    int MateriasRegularizadas,
    int MateriasAprobadas,
    int FinalesAprobados,
    decimal? PromedioAprobadas);
