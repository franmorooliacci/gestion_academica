using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Application.Models;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Exceptions;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using GestionAcademica.Shared.Contracts.Serialization;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.Certificados;

// ---------- Queries ----------

public sealed record GetCertificadosQuery(int? IdInscripcionCarrera, Solicitante Solicitante)
    : IRequest<List<CertificadoDto>>;

public sealed class GetCertificadosQueryHandler
    : IRequestHandler<GetCertificadosQuery, List<CertificadoDto>>
{
    private readonly IApplicationDbContext _db;
    public GetCertificadosQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CertificadoDto>> Handle(GetCertificadosQuery request, CancellationToken ct)
    {
        var query = _db.Certificados.AsNoTracking()
            .Include(c => c.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .Include(c => c.InscripcionCarrera).ThenInclude(ic => ic.Carrera)
            .Where(c => c.InscripcionCarrera.IdPersona == request.Solicitante.IdPersona)
            .AsQueryable();

        if (request.IdInscripcionCarrera.HasValue)
            query = query.Where(c => c.IdInscripcionCarrera == request.IdInscripcionCarrera.Value);

        var items = await query
            .OrderByDescending(c => c.FechaGeneracion)
            .ThenByDescending(c => c.IdCertificado)
            .ToListAsync(ct);

        return items.Select(ToDto).ToList();
    }

    internal static CertificadoDto ToDto(Certificado c)
    {
        var ic = c.InscripcionCarrera;
        return new CertificadoDto(
            c.IdCertificado,
            c.IdInscripcionCarrera,
            ic?.IdPersona ?? 0,
            ic?.Persona is null ? string.Empty : ic.Persona.NombreCompleto,
            ic?.IdCarrera ?? 0,
            ic?.Carrera?.Nombre ?? string.Empty,
            c.Tipo,
            c.FechaGeneracion,
            c.CodigoValidacion,
            !string.IsNullOrWhiteSpace(c.RutaArchivo));
    }
}

public sealed record GetCertificadoByIdQuery(int Id, Solicitante Solicitante) : IRequest<CertificadoDto>;

public sealed class GetCertificadoByIdQueryHandler : IRequestHandler<GetCertificadoByIdQuery, CertificadoDto>
{
    private readonly IApplicationDbContext _db;
    public GetCertificadoByIdQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CertificadoDto> Handle(GetCertificadoByIdQuery request, CancellationToken ct)
    {
        var certificado = await _db.Certificados.AsNoTracking()
            .Include(c => c.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .Include(c => c.InscripcionCarrera).ThenInclude(ic => ic.Carrera)
            .FirstOrDefaultAsync(c => c.IdCertificado == request.Id, ct)
            ?? throw new NotFoundException($"certificado {request.Id}");

        if (certificado.InscripcionCarrera.IdPersona != request.Solicitante.IdPersona)
            throw new AccesoDenegadoException("No puede consultar certificados de otra persona.");

        return GetCertificadosQueryHandler.ToDto(certificado);
    }
}

/// <summary>Validación pública (destino del QR): no expone datos sensibles adicionales.</summary>
public sealed record ValidarCertificadoQuery(string Codigo) : IRequest<ValidacionCertificadoDto>;

public sealed class ValidarCertificadoQueryHandler
    : IRequestHandler<ValidarCertificadoQuery, ValidacionCertificadoDto>
{
    private readonly IApplicationDbContext _db;
    public ValidarCertificadoQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ValidacionCertificadoDto> Handle(ValidarCertificadoQuery request, CancellationToken ct)
    {
        var codigo = (request.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        if (codigo.Length != 32)
            return new ValidacionCertificadoDto(false, codigo, null, null, null, null);

        var certificado = await _db.Certificados.AsNoTracking()
            .Include(c => c.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .Include(c => c.InscripcionCarrera).ThenInclude(ic => ic.Carrera)
            .FirstOrDefaultAsync(c => c.CodigoValidacion == codigo, ct);

        if (certificado is null)
            return new ValidacionCertificadoDto(false, codigo, null, null, null, null);

        var ic = certificado.InscripcionCarrera;
        return new ValidacionCertificadoDto(
            true,
            codigo,
            ic.Persona?.NombreCompleto,
            ic.Carrera?.Nombre,
            certificado.Tipo,
            certificado.FechaGeneracion);
    }
}

public sealed record DescargarCertificadoQuery(int Id, Solicitante Solicitante)
    : IRequest<CertificadoArchivo>;

public sealed class DescargarCertificadoQueryHandler
    : IRequestHandler<DescargarCertificadoQuery, CertificadoArchivo>
{
    private readonly IApplicationDbContext _db;
    private readonly ICertificadoFileStorage _storage;

    public DescargarCertificadoQueryHandler(IApplicationDbContext db, ICertificadoFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<CertificadoArchivo> Handle(DescargarCertificadoQuery request, CancellationToken ct)
    {
        var certificado = await _db.Certificados.AsNoTracking()
            .Include(c => c.InscripcionCarrera)
            .FirstOrDefaultAsync(c => c.IdCertificado == request.Id, ct)
            ?? throw new NotFoundException($"certificado {request.Id}");

        // El alumno solo puede descargar sus propios certificados.
        if (certificado.InscripcionCarrera.IdPersona != request.Solicitante.IdPersona)
            throw new AccesoDenegadoException("No puede descargar certificados de otra persona.");

        if (string.IsNullOrWhiteSpace(certificado.RutaArchivo))
            throw new ReglaDeNegocioException("El certificado no tiene un archivo asociado.");

        var contenido = await _storage.LeerAsync(certificado.RutaArchivo, ct)
            ?? throw new NotFoundException($"archivo del certificado {certificado.IdCertificado}");

        var nombre = $"certificado-{certificado.Tipo.ToValue()}-{certificado.CodigoValidacion}.pdf";
        return new CertificadoArchivo(contenido, nombre, "application/pdf");
    }
}

// ---------- Commands ----------

public sealed record GenerarCertificadoCommand(GenerarCertificadoRequest Request, Solicitante Solicitante)
    : IRequest<CertificadoDto>;

public sealed class GenerarCertificadoCommandHandler
    : IRequestHandler<GenerarCertificadoCommand, CertificadoDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICertificadoPdfGenerator _pdf;
    private readonly ICertificadoFileStorage _storage;
    private readonly ICertificadoSettings _settings;

    public GenerarCertificadoCommandHandler(
        IApplicationDbContext db,
        ICertificadoPdfGenerator pdf,
        ICertificadoFileStorage storage,
        ICertificadoSettings settings)
    {
        _db = db;
        _pdf = pdf;
        _storage = storage;
        _settings = settings;
    }

    public async Task<CertificadoDto> Handle(GenerarCertificadoCommand command, CancellationToken ct)
    {
        var req = command.Request;

        var inscripcion = await _db.InscripcionesCarrera.AsNoTracking()
            .Include(ic => ic.Persona)
            .Include(ic => ic.Carrera)
            .FirstOrDefaultAsync(ic => ic.IdInscripcionCarrera == req.IdInscripcionCarrera, ct)
            ?? throw new NotFoundException($"inscripción a carrera {req.IdInscripcionCarrera}");

        if (inscripcion.IdPersona != command.Solicitante.IdPersona)
            throw new AccesoDenegadoException("No puede generar certificados de otra persona.");

        IReadOnlyList<CertificadoMateriaPdf> materias;
        int? totalMateriasPlan = null;
        int? materiasAprobadasPlan = null;

        switch (req.Tipo)
        {
            case TipoCertificado.Analitico:
                var analitico = await MateriasAnaliticoAsync(inscripcion, ct);
                materias = analitico.Materias;
                totalMateriasPlan = analitico.TotalPlan;
                materiasAprobadasPlan = analitico.AprobadasPlan;
                break;
            case TipoCertificado.AlumnoRegular:
                materias = await MateriasAlumnoRegularAsync(inscripcion, ct);
                break;
            case TipoCertificado.ConstanciaInscripcion:
                materias = Array.Empty<CertificadoMateriaPdf>();
                break;
            default:
                throw new ReglaDeNegocioException("Tipo de certificado inválido.");
        }

        var porcentajeAvance = totalMateriasPlan is > 0 && materiasAprobadasPlan is not null
            ? Math.Round(materiasAprobadasPlan.Value * 100m / totalMateriasPlan.Value, 0)
            : (decimal?)null;

        // UTC en todo el backend; la conversión a la zona del usuario se hace al renderizar.
        var ahora = DateTime.UtcNow;
        var codigo = Guid.NewGuid().ToString("N").ToUpperInvariant();
        var modelo = new CertificadoPdfModel(
            req.Tipo,
            codigo,
            $"{_settings.UrlPublicaBase.TrimEnd('/')}/api/certificados/validar/{codigo}",
            inscripcion.Persona.NombreCompleto,
            inscripcion.Persona.Dni,
            inscripcion.Persona.Email,
            inscripcion.Carrera.Nombre,
            inscripcion.Carrera.Tipo,
            inscripcion.Carrera.TituloOtorgado,
            inscripcion.Carrera.DuracionAnios,
            inscripcion.FechaInscripcion,
            inscripcion.Estado,
            inscripcion.AnioUltimaReinscripcion,
            ahora,
            totalMateriasPlan,
            materiasAprobadasPlan,
            porcentajeAvance,
            materias);

        var contenido = _pdf.Generar(modelo);

        var certificado = new Certificado
        {
            IdInscripcionCarrera = inscripcion.IdInscripcionCarrera,
            Tipo = req.Tipo,
            FechaGeneracion = ahora,
            CodigoValidacion = codigo,
        };

        _db.Certificados.Add(certificado);
        await _db.SaveChangesAsync(ct);

        var nombreArchivo = $"{certificado.IdCertificado}-{codigo}.pdf";
        try
        {
            await _storage.GuardarAsync(nombreArchivo, contenido, ct);
            certificado.RutaArchivo = nombreArchivo;
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            // Compensación: ni fila huérfana ni archivo huérfano.
            await _storage.EliminarAsync(nombreArchivo, CancellationToken.None);
            _db.Certificados.Remove(certificado);
            await _db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        certificado.InscripcionCarrera = inscripcion;
        return GetCertificadosQueryHandler.ToDto(certificado);
    }

    /// <summary>
    /// Historial académico completo: aprobadas (final ≥ 6), regularizadas, en curso o pendientes.
    /// </summary>
    private async Task<(IReadOnlyList<CertificadoMateriaPdf> Materias, int TotalPlan, int AprobadasPlan)> MateriasAnaliticoAsync(
        InscripcionCarrera inscripcion, CancellationToken ct)
    {
        var materias = await _db.Materias.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.IdCarrera == inscripcion.IdCarrera)
            .OrderBy(m => m.AnioEnCarrera).ThenBy(m => m.Nombre)
            .ToListAsync(ct);

        var finales = await _db.InscripcionesExamen.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(i => i.Examen)
            .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera)
            .Where(EstadoAcademicoService.FinalAprobado)
            .ToListAsync(ct);

        // El historial no depende del borrado lógico: una materia o comisión desactivada
        // sigue contando para el alumno que ya la cursó.
        var cursadas = await _db.InscripcionesComision.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(i => i.Comision)
            .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera
                        && i.Estado != EstadoInscripcionComision.Baja)
            .ToListAsync(ct);

        // Si hubiera más de un final aprobado, se informa la mejor nota.
        var aprobadas = finales
            .GroupBy(f => f.Examen.IdMateria)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(f => f.Nota).ThenByDescending(f => f.Examen.Fecha).First());

        var regularizadas = cursadas
            .Where(EstadoAcademicoService.EstaRegularizada)
            .Select(c => c.Comision.IdMateria)
            .ToHashSet();

        var enCurso = cursadas
            .Where(c => c.Estado == EstadoInscripcionComision.Inscripto)
            .Select(c => c.Comision.IdMateria)
            .ToHashSet();

        var filas = materias.Select(m =>
        {
            if (aprobadas.TryGetValue(m.IdMateria, out var final))
                return new CertificadoMateriaPdf(
                    m.Codigo, m.Nombre, m.AnioEnCarrera,
                    EstadoMateriaCertificado.Aprobada, final.Nota, final.Examen.Fecha);

            if (regularizadas.Contains(m.IdMateria))
                return new CertificadoMateriaPdf(
                    m.Codigo, m.Nombre, m.AnioEnCarrera,
                    EstadoMateriaCertificado.Regular, null, null);

            if (enCurso.Contains(m.IdMateria))
                return new CertificadoMateriaPdf(
                    m.Codigo, m.Nombre, m.AnioEnCarrera,
                    EstadoMateriaCertificado.EnCurso, null, null);

            return new CertificadoMateriaPdf(
                m.Codigo, m.Nombre, m.AnioEnCarrera,
                EstadoMateriaCertificado.Pendiente, null, null);
        }).ToList();

        // El porcentaje se calcula sobre el plan vigente, no sobre el historial completo.
        var materiasActivas = materias.Where(m => m.Activa).ToList();
        var totalPlan = materiasActivas.Count;
        var aprobadasPlan = materiasActivas.Count(m => aprobadas.ContainsKey(m.IdMateria));

        return (filas, totalPlan, aprobadasPlan);
    }

    /// <summary>
    /// Materias en curso del último período con inscripciones activas. Si no hay ninguna,
    /// el alumno no reviste la condición de regular y no corresponde emitir el certificado.
    /// </summary>
    private async Task<IReadOnlyList<CertificadoMateriaPdf>> MateriasAlumnoRegularAsync(
        InscripcionCarrera inscripcion, CancellationToken ct)
    {
        // Igual que el analítico: que la materia o el período se hayan desactivado no
        // convierte en inexistente la cursada vigente del alumno.
        var cursadas = await _db.InscripcionesComision.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(i => i.Comision).ThenInclude(c => c.Materia)
            .Include(i => i.Comision).ThenInclude(c => c.Periodo)
            .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera
                        && i.Estado == EstadoInscripcionComision.Inscripto
                        && i.Comision.Materia.IdCarrera == inscripcion.IdCarrera)
            .ToListAsync(ct);

        if (cursadas.Count == 0)
            throw new ReglaDeNegocioException(
                "El alumno no registra materias en curso; no corresponde emitir un certificado de alumno regular.");

        var periodoVigente = cursadas
            .MaxBy(c => c.Comision.Periodo.FechaInicio)!
            .Comision.Periodo;

        if (inscripcion.AnioUltimaReinscripcion != periodoVigente.Anio)
            throw new ReglaDeNegocioException(
                $"El alumno no está reinscripto para el año académico {periodoVigente.Anio}.");

        var ultimoPeriodo = periodoVigente.IdPeriodo;

        return cursadas
            .Where(c => c.Comision.IdPeriodo == ultimoPeriodo)
            .OrderBy(c => c.Comision.Materia.AnioEnCarrera)
            .ThenBy(c => c.Comision.Materia.Nombre)
            .Select(c => new CertificadoMateriaPdf(
                c.Comision.Materia.Codigo,
                c.Comision.Materia.Nombre,
                c.Comision.Materia.AnioEnCarrera,
                EstadoAcademicoService.EstaRegularizada(c)
                    ? EstadoMateriaCertificado.Regular
                    : EstadoMateriaCertificado.EnCurso,
                null,
                null))
            .ToList();
    }
}
