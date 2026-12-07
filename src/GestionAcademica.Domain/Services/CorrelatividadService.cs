using GestionAcademica.Domain.Entities;

namespace GestionAcademica.Domain.Services;

/// <summary>
/// Lógica pura de correlatividades. Una materia se habilita solo cuando el alumno
/// aprobó todas sus materias correlativas.
/// </summary>
public static class CorrelatividadService
{
    public static IReadOnlyList<Correlatividad> RequisitosIncumplidos(
        IEnumerable<Correlatividad> requisitos,
        IReadOnlySet<int> materiasAprobadas)
    {
        return requisitos
            .Where(r => !materiasAprobadas.Contains(r.IdMateriaRequisito))
            .ToList();
    }
}
