using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using GestionAcademica.Shared.Contracts.Serialization;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.GestionAcademica;

public sealed record GetInscripcionesComisionQuery(
    int? IdComision,
    int? IdInscripcionCarrera,
    Solicitante Solicitante) : IRequest<List<InscripcionComisionDto>>;

public sealed class GetInscripcionesComisionQueryHandler : IRequestHandler<GetInscripcionesComisionQuery, List<InscripcionComisionDto>>
{
    private readonly IApplicationDbContext _db;
    public GetInscripcionesComisionQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<InscripcionComisionDto>> Handle(GetInscripcionesComisionQuery request, CancellationToken ct)
    {
        var query = _db.InscripcionesComision.AsNoTracking()
            .Include(i => i.Comision).ThenInclude(c => c.Materia).ThenInclude(m => m.Carrera)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .Include(i => i.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .AsQueryable();

        if (request.Solicitante.EsAlumno)
        {
            var propias = await _db.InscripcionesCarrera.AsNoTracking()
                .Where(ic => ic.IdPersona == request.Solicitante.IdPersona)
                .Select(ic => ic.IdInscripcionCarrera)
                .ToListAsync(ct);

            if (request.IdInscripcionCarrera.HasValue && !propias.Contains(request.IdInscripcionCarrera.Value))
                throw new AccesoDenegadoException("No puede consultar inscripciones de otra persona.");

            query = query.Where(i => propias.Contains(i.IdInscripcionCarrera));
        }
        else if (request.Solicitante.EsProfesor)
        {
            var asignaciones = await _db.AsignacionesDocentes
                .VigentesDe(request.Solicitante.IdPersona)
                .Select(a => new { a.IdMateria, a.IdComision })
                .ToListAsync(ct);

            var materias = asignaciones.Where(a => a.IdComision == null)
                .Select(a => a.IdMateria).Distinct().ToList();
            var comisiones = asignaciones.Where(a => a.IdComision != null)
                .Select(a => a.IdComision!.Value).Distinct().ToList();

            if (request.IdComision.HasValue)
            {
                var comision = await _db.Comisiones.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.IdComision == request.IdComision.Value, ct)
                    ?? throw new NotFoundException($"comisión {request.IdComision.Value}");

                if (!materias.Contains(comision.IdMateria) && !comisiones.Contains(comision.IdComision))
                    throw new AccesoDenegadoException("No está asignado a la comisión solicitada.");
            }

            query = query.Where(i => materias.Contains(i.Comision.IdMateria) || comisiones.Contains(i.IdComision));
        }
        else if (!request.Solicitante.EsAdministrativo)
        {
            throw new AccesoDenegadoException("El rol activo no tiene acceso a las inscripciones a comisión.");
        }

        if (request.IdComision.HasValue)
            query = query.Where(i => i.IdComision == request.IdComision.Value);
        if (request.IdInscripcionCarrera.HasValue)
            query = query.Where(i => i.IdInscripcionCarrera == request.IdInscripcionCarrera.Value);

        var items = await query
            .OrderBy(i => i.FechaInscripcion)
            .ToListAsync(ct);

        return items.Select(ToDto).ToList();
    }

    internal static InscripcionComisionDto ToDto(InscripcionComision i)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var periodo = i.Comision?.Periodo;

        return new InscripcionComisionDto(
            i.IdInscripcionComision,
            i.IdInscripcionCarrera,
            i.IdComision,
            i.Comision?.Codigo ?? string.Empty,
            i.Comision?.Materia?.Nombre ?? string.Empty,
            i.InscripcionCarrera?.Persona is null ? string.Empty : i.InscripcionCarrera.Persona.NombreCompleto,
            i.Estado,
            i.Condicion,
            i.FechaInscripcion,
            i.Comision?.Materia?.IdMateria ?? 0,
            i.Comision?.Materia?.IdCarrera ?? 0,
            i.Comision?.Materia?.Carrera?.Nombre ?? string.Empty,
            i.InscripcionCarrera?.Persona?.Dni ?? string.Empty,
            i.Comision?.IdPeriodo ?? 0,
            periodo?.Anio,
            periodo?.Tipo,
            periodo is not null && PlazoEdicionService.PlazoVigente(hoy, periodo.FechaFin));
    }
}

