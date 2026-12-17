using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.GestionAcademica;

// La identidad de estos casos de uso sale siempre del token (Solicitante). No existe
// un parámetro con el id de otra persona, así que el cliente no puede pedir datos ajenos.

public sealed record GetMiPersonaQuery(Solicitante Solicitante) : IRequest<PersonaDto>;

public sealed class GetMiPersonaQueryHandler : IRequestHandler<GetMiPersonaQuery, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public GetMiPersonaQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<PersonaDto> Handle(GetMiPersonaQuery request, CancellationToken ct)
        => PersonaMapper.LoadDtoAsync(_db, request.Solicitante.IdPersona, ct);
}

/// <summary>
/// Edición de los datos propios. No acepta username, roles ni estado: el servidor
/// conserva el username almacenado y no permite modificar roles ni darse de baja.
/// </summary>
public sealed record UpdateMiPersonaCommand(Solicitante Solicitante, ActualizarPerfilRequest Request)
    : IRequest<PersonaDto>;

public sealed class UpdateMiPersonaCommandHandler : IRequestHandler<UpdateMiPersonaCommand, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public UpdateMiPersonaCommandHandler(IApplicationDbContext db) => _db = db;

    public Task<PersonaDto> Handle(UpdateMiPersonaCommand command, CancellationToken ct)
        => PersonaReglas.ActualizarPerfilAsync(_db, command.Solicitante.IdPersona, command.Request, ct);
}

/// <summary>
/// Estado académico del propio alumno: una vista acotada del expediente, sin
/// asignaciones docentes ni datos de terceros, con estadísticas por carrera.
/// </summary>
public sealed record GetMiEstadoAcademicoQuery(Solicitante Solicitante) : IRequest<EstadoAcademicoDto>;

public sealed class GetMiEstadoAcademicoQueryHandler
    : IRequestHandler<GetMiEstadoAcademicoQuery, EstadoAcademicoDto>
{
    private readonly IApplicationDbContext _db;
    public GetMiEstadoAcademicoQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<EstadoAcademicoDto> Handle(
        GetMiEstadoAcademicoQuery request, CancellationToken ct)
    {
        // Reutiliza el armado del expediente y el resumen calculado con las reglas de
        // dominio. La consulta es de titularidad propia, nunca del expediente ajeno.
        var perfil = await new GetPersonaPerfilQueryHandler(_db).Handle(
            new GetPersonaPerfilQuery(request.Solicitante.IdPersona, request.Solicitante), ct);

        var resumen = new EstadoAcademicoResumenDto(
            perfil.Resumen.InscripcionesActivas,
            perfil.Resumen.MateriasRegularizadas,
            perfil.Resumen.MateriasAprobadas,
            perfil.Resumen.FinalesAprobados,
            perfil.Resumen.PromedioAprobadas,
            perfil.Resumen.PromedioGeneral);

        var inscripciones = await _db.InscripcionesCarrera.AsNoTracking()
            .Include(ic => ic.Carrera)
            .Where(ic => ic.IdPersona == request.Solicitante.IdPersona)
            .OrderBy(ic => ic.FechaInscripcion)
            .ToListAsync(ct);

        var estadisticas = new List<EstadisticaCarreraDto>(inscripciones.Count);
        foreach (var inscripcion in inscripciones)
        {
            // Se usa el mismo clasificador del avance para que los conteos coincidan
            // exactamente con la pestaña "Avance en la Carrera".
            var avance = await AvanceCarreraBuilder.BuildAsync(_db, inscripcion, ct);
            var notasCarrera = perfil.Notas
                .Where(n => n.IdCarrera == inscripcion.IdCarrera && n.Nota is not null)
                .ToList();
            var promedioGeneral = notasCarrera.Count > 0
                ? Math.Round(notasCarrera.Average(n => n.Nota!.Value), 2)
                : (decimal?)null;

            var esActiva = inscripcion.Estado == EstadoInscripcionCarrera.Activa;
            estadisticas.Add(new EstadisticaCarreraDto(
                inscripcion.IdInscripcionCarrera,
                inscripcion.IdCarrera,
                inscripcion.Carrera?.Nombre ?? string.Empty,
                avance.Materias.Count(m => m.Estado == EstadoMateria.Aprobada),
                avance.Materias.Count(m => m.Estado == EstadoMateria.Regular),
                avance.Materias.Count(m => m.Estado == EstadoMateria.Cursando),
                avance.Materias.Count(m => m.Estado == EstadoMateria.Libre),
                esActiva ? avance.Materias.Count(m => m.Estado == EstadoMateria.Habilitada) : null,
                esActiva ? avance.Materias.Count(m => m.Estado == EstadoMateria.NoHabilitada) : null,
                promedioGeneral));
        }

        return new EstadoAcademicoDto(
            resumen,
            perfil.InscripcionesCarrera,
            perfil.Cursadas,
            perfil.Notas)
        {
            EstadisticasCarrera = estadisticas,
        };
    }
}

/// <summary>
/// Avance del propio alumno sobre el plan de cada carrera activa: estado por materia y
/// correlativas pendientes. Se arma con las mismas reglas de dominio que el resto del
/// sistema, sin duplicar lógica en el cliente.
/// </summary>
public sealed record GetMiAvanceQuery(Solicitante Solicitante)
    : IRequest<IReadOnlyList<AvanceCarreraDto>>;

public sealed class GetMiAvanceQueryHandler
    : IRequestHandler<GetMiAvanceQuery, IReadOnlyList<AvanceCarreraDto>>
{
    private readonly IApplicationDbContext _db;
    public GetMiAvanceQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<AvanceCarreraDto>> Handle(
        GetMiAvanceQuery request, CancellationToken ct)
    {
        var inscripciones = await _db.InscripcionesCarrera.AsNoTracking()
            .Include(ic => ic.Carrera)
            .Where(ic => ic.IdPersona == request.Solicitante.IdPersona
                         && ic.Estado == EstadoInscripcionCarrera.Activa)
            .OrderBy(ic => ic.Carrera.Nombre)
            .ToListAsync(ct);

        var resultado = new List<AvanceCarreraDto>(inscripciones.Count);
        foreach (var inscripcion in inscripciones)
            resultado.Add(await AvanceCarreraBuilder.BuildAsync(_db, inscripcion, ct));

        return resultado;
    }
}
