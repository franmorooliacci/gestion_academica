using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Shared.Contracts.DTOs;

public sealed record PersonaDto(
    int Id,
    string Nombre,
    string Apellido,
    string Dni,
    Sexo Sexo,
    DateOnly FechaNacimiento,
    string? Telefono,
    string? Domicilio,
    string Email,
    string Username,
    bool Activo,
    IReadOnlyList<RolDto> Roles,
    IReadOnlyList<CarreraActivaDto> Carreras)
{
    public string NombreCompleto => $"{Apellido}, {Nombre}";
}

public sealed record CrearPersonaRequest(
    string Nombre,
    string Apellido,
    string Dni,
    Sexo Sexo,
    DateOnly FechaNacimiento,
    string? Telefono,
    string? Domicilio,
    string Email,
    string Username,
    string Password,
    IReadOnlyList<int>? IdsRoles);

public sealed record ActualizarPersonaRequest(
    string Nombre,
    string Apellido,
    string Dni,
    Sexo Sexo,
    DateOnly FechaNacimiento,
    string? Telefono,
    string? Domicilio,
    string Email,
    string Username,
    IReadOnlyList<int>? IdsRoles,
    bool? Activo = null);

/// <summary>
/// Edición de los datos personales propios. No incluye username ni roles/estado:
/// el servidor conserva el nombre de usuario almacenado.
/// </summary>
public sealed record ActualizarPerfilRequest(
    string Nombre,
    string Apellido,
    string Dni,
    Sexo Sexo,
    DateOnly FechaNacimiento,
    string? Telefono,
    string? Domicilio,
    string Email);

/// <summary>
/// Expediente completo de una persona: datos, resumen académico/laboral, inscripciones
/// a carrera, cursadas, notas de examen y asignaciones docentes. Se arma en el backend
/// para que el cliente no tenga que correlacionar varias colecciones ni recalcular reglas.
/// </summary>
public sealed record PersonaPerfilDto(
    PersonaDto Persona,
    PersonaPerfilResumenDto Resumen,
    IReadOnlyList<InscripcionCarreraDto> InscripcionesCarrera,
    IReadOnlyList<InscripcionComisionDto> Cursadas,
    IReadOnlyList<NotaFinalDto> Notas,
    IReadOnlyList<AsignacionDocenteDto> AsignacionesDocentes);

/// <summary>
/// Resumen del expediente calculado en el backend con las mismas reglas de dominio que
/// el resto del sistema (<c>EstadoAcademicoService</c>), para no duplicarlas en el cliente.
/// </summary>
public sealed record PersonaPerfilResumenDto(
    int InscripcionesActivas,
    int MateriasRegularizadas,
    int MateriasAprobadas,
    int FinalesAprobados,
    decimal? PromedioAprobadas,
    int AsignacionesActivas,
    decimal? PromedioGeneral = null);

/// <summary>Nota de un final rendido: materia, fecha del examen, estado y nota.</summary>
public sealed record NotaFinalDto(
    int Id,
    int IdExamen,
    int IdMateria,
    int IdCarrera,
    string MateriaNombre,
    string CarreraNombre,
    DateTime FechaExamen,
    EstadoInscripcionExamen Estado,
    decimal? Nota,
    CondicionCursada Condicion);