public sealed record CreateInscripcionComisionCommand(CrearInscripcionComisionRequest Request, Solicitante Solicitante)
    : IRequest<InscripcionComisionDto>;

public sealed class CreateInscripcionComisionCommandHandler : IRequestHandler<CreateInscripcionComisionCommand, InscripcionComisionDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IInscripcionComisionService _service;

    public CreateInscripcionComisionCommandHandler(IApplicationDbContext db, IInscripcionComisionService service)
    {
        _db = db;
        _service = service;
    }

    public async Task<InscripcionComisionDto> Handle(CreateInscripcionComisionCommand command, CancellationToken ct)
    {
        var req = command.Request;

        var inscripcionCarrera = await _db.InscripcionesCarrera.AsNoTracking()
            .Include(ic => ic.Persona)
            .Include(ic => ic.Carrera)
            .FirstOrDefaultAsync(ic => ic.IdInscripcionCarrera == req.IdInscripcionCarrera, ct)
            ?? throw new NotFoundException($"inscripción a carrera {req.IdInscripcionCarrera}");

        if (inscripcionCarrera.IdPersona != command.Solicitante.IdPersona)
            throw new AccesoDenegadoException("No puede inscribir a otra persona en una comisión.");

        var comision = await _db.Comisiones.AsNoTracking()
            .Include(c => c.Materia)
            .Include(c => c.Periodo)
            .FirstOrDefaultAsync(c => c.IdComision == req.IdComision, ct)
            ?? throw new NotFoundException($"comisión {req.IdComision}");

        // La materia de la comisión debe pertenecer a la carrera del alumno.
        if (comision.Materia.IdCarrera != inscripcionCarrera.IdCarrera)
            throw new ReglaDeNegocioException("La comisión no pertenece a la carrera del alumno.");

        // El alumno debe tener el expediente activo y estar reinscripto para el año de la comisión.
        if (inscripcionCarrera.Estado != EstadoInscripcionCarrera.Activa)
            throw new ReglaDeNegocioException("El expediente del alumno no está activo.");

        if (inscripcionCarrera.AnioUltimaReinscripcion != comision.Periodo.Anio)
            throw new ReglaDeNegocioException(
                $"El alumno no está reinscripto para el año académico {comision.Periodo.Anio}. " +
                "Debe reinscribirse antes de anotarse en materias.");

        // Ventana de inscripción a comisiones.
        if (!comision.Periodo.InscripcionComisionesAbierta)
            throw new VentanaInscripcionCerradaException("la inscripción a comisiones del período está cerrada.");

        // El alta también vence el mismo día en que empieza el cursado.
        if (!VentanaInscripcionService.EstaAntesDelInicio(
                comision.Periodo.FechaInicio, DateOnly.FromDateTime(DateTime.Today)))
        {
            throw new VentanaInscripcionCerradaException(
                $"el plazo para anotarse venció al iniciar el cursado ({comision.Periodo.FechaInicio:dd/MM/yyyy}).");
        }

        // No se puede cursar una materia que ya está aprobada.
        var materiaAprobada = await _db.InscripcionesExamen.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(ie => ie.IdInscripcionCarrera == req.IdInscripcionCarrera
                         && ie.Examen.IdMateria == comision.IdMateria)
            .Where(EstadoAcademicoService.FinalAprobado)
            .AnyAsync(ct);

        if (materiaAprobada)
            throw new ReglaDeNegocioException($"Ya tenés aprobada {comision.Materia.Nombre}.");

        // No se puede tener dos comisiones vigentes de la misma materia en el mismo período.
        // Se acota al período para permitir volver a cursar la materia en un período posterior.
        var enOtraComision = await _db.InscripcionesComision.AsNoTracking()
            .Where(i => i.IdInscripcionCarrera == req.IdInscripcionCarrera
                        && i.Comision.IdMateria == comision.IdMateria
                        && i.Comision.IdPeriodo == comision.IdPeriodo
                        && i.IdComision != req.IdComision
                        && i.Estado != EstadoInscripcionComision.Baja)
            .AnyAsync(ct);

        if (enOtraComision)
            throw new ReglaDeNegocioException(
                $"Ya estás inscripto en otra comisión de {comision.Materia.Nombre}.");

        // Correlatividades de la materia: todas exigen la materia aprobada.
        await ValidarCorrelatividadesAsync(comision.IdMateria, inscripcionCarrera, ct);

        // Alta transaccional con bloqueo de cupo (SELECT ... FOR UPDATE).
        var inscripcion = await _service.InscribirAsync(req.IdInscripcionCarrera, req.IdComision, ct);

        return new InscripcionComisionDto(
            inscripcion.IdInscripcionComision,
            req.IdInscripcionCarrera,
            req.IdComision,
            comision.Codigo,
            comision.Materia.Nombre,
            inscripcionCarrera.Persona.NombreCompleto,
            inscripcion.Estado,
            inscripcion.Condicion,
            inscripcion.FechaInscripcion,
            comision.Materia.IdMateria,
            comision.Materia.IdCarrera,
            inscripcionCarrera.Carrera.Nombre,
            inscripcionCarrera.Persona.Dni,
            comision.IdPeriodo,
            comision.Periodo.Anio,
            comision.Periodo.Tipo,
            PlazoEdicionService.PlazoVigente(
                DateOnly.FromDateTime(DateTime.Today), comision.Periodo.FechaFin));
    }

    private async Task ValidarCorrelatividadesAsync(int idMateria, InscripcionCarrera inscripcionCarrera, CancellationToken ct)
    {
        // Ignora el soft delete para conservar el nombre de la materia requisito en el
        // mensaje de error aunque ya esté desactivada.
        var requisitos = await _db.Correlatividades.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(c => c.MateriaRequisito)
            .Where(c => c.IdMateria == idMateria)
            .ToListAsync(ct);

        if (requisitos.Count == 0)
            return;

        // Materias aprobadas (nota de final aprobatoria) por el alumno. Se ignoran los
        // filtros de soft delete: una mesa desactivada sigue contando para quien ya rindió.
        var aprobadas = await _db.InscripcionesExamen.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(ie => ie.IdInscripcionCarrera == inscripcionCarrera.IdInscripcionCarrera)
            .Where(EstadoAcademicoService.FinalAprobado)
            .Select(ie => ie.Examen.IdMateria)
            .ToHashSetAsync(ct);

        var incumplidas = CorrelatividadService.RequisitosIncumplidos(requisitos, aprobadas);
        if (incumplidas.Count > 0)
        {
            var primera = incumplidas[0];
            var nombre = primera.MateriaRequisito?.Nombre ?? primera.IdMateriaRequisito.ToString();
            throw new CorrelativaIncumplidaException(nombre);
        }
    }
}

