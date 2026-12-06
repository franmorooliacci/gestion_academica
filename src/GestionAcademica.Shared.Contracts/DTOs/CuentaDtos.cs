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

/// <summary>
/// Avance del alumno sobre el plan de una carrera: una fila por materia con su estado
/// (aprobada, regularizada, en curso, disponible o bloqueada) y, si está bloqueada, los
/// requisitos de correlatividad pendientes. Incluye materias inactivas en las que el
/// alumno ya tiene historial, marcadas con <see cref="MateriaAvanceDto.Activa"/> = false.
/// </summary>
public sealed record AvanceCarreraDto(
    int IdCarrera,
    string CarreraNombre,
    IReadOnlyList<MateriaAvanceDto> Materias);

public sealed record MateriaAvanceDto(
    int IdMateria,
    string Codigo,
    string Nombre,
    short AnioEnCarrera,
    RegimenCursada RegimenCursada,
    bool Activa,
    EstadoMateria Estado,
    IReadOnlyList<RequisitoPendienteDto> RequisitosPendientes);

public sealed record RequisitoPendienteDto(
    int IdMateriaRequisito,
    string MateriaRequisitoNombre,
    TipoRequisito TipoRequisito);
