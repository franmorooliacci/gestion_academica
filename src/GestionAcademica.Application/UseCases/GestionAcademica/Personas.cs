using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using GestionAcademica.Shared.Contracts.Validation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.GestionAcademica;

public sealed record GetPersonasQuery(string? Search) : IRequest<List<PersonaDto>>;

public sealed class GetPersonasQueryHandler : IRequestHandler<GetPersonasQuery, List<PersonaDto>>
{
    private readonly IApplicationDbContext _db;
    public GetPersonasQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PersonaDto>> Handle(GetPersonasQuery request, CancellationToken ct)
    {
        var query = _db.Personas.IgnoreQueryFilters()
            .AsNoTracking()
            .Include(p => p.PersonaRoles).ThenInclude(pr => pr.Rol)
            .Include(p => p.InscripcionesCarrera).ThenInclude(ic => ic.Carrera)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim();
            query = query.Where(p =>
                p.Nombre.Contains(s) || p.Apellido.Contains(s) ||
                p.Dni.Contains(s) || p.Username.Contains(s) || p.Email.Contains(s));
        }

        var personas = await query.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre).ToListAsync(ct);
        return personas.Select(PersonaMapper.ToDto).ToList();
    }
}

internal static class PersonaReglas
{
    public static async Task EnsureUniquenessAsync(
        IApplicationDbContext db, string dni, string email, string username, int? excludeId, CancellationToken ct)
    {
        var dniNormalizado = PersonaValidation.NormalizarDni(dni);

        // También detecta registros históricos guardados con puntos o espacios.
        if (await db.Personas.IgnoreQueryFilters().AnyAsync(
                p => (p.Dni == dniNormalizado
                      || p.Dni.Replace(".", "").Replace(" ", "") == dniNormalizado)
                     && (excludeId == null || p.IdPersona != excludeId), ct))
            throw new ReglaDeNegocioException($"Ya existe una persona con DNI '{dniNormalizado}'.");
        if (await db.Personas.IgnoreQueryFilters().AnyAsync(p => p.Email == email && (excludeId == null || p.IdPersona != excludeId), ct))
            throw new ReglaDeNegocioException($"Ya existe una persona con email '{email}'.");
        if (await db.Personas.IgnoreQueryFilters().AnyAsync(p => p.Username == username && (excludeId == null || p.IdPersona != excludeId), ct))
            throw new ReglaDeNegocioException($"Ya existe una persona con usuario '{username}'.");
    }

    /// <summary>
    /// Actualiza los datos personales de una persona. <c>IdsRoles = null</c> y
    /// <c>Activo = null</c> significan "no modificar roles" y "no modificar estado",
    /// respectivamente. Lo comparten el ABM administrativo y "Mi perfil" de la web.
    /// </summary>
    public static async Task<PersonaDto> ActualizarAsync(
        IApplicationDbContext db,
        int idPersona,
        ActualizarPersonaRequest req,
        CancellationToken ct)
    {
        var persona = await db.Personas.IgnoreQueryFilters()
            .Include(p => p.PersonaRoles).ThenInclude(pr => pr.Rol)
            .FirstOrDefaultAsync(p => p.IdPersona == idPersona, ct)
            ?? throw new NotFoundException($"persona {idPersona}");

        // Las protecciones del rol administrativo solo se evalúan cuando el request
        // intenta cambiar roles o dar de baja. "Mi perfil" manda ambos campos en null
        // y no necesita resolver el rol administrativo.
        if (req.IdsRoles is not null || req.Activo == false)
        {
            var idRolAdministrativo = await RolAdministrativo.GetIdAsync(db, ct);
            var esAdministrativoActivo = persona.Activo
                && persona.PersonaRoles.Any(pr => pr.Activo && pr.Rol?.Nombre == AppRoles.Administrativo);
            var hayOtroAdministrativoActivo =
                await RolAdministrativo.HayOtroActivoAsync(db, idRolAdministrativo, idPersona, ct);

            if (req.IdsRoles is not null)
            {
                RoleAssignmentPolicy.ValidarActualizacion(
                    esAdministrativoActivo,
                    req.IdsRoles,
                    hayOtroAdministrativoActivo,
                    idRolAdministrativo);
            }

            // La baja lógica de una cuenta administrativa sigue la misma regla que el DELETE:
            // no se puede dar de baja al último administrativo activo.
            if (req.Activo == false)
                RoleAssignmentPolicy.ValidarBaja(esAdministrativoActivo, hayOtroAdministrativoActivo);
        }

        var nombre = req.Nombre.Trim();
        var apellido = req.Apellido.Trim();
        var dni = PersonaValidation.NormalizarDni(req.Dni);
        var telefono = req.Telefono?.Trim();
        var domicilio = req.Domicilio?.Trim();
        var email = req.Email.Trim();
        var username = req.Username.Trim();

        await EnsureUniquenessAsync(db, dni, email, username, idPersona, ct);

        persona.Nombre = nombre;
        persona.Apellido = apellido;
        persona.Dni = dni;
        persona.Sexo = req.Sexo;
        persona.FechaNacimiento = req.FechaNacimiento;
        persona.Telefono = telefono;
        persona.Domicilio = domicilio;
        persona.Email = email;
        persona.Username = username;

        if (req.Activo is bool activo)
            persona.Activo = activo;

        await db.SaveChangesAsync(ct);

        if (req.IdsRoles is not null)
            await SyncRolesAsync(db, persona.IdPersona, req.IdsRoles, ct);

        return await PersonaMapper.LoadDtoAsync(db, persona.IdPersona, ct);
    }