public sealed record BajaInscripcionComisionCommand(int Id, Solicitante Solicitante) : IRequest<InscripcionComisionDto>;

public sealed class BajaInscripcionComisionCommandHandler : IRequestHandler<BajaInscripcionComisionCommand, InscripcionComisionDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IInscripcionComisionService _service;

    public BajaInscripcionComisionCommandHandler(IApplicationDbContext db, IInscripcionComisionService service)
    {
        _db = db;
        _service = service;
    }

    public async Task<InscripcionComisionDto> Handle(BajaInscripcionComisionCommand command, CancellationToken ct)
    {
        var actual = await _db.InscripcionesComision.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(i => i.InscripcionCarrera)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .FirstOrDefaultAsync(i => i.IdInscripcionComision == command.Id, ct)
            ?? throw new NotFoundException($"inscripción a comisión {command.Id}");

        if (actual.InscripcionCarrera.IdPersona != command.Solicitante.IdPersona)
            throw new AccesoDenegadoException("No puede darse de baja de una inscripción ajena.");

        // Solo se puede dar de baja mientras la inscripción a comisiones del período está abierta.
        if (!actual.Comision.Periodo.InscripcionComisionesAbierta)
            throw new VentanaInscripcionCerradaException("la inscripción a comisiones del período está cerrada.");

        // La baja vence el mismo día en que empieza el cursado.
        if (!VentanaInscripcionService.EstaAntesDelInicio(
                actual.Comision.Periodo.FechaInicio, DateOnly.FromDateTime(DateTime.Today)))
        {
            throw new VentanaInscripcionCerradaException(
                $"el plazo para darse de baja venció al iniciar el cursado ({actual.Comision.Periodo.FechaInicio:dd/MM/yyyy}).");
        }

        await _service.DarDeBajaAsync(command.Id, ct);

        var inscripcion = await _db.InscripcionesComision.AsNoTracking()
            .Include(i => i.Comision).ThenInclude(c => c.Materia).ThenInclude(m => m.Carrera)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .Include(i => i.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .FirstOrDefaultAsync(i => i.IdInscripcionComision == command.Id, ct)
            ?? throw new NotFoundException($"inscripción a comisión {command.Id}");

        return GetInscripcionesComisionQueryHandler.ToDto(inscripcion);
    }
}

