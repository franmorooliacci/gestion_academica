using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Domain.Services;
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
/// Edición de los datos propios. Fuerza <c>IdsRoles = null</c> y <c>Activo = null</c>:
/// el usuario no puede cambiar sus roles ni darse de baja a sí mismo.
/// </summary>
public sealed record UpdateMiPersonaCommand(Solicitante Solicitante, ActualizarPersonaRequest Request)
    : IRequest<PersonaDto>;

public sealed class UpdateMiPersonaCommandHandler : IRequestHandler<UpdateMiPersonaCommand, PersonaDto>
{
    private readonly IApplicationDbContext _db;
    public UpdateMiPersonaCommandHandler(IApplicationDbContext db) => _db = db;

    public Task<PersonaDto> Handle(UpdateMiPersonaCommand command, CancellationToken ct)
    {
        var request = command.Request with { IdsRoles = null, Activo = null };
        return PersonaReglas.ActualizarAsync(_db, command.Solicitante.IdPersona, request, ct);
    }
}

/// <summary>
/// Estado académico del propio alumno: una vista acotada del expediente, sin
/// asignaciones docentes ni datos de terceros.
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
            perfil.Resumen.PromedioAprobadas);

        return new EstadoAcademicoDto(
            resumen,
            perfil.InscripcionesCarrera,
            perfil.Cursadas,
            perfil.Notas);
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
        {
            // El plan incluye materias activas y, además, materias inactivas en las que el
            // alumno ya tiene historial (aprobada, regularizada o en curso).
            var materias = await _db.Materias.IgnoreQueryFilters().AsNoTracking()
                .Where(m => m.IdCarrera == inscripcion.IdCarrera)
                .OrderBy(m => m.AnioEnCarrera).ThenBy(m => m.Nombre)
                .ToListAsync(ct);

            var idsMaterias = materias.Select(m => m.IdMateria).ToList();

            // El historial no depende del borrado lógico: una materia o comisión
            // desactivada sigue contando para quien ya la cursó.
            var cursadas = await _db.InscripcionesComision.IgnoreQueryFilters().AsNoTracking()
                .Include(i => i.Comision)
                .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera
                            && i.Estado != EstadoInscripcionComision.Baja)
                .ToListAsync(ct);

            var finales = await _db.InscripcionesExamen.IgnoreQueryFilters().AsNoTracking()
                .Include(i => i.Examen)
                .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera)
                .Where(EstadoAcademicoService.FinalAprobado)
                .ToListAsync(ct);

            var requisitos = await _db.Correlatividades.IgnoreQueryFilters().AsNoTracking()
                .Include(c => c.MateriaRequisito)
                .Where(c => idsMaterias.Contains(c.IdMateria))
                .ToListAsync(ct);

            var aprobadas = finales.Select(f => f.Examen.IdMateria).ToHashSet();
            var regularizadas = cursadas
                .Where(EstadoAcademicoService.EstaRegularizada)
                .Select(c => c.Comision.IdMateria)
                .ToHashSet();
            // Cursando: inscripto y el profesor todavía no cargó la condición.
            // En espera no cuenta: la materia todavía no se está cursando.
            var enCurso = cursadas
                .Where(c => c.Estado == EstadoInscripcionComision.Inscripto
                            && c.Condicion is null)
                .Select(c => c.Comision.IdMateria)
                .ToHashSet();

            // Libre: cursada cerrada sin regularizar la materia.
            var libres = cursadas
                .Where(c => c.Estado == EstadoInscripcionComision.Inscripto
                            && c.Condicion == CondicionCursada.Libre)
                .Select(c => c.Comision.IdMateria)
                .ToHashSet();

            var filas = new List<MateriaAvanceDto>(materias.Count);
            foreach (var materia in materias)
            {
                var tieneHistorial = aprobadas.Contains(materia.IdMateria)
                    || regularizadas.Contains(materia.IdMateria)
                    || enCurso.Contains(materia.IdMateria)
                    || libres.Contains(materia.IdMateria);

                if (!materia.Activa && !tieneHistorial)
                    continue;

                var requisitosMateria = requisitos
                    .Where(r => r.IdMateria == materia.IdMateria)
                    .ToList();

                var (estado, _) = AvanceMateriaService.Clasificar(
                    materia.IdMateria, aprobadas, regularizadas, enCurso, libres, requisitosMateria);

                var correlatividades = requisitosMateria
                    .Select(r => new CorrelatividadEstadoDto(
                        r.IdMateriaRequisito,
                        r.MateriaRequisito?.Nombre ?? r.IdMateriaRequisito.ToString(),
                        aprobadas.Contains(r.IdMateriaRequisito)))
                    .OrderBy(c => c.MateriaRequisitoNombre)
                    .ToList();

                filas.Add(new MateriaAvanceDto(
                    materia.IdMateria,
                    materia.Codigo,
                    materia.Nombre,
                    materia.AnioEnCarrera,
                    materia.Cuatrimestre,
                    materia.RegimenCursada,
                    materia.Activa,
                    estado,
                    correlatividades));
            }

            // El avance porcentual se calcula solo sobre el plan vigente (materias activas).
            var materiasActivas = materias.Where(m => m.Activa).ToList();
            var totalPlan = materiasActivas.Count;
            var aprobadasPlan = materiasActivas.Count(m => aprobadas.Contains(m.IdMateria));
            var resumen = new ResumenCarreraDto(
                totalPlan,
                aprobadasPlan,
                totalPlan == 0 ? 0 : Math.Round(aprobadasPlan * 100m / totalPlan, 0));

            var filasOrdenadas = filas
                .OrderBy(f => f.AnioEnCarrera)
                .ThenBy(f => f.Cuatrimestre is null ? 2 : (int)f.Cuatrimestre.Value)
                .ThenBy(f => f.Nombre)
                .ToList();

            resultado.Add(new AvanceCarreraDto(
                inscripcion.IdCarrera,
                inscripcion.Carrera?.Nombre ?? string.Empty,
                resumen,
                filasOrdenadas));
        }

        return resultado;
    }
}
