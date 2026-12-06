using GestionAcademica.Application.Common;
using GestionAcademica.Application.Interfaces;
using GestionAcademica.Application.Models;
using GestionAcademica.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.GestionAcademica;

/// <summary>
/// Acta de examen en PDF (server-side). Solo el profesor asignado a la materia del examen
/// puede descargarla. El documento se arma con los datos del acta ya cargados.
/// </summary>
public sealed record DescargarActaExamenPdfQuery(int IdExamen, Solicitante Solicitante)
    : IRequest<ArchivoPdf>;

public sealed class DescargarActaExamenPdfQueryHandler
    : IRequestHandler<DescargarActaExamenPdfQuery, ArchivoPdf>
{
    private readonly IApplicationDbContext _db;
    private readonly IActaExamenPdfGenerator _pdf;

    public DescargarActaExamenPdfQueryHandler(IApplicationDbContext db, IActaExamenPdfGenerator pdf)
    {
        _db = db;
        _pdf = pdf;
    }

    public async Task<ArchivoPdf> Handle(DescargarActaExamenPdfQuery request, CancellationToken ct)
    {
        var examen = await _db.Examenes.AsNoTracking()
            .Include(e => e.Materia).ThenInclude(m => m.Carrera)
            .Include(e => e.Periodo)
            .FirstOrDefaultAsync(e => e.IdExamen == request.IdExamen, ct)
            ?? throw new NotFoundException($"examen {request.IdExamen}");

        var asignado = await _db.AsignacionesDocentes
            .VigentesDe(request.Solicitante.IdPersona)
            .AnyAsync(a => a.IdMateria == examen.IdMateria, ct);

        if (!asignado)
            throw new AccesoDenegadoException("No está asignado a la materia del examen.");

        var inscripciones = await _db.InscripcionesExamen.AsNoTracking()
            .Include(i => i.InscripcionCarrera).ThenInclude(ic => ic.Persona)
            .Where(i => i.IdExamen == request.IdExamen)
            .OrderBy(i => i.InscripcionCarrera.Persona.Apellido)
            .ThenBy(i => i.InscripcionCarrera.Persona.Nombre)
            .ToListAsync(ct);

        var docentes = await _db.AsignacionesDocentes.AsNoTracking()
            .Include(a => a.Persona)
            .Where(a => a.IdMateria == examen.IdMateria && a.Activo)
            .OrderBy(a => a.Persona.Apellido)
            .ThenBy(a => a.Persona.Nombre)
            .Select(a => new { a.Persona.Apellido, a.Persona.Nombre })
            .ToListAsync(ct);

        var modelo = new ActaExamenPdfModel(
            examen.Materia.Codigo,
            examen.Materia.Nombre,
            examen.Materia.Carrera?.Nombre ?? string.Empty,
            examen.Fecha,
            examen.Aula,
            examen.Periodo?.Anio,
            examen.Periodo?.Tipo,
            docentes.Select(d => $"{d.Apellido}, {d.Nombre}").ToList(),
            DateTime.UtcNow,
            inscripciones.Select(i => new ActaExamenAlumnoPdf(
                i.InscripcionCarrera.Persona.NombreCompleto,
                i.InscripcionCarrera.Persona.Dni,
                i.Estado,
                i.Nota)).ToList());

        var contenido = _pdf.Generar(modelo);
        var nombre = $"acta-{examen.IdExamen}-{examen.Fecha:yyyyMMdd}.pdf";
        return new ArchivoPdf(contenido, nombre, "application/pdf");
    }
}
