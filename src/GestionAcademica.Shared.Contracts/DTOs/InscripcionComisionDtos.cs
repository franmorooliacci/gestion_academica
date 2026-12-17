using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Shared.Contracts.DTOs;

public sealed record InscripcionComisionDto(
    int Id,
    int IdInscripcionCarrera,
    int IdComision,
    string ComisionCodigo,
    string MateriaNombre,
    string PersonaNombre,
    EstadoInscripcionComision Estado,
    CondicionCursada? Condicion,
    DateTime FechaInscripcion,
    int IdMateria,
    int IdCarrera,
    string CarreraNombre,
    string PersonaDni,
    int IdPeriodo,
    short? PeriodoAnio,
    TipoPeriodo? PeriodoTipo,
    bool PuedeEditarCondicion = false);

public sealed record CrearInscripcionComisionRequest(int IdInscripcionCarrera, int IdComision);

/// <summary>Carga de condición de cursada por parte del profesor.</summary>
public sealed record ActualizarCondicionRequest(CondicionCursada Condicion);

/// <summary>Guardado atómico de las condiciones modificadas de una comisión.</summary>
public sealed record ActualizarCondicionesRequest(IReadOnlyList<ActualizarCondicionItem> Items);

public sealed record ActualizarCondicionItem(int IdInscripcionComision, CondicionCursada Condicion);
