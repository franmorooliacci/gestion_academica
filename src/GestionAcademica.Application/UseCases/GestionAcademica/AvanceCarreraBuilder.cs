using GestionAcademica.Application.Interfaces;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Domain.Services;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionAcademica.Application.UseCases.GestionAcademica;

/// <summary>
/// Arma el avance de una inscripción a carrera con las reglas de dominio. Lo comparten
/// la consulta de avance del alumno y las estadísticas por carrera.
/// </summary>
internal static class AvanceCarreraBuilder
{
    public static async Task<AvanceCarreraDto> BuildAsync(
        IApplicationDbContext db,
        InscripcionCarrera inscripcion,
        CancellationToken ct)
    {
        // El plan incluye materias activas y, además, materias inactivas en las que el
        // alumno ya tiene historial (aprobada, regularizada o en curso).
        var materias = await db.Materias.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.IdCarrera == inscripcion.IdCarrera)
            .OrderBy(m => m.AnioEnCarrera).ThenBy(m => m.Nombre)
            .ToListAsync(ct);

        var idsMaterias = materias.Select(m => m.IdMateria).ToList();

        // El historial no depende del borrado lógico: una materia o comisión
        // desactivada sigue contando para quien ya la cursó.
        var cursadas = await db.InscripcionesComision.IgnoreQueryFilters().AsNoTracking()
            .Include(i => i.Comision)
            .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera
                        && i.Estado != EstadoInscripcionComision.Baja)
            .ToListAsync(ct);

        var finales = await db.InscripcionesExamen.IgnoreQueryFilters().AsNoTracking()
            .Include(i => i.Examen)
            .Where(i => i.IdInscripcionCarrera == inscripcion.IdInscripcionCarrera)
            .Where(EstadoAcademicoService.FinalAprobado)
            .ToListAsync(ct);

        var requisitos = await db.Correlatividades.IgnoreQueryFilters().AsNoTracking()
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

        return new AvanceCarreraDto(
            inscripcion.IdCarrera,
            inscripcion.Carrera?.Nombre ?? string.Empty,
            resumen,
            filasOrdenadas);
    }
}
