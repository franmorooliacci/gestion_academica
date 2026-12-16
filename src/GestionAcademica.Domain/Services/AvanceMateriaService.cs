using GestionAcademica.Domain.Entities;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Domain.Services;

/// <summary>
/// Clasifica una materia del plan de carrera según el avance del alumno. Es lógica pura
/// (sin EF) para poder testearla aislada; reutiliza <see cref="CorrelatividadService"/>
/// como única fuente de verdad de las correlatividades.
/// </summary>
public static class AvanceMateriaService
{
    /// <summary>
    /// Devuelve el estado de la materia y, cuando queda bloqueada, los requisitos de
    /// correlatividad que el alumno todavía no cumple.
    /// </summary>
    public static (EstadoMateria Estado, IReadOnlyList<Correlatividad> RequisitosPendientes) Clasificar(
        int idMateria,
        IReadOnlySet<int> materiasAprobadas,
        IReadOnlySet<int> materiasRegularizadas,
        IReadOnlySet<int> materiasEnCurso,
        IReadOnlySet<int> materiasLibres,
        IReadOnlyCollection<Correlatividad> requisitosDeLaMateria)
    {
        if (materiasAprobadas.Contains(idMateria))
            return (EstadoMateria.Aprobada, Array.Empty<Correlatividad>());

        if (materiasRegularizadas.Contains(idMateria))
            return (EstadoMateria.Regular, Array.Empty<Correlatividad>());

        if (materiasEnCurso.Contains(idMateria))
            return (EstadoMateria.Cursando, Array.Empty<Correlatividad>());

        if (materiasLibres.Contains(idMateria))
            return (EstadoMateria.Libre, Array.Empty<Correlatividad>());

        var pendientes = CorrelatividadService.RequisitosIncumplidos(
            requisitosDeLaMateria, materiasAprobadas);

        return pendientes.Count == 0
            ? (EstadoMateria.Habilitada, Array.Empty<Correlatividad>())
            : (EstadoMateria.NoHabilitada, pendientes);
    }
}