public sealed record UpdateCondicionInscripcionComisionCommand(
    int Id,
    ActualizarCondicionRequest Request,
    Solicitante Solicitante) : IRequest<InscripcionComisionDto>;

public sealed class UpdateCondicionInscripcionComisionCommandHandler
    : IRequestHandler<UpdateCondicionInscripcionComisionCommand, InscripcionComisionDto>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _tiempo;

    public UpdateCondicionInscripcionComisionCommandHandler(
        IApplicationDbContext db, TimeProvider? timeProvider = null)
    {
        _db = db;
        _tiempo = timeProvider ?? TimeProvider.System;
    }

    public async Task<InscripcionComisionDto> Handle(UpdateCondicionInscripcionComisionCommand command, CancellationToken ct)
    {
        var inscripcion = await _db.InscripcionesComision
            .Include(i => i.Comision).ThenInclude(c => c.Materia).ThenInclude(m => m.Carrera)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .Include(i => i.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .FirstOrDefaultAsync(i => i.IdInscripcionComision == command.Id, ct)
            ?? throw new NotFoundException($"inscripción a comisión {command.Id}");

        if (inscripcion.Comision is null)
            throw new NotFoundException($"comisión de la inscripción {command.Id}");

        if (inscripcion.Estado != EstadoInscripcionComision.Inscripto)
            throw new ReglaDeNegocioException("Solo se puede cargar la condición de alumnos inscriptos.");

        var asignado = await _db.AsignacionesDocentes
            .VigentesDe(command.Solicitante.IdPersona)
            .AnyAsync(a => a.IdMateria == inscripcion.Comision.IdMateria
                           && (a.IdComision == null || a.IdComision == inscripcion.IdComision), ct);

        if (!asignado)
            throw new AccesoDenegadoException("No está asignado a la comisión.");

        var hoy = DateOnly.FromDateTime(_tiempo.GetLocalNow().DateTime);
        var comision = inscripcion.Comision;
        if (comision.Periodo is null)
            throw new NotFoundException($"período de la comisión {comision.IdComision}");
        if (!PlazoEdicionService.PlazoVigente(hoy, comision.Periodo.FechaFin))
            throw new ReglaDeNegocioException(
                $"El plazo para cargar la condición de cursada venció el {comision.Periodo.FechaFin:dd/MM/yyyy}.");

        inscripcion.Condicion = command.Request.Condicion;
        await _db.SaveChangesAsync(ct);

        return GetInscripcionesComisionQueryHandler.ToDto(inscripcion);
    }
}

