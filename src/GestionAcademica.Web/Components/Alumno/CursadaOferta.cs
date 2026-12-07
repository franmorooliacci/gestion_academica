using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Web.Components.Alumno;

/// <summary>
/// Comisión ofrecida al alumno que cumple todas las condiciones para inscribirse:
/// período abierto, materia habilitada por correlatividades y sin cursada vigente.
/// </summary>
public sealed record CursadaOferta(
    int IdComision,
    int IdInscripcionCarrera,
    string MateriaNombre,
    string CarreraNombre,
    string ComisionCodigo,
    Turno Turno,
    ModalidadDictado Modalidad,
    string PeriodoNombre,
    int IdCarrera,
    int IdPeriodo,
    int IdMateria,
    short AnioEnCarrera);