    /// <summary>
    /// Actualiza los datos personales propios sin tocar username, roles ni estado.
    /// El username se conserva siempre del registro almacenado.
    /// </summary>
    public static async Task<PersonaDto> ActualizarPerfilAsync(
        IApplicationDbContext db,
        int idPersona,
        ActualizarPerfilRequest req,
        CancellationToken ct)
    {
        var persona = await db.Personas.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.IdPersona == idPersona, ct)
            ?? throw new NotFoundException($"persona {idPersona}");

        var dni = PersonaValidation.NormalizarDni(req.Dni);
        var email = req.Email.Trim();
        await EnsureUniquenessAsync(db, dni, email, persona.Username, idPersona, ct);

        persona.Nombre = req.Nombre.Trim();
        persona.Apellido = req.Apellido.Trim();
        persona.Dni = dni;
        persona.Sexo = req.Sexo;
        persona.FechaNacimiento = req.FechaNacimiento;
        persona.Telefono = req.Telefono?.Trim();
        persona.Domicilio = req.Domicilio?.Trim();
        persona.Email = email;

        await db.SaveChangesAsync(ct);

        return await PersonaMapper.LoadDtoAsync(db, persona.IdPersona, ct);
    }

    /// <summary>
    /// Sincroniza los roles de la persona: activa los indicados, desactiva el resto y
    /// valida que los roles nuevos existan. <c>null</c> significa "no modificar".
    /// </summary>
    public static async Task SyncRolesAsync(
        IApplicationDbContext db, int idPersona, IReadOnlyList<int>? idsRoles, CancellationToken ct)
    {
        var target = (idsRoles ?? Array.Empty<int>()).Distinct().ToHashSet();
        var existentes = await db.PersonasRoles.IgnoreQueryFilters()
            .Where(pr => pr.IdPersona == idPersona)
            .ToListAsync(ct);

        foreach (var pr in existentes)
        {
            var activo = target.Contains(pr.IdRol);
            if (pr.Activo != activo) pr.Activo = activo;
        }

        var existentesIds = existentes.Select(pr => pr.IdRol).ToHashSet();
        foreach (var idRol in target.Where(id => !existentesIds.Contains(id)))
        {
            if (!await db.Roles.IgnoreQueryFilters().AnyAsync(r => r.IdRol == idRol, ct))
                throw new NotFoundException($"rol {idRol}");
            db.PersonasRoles.Add(new PersonaRol { IdPersona = idPersona, IdRol = idRol, Activo = true });
        }

        await db.SaveChangesAsync(ct);
    }
}

public sealed record GetPersonaByIdQuery(int Id) : IRequest<PersonaDto>;

public sealed class GetPersonaByIdQueryHandler : IRequestHandler<GetPersonaByIdQuery, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public GetPersonaByIdQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PersonaDto> Handle(GetPersonaByIdQuery request, CancellationToken ct)
    {
        var persona = await _db.Personas.IgnoreQueryFilters().AsNoTracking()
            .Include(p => p.PersonaRoles).ThenInclude(pr => pr.Rol)
            .Include(p => p.InscripcionesCarrera).ThenInclude(ic => ic.Carrera)
            .FirstOrDefaultAsync(p => p.IdPersona == request.Id, ct)
            ?? throw new NotFoundException($"persona {request.Id}");
        return PersonaMapper.ToDto(persona);
    }
}

public sealed record GetPersonaPerfilQuery(int Id, Solicitante Solicitante)
    : IRequest<PersonaPerfilDto>;