public sealed record ActualizarCondicionesInscripcionComisionCommand(
    ActualizarCondicionesRequest Request,
    Solicitante Solicitante) : IRequest<IReadOnlyList<InscripcionComisionDto>>;

/// <summary>
/// Guarda en una única transacción las condiciones modificadas de una comisión.
/// Valida todas las filas antes de modificar para no dejar cambios parciales.
/// </summary>
public sealed class ActualizarCondicionesInscripcionComisionCommandHandler
    : IRequestHandler<ActualizarCondicionesInscripcionComisionCommand, IReadOnlyList<InscripcionComisionDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _tiempo;

    public ActualizarCondicionesInscripcionComisionCommandHandler(
        IApplicationDbContext db, TimeProvider? timeProvider = null)
    {
        _db = db;
        _tiempo = timeProvider ?? TimeProvider.System;
    }

    public async Task<IReadOnlyList<InscripcionComisionDto>> Handle(
        ActualizarCondicionesInscripcionComisionCommand command, CancellationToken ct)
    {
        var items = command.Request.Items;
        if (items.Count == 0)
            return [];

        var ids = items.Select(i => i.IdInscripcionComision).ToList();
        if (ids.Distinct().Count() != ids.Count)
            throw new ReglaDeNegocioException("La misma inscripción aparece más de una vez.");

        var inscripciones = await _db.InscripcionesComision
            .Include(i => i.Comision).ThenInclude(c => c.Materia).ThenInclude(m => m.Carrera)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .Include(i => i.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .Where(i => ids.Contains(i.IdInscripcionComision))
            .ToListAsync(ct);

        if (inscripciones.Count != ids.Count)
            throw new NotFoundException("alguna de las inscripciones a comisión indicadas");

        var asignaciones = await _db.AsignacionesDocentes
            .VigentesDe(command.Solicitante.IdPersona)
            .Select(a => new { a.IdMateria, a.IdComision })
            .ToListAsync(ct);

        var materiasAsignadas = asignaciones
            .Where(a => a.IdComision == null)
            .Select(a => a.IdMateria)
            .ToHashSet();
        var comisionesAsignadas = asignaciones
            .Where(a => a.IdComision != null)
            .Select(a => a.IdComision!.Value)
            .ToHashSet();

        var hoy = DateOnly.FromDateTime(_tiempo.GetLocalNow().DateTime);
        var porId = inscripciones.ToDictionary(i => i.IdInscripcionComision);

        foreach (var item in items)
        {
            var inscripcion = porId[item.IdInscripcionComision];
            var comision = inscripcion.Comision
                ?? throw new NotFoundException($"comisión de la inscripción {inscripcion.IdInscripcionComision}");

            if (inscripcion.Estado != EstadoInscripcionComision.Inscripto)
                throw new ReglaDeNegocioException("Solo se puede cargar la condición de alumnos inscriptos.");

            var asignado = materiasAsignadas.Contains(comision.IdMateria)
                || comisionesAsignadas.Contains(comision.IdComision);
            if (!asignado)
                throw new AccesoDenegadoException("No está asignado a la comisión.");

            if (comision.Periodo is null)
                throw new NotFoundException($"período de la comisión {comision.IdComision}");
            if (!PlazoEdicionService.PlazoVigente(hoy, comision.Periodo.FechaFin))
                throw new ReglaDeNegocioException(
                    $"El plazo para cargar la condición de cursada venció el {comision.Periodo.FechaFin:dd/MM/yyyy}.");
        }

        // Recién después de validar todo se aplican los cambios y se guardan juntos.
        foreach (var item in items)
            porId[item.IdInscripcionComision].Condicion = item.Condicion;

        await _db.SaveChangesAsync(ct);

        return items
            .Select(item => GetInscripcionesComisionQueryHandler.ToDto(porId[item.IdInscripcionComision]))
            .ToList();
    }
}