public sealed class GetPersonaPerfilQueryHandler
    : IRequestHandler<GetPersonaPerfilQuery, PersonaPerfilDto>
{
    private readonly IApplicationDbContext _db;
    public GetPersonaPerfilQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PersonaPerfilDto> Handle(GetPersonaPerfilQuery request, CancellationToken ct)
    {
        // El personal administrativo puede consultar cualquier expediente; cada usuario
        // puede consultar el propio (lo usa el portal web para el estado académico).
        if (!request.Solicitante.EsAdministrativo && request.Id != request.Solicitante.IdPersona)
            throw new AccesoDenegadoException("El rol activo no tiene acceso al perfil del expediente.");

        var persona = await _db.Personas.IgnoreQueryFilters().AsNoTracking()
            .Include(p => p.PersonaRoles).ThenInclude(pr => pr.Rol)
            .Include(p => p.InscripcionesCarrera).ThenInclude(ic => ic.Carrera)
            .FirstOrDefaultAsync(p => p.IdPersona == request.Id, ct)
            ?? throw new NotFoundException($"persona {request.Id}");

        var inscripcionesCarrera = persona.InscripcionesCarrera
            .OrderBy(ic => ic.FechaInscripcion)
            .Select(GetInscripcionesCarreraQueryHandler.ToDto)
            .ToList();

        var idsInscripcionCarrera = persona.InscripcionesCarrera
            .Select(ic => ic.IdInscripcionCarrera)
            .ToList();

        // Se ignoran los filtros de soft delete: el perfil muestra el historial
        // aunque la comisión/materia ya esté desactivada.
        var cursadas = await _db.InscripcionesComision.IgnoreQueryFilters().AsNoTracking()
            .Include(i => i.Comision).ThenInclude(c => c.Materia).ThenInclude(m => m.Carrera)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .Include(i => i.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .Where(i => idsInscripcionCarrera.Contains(i.IdInscripcionCarrera))
            .OrderByDescending(i => i.FechaInscripcion)
            .ToListAsync(ct);

        var notas = await _db.InscripcionesExamen.IgnoreQueryFilters().AsNoTracking()
            .Include(i => i.Examen).ThenInclude(e => e.Materia).ThenInclude(m => m.Carrera)
            .Where(i => idsInscripcionCarrera.Contains(i.IdInscripcionCarrera))
            .OrderByDescending(i => i.Examen.Fecha)
            .ToListAsync(ct);

        var asignaciones = await _db.AsignacionesDocentes.IgnoreQueryFilters().AsNoTracking()
            .Include(a => a.Materia).ThenInclude(m => m.Carrera)
            .Include(a => a.Persona)
            .Include(a => a.Comision)
            .Where(a => a.IdPersona == request.Id)
            .OrderByDescending(a => a.FechaDesde)
            .ToListAsync(ct);

        var cursadasDto = cursadas
            .Select(GetInscripcionesComisionQueryHandler.ToDto)
            .ToList();

        var materiasRegularizadas = cursadas
            .Where(EstadoAcademicoService.EstaRegularizada)
            .Select(c => c.Comision?.Materia?.IdMateria ?? 0)
            .Where(id => id != 0)
            .ToHashSet();

        var notasDto = notas
            .Select(n => new NotaFinalDto(
                n.IdInscripcionExamen,
                n.IdExamen,
                n.Examen?.Materia?.IdMateria ?? 0,
                n.Examen?.Materia?.IdCarrera ?? 0,
                n.Examen?.Materia?.Nombre ?? string.Empty,
                n.Examen?.Materia?.Carrera?.Nombre ?? string.Empty,
                n.Examen?.Fecha ?? default,
                n.Estado,
                n.Nota,
                materiasRegularizadas.Contains(n.Examen?.Materia?.IdMateria ?? 0)
                    ? CondicionCursada.Regular
                    : CondicionCursada.Libre))
            .ToList();

        // El resumen se calcula acá, con las mismas reglas de dominio que usa el resto
        // del sistema, para no duplicar lógica académica en el cliente de escritorio.
        var inscripcionesActivas = persona.InscripcionesCarrera
            .Count(ic => ic.Estado == EstadoInscripcionCarrera.Activa);

        var finalesAprobados = notas
            .Where(n => n.Nota is >= EstadoAcademicoService.NotaAprobatoria)
            .ToList();

        var materiasAprobadas = finalesAprobados
            .Select(n => n.Examen?.Materia?.IdMateria ?? 0)
            .Where(id => id != 0)
            .Distinct()
            .Count();

        var promedioAprobadas = finalesAprobados.Count > 0
            ? Math.Round(finalesAprobados.Average(n => n.Nota!.Value), 2)
            : (decimal?)null;

        var finalesConNota = notas.Where(n => n.Nota is not null).ToList();
        var promedioGeneral = finalesConNota.Count > 0
            ? Math.Round(finalesConNota.Average(n => n.Nota!.Value), 2)
            : (decimal?)null;

        var resumen = new PersonaPerfilResumenDto(
            inscripcionesActivas,
            materiasRegularizadas.Count,
            materiasAprobadas,
            finalesAprobados.Count,
            promedioAprobadas,
            asignaciones.Count(a => a.Activo),
            promedioGeneral);

        return new PersonaPerfilDto(
            PersonaMapper.ToDto(persona),
            resumen,
            inscripcionesCarrera,
            cursadasDto,
            notasDto,
            asignaciones.Select(GetAsignacionesDocentesQueryHandler.ToDto).ToList());
    }
}

public sealed record CreatePersonaCommand(CrearPersonaRequest Request) : IRequest<PersonaDto>;

public sealed class CreatePersonaCommandHandler : IRequestHandler<CreatePersonaCommand, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    public CreatePersonaCommandHandler(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<PersonaDto> Handle(CreatePersonaCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var nombre = req.Nombre.Trim();
        var apellido = req.Apellido.Trim();
        var dni = PersonaValidation.NormalizarDni(req.Dni);
        var telefono = req.Telefono?.Trim();
        var domicilio = req.Domicilio?.Trim();
        var email = req.Email.Trim();
        var username = req.Username.Trim();

        await PersonaReglas.EnsureUniquenessAsync(_db, dni, email, username, null, ct);

        var persona = new Persona
        {
            Nombre = nombre,
            Apellido = apellido,
            Dni = dni,
            Sexo = req.Sexo,
            FechaNacimiento = req.FechaNacimiento,
            Telefono = telefono,
            Domicilio = domicilio,
            Email = email,
            Username = username,
            PasswordHash = _hasher.Hash(req.Password),
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        };
        _db.Personas.Add(persona);
        await _db.SaveChangesAsync(ct);

        await PersonaReglas.SyncRolesAsync(_db, persona.IdPersona, req.IdsRoles, ct);

        return await PersonaMapper.LoadDtoAsync(_db, persona.IdPersona, ct);
    }
}

public sealed record UpdatePersonaCommand(int Id, ActualizarPersonaRequest Request) : IRequest<PersonaDto>;

public sealed class UpdatePersonaCommandHandler : IRequestHandler<UpdatePersonaCommand, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public UpdatePersonaCommandHandler(IApplicationDbContext db) => _db = db;

    public Task<PersonaDto> Handle(UpdatePersonaCommand command, CancellationToken ct)
        => PersonaReglas.ActualizarAsync(_db, command.Id, command.Request, ct);
}

public sealed record DeletePersonaCommand(int Id) : IRequest<Unit>;

public sealed class DeletePersonaCommandHandler : IRequestHandler<DeletePersonaCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    public DeletePersonaCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeletePersonaCommand command, CancellationToken ct)
    {
        var persona = await _db.Personas.IgnoreQueryFilters()
            .Include(p => p.PersonaRoles).ThenInclude(pr => pr.Rol)
            .FirstOrDefaultAsync(p => p.IdPersona == command.Id, ct)
            ?? throw new NotFoundException($"persona {command.Id}");

        var idRolAdministrativo = await RolAdministrativo.GetIdAsync(_db, ct);
        var esAdministrativoActivo = persona.Activo
            && persona.PersonaRoles.Any(pr => pr.Activo && pr.Rol?.Nombre == AppRoles.Administrativo);
        var hayOtroAdministrativoActivo =
            await RolAdministrativo.HayOtroActivoAsync(_db, idRolAdministrativo, command.Id, ct);

        RoleAssignmentPolicy.ValidarBaja(esAdministrativoActivo, hayOtroAdministrativoActivo);

        persona.Activo = false;
        await _db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

internal static class RolAdministrativo
{
    public static async Task<int> GetIdAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var rol = await db.Roles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Nombre == AppRoles.Administrativo, ct);

        return rol?.IdRol
            ?? throw new ReglaDeNegocioException("No está configurado el rol 'administrativo'.");
    }

    /// <summary>Indica si existe otro administrativo activo además de <paramref name="idPersona"/>.</summary>
    public static Task<bool> HayOtroActivoAsync(
        IApplicationDbContext db, int idRolAdministrativo, int idPersona, CancellationToken ct)
        => db.Personas.IgnoreQueryFilters().AnyAsync(
            p => p.Activo
                 && p.IdPersona != idPersona
                 && p.PersonaRoles.Any(pr => pr.Activo && pr.IdRol == idRolAdministrativo), ct);
}
