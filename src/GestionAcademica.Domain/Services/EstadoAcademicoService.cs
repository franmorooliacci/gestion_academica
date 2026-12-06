using System.Linq.Expressions;
using GestionAcademica.Domain.Entities;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Domain.Services;

/// <summary>
/// Reglas académicas de acreditación de materias: qué final aprueba una materia y qué
/// cursada cuenta como regularizada. Es la única fuente de verdad de esas reglas
/// (inscripción a comisiones, habilitación a finales y certificados).
/// <para>
/// Las expresiones se pueden usar directamente en consultas de EF Core; los métodos
/// aplican exactamente la misma condición sobre colecciones ya materializadas.
/// </para>
/// </summary>
public static class EstadoAcademicoService
{
    /// <summary>Nota mínima de final que se considera aprobatoria (única para todo el sistema).</summary>
    public const decimal NotaAprobatoria = Calificaciones.NotaAprobatoria;

    /// <summary>
    /// Inscripción a examen que acredita la materia: tiene nota de final aprobatoria.
    /// El cierre de acta solo asigna nota a los alumnos 'presente', por lo que una nota
    /// existente y suficiente alcanza como condición necesaria y suficiente.
    /// </summary>
    public static readonly Expression<Func<InscripcionExamen, bool>> FinalAprobado =
        ie => ie.Nota != null && ie.Nota >= NotaAprobatoria;

    /// <summary>
    /// Inscripción a comisión que acredita la cursada como regular: el alumno sigue
    /// inscripto (ni en lista de espera ni dado de baja) y su condición es 'regular'.
    /// </summary>
    public static readonly Expression<Func<InscripcionComision, bool>> Regularizada =
        ic => ic.Estado == EstadoInscripcionComision.Inscripto
              && ic.Condicion == CondicionCursada.Regular;

    private static readonly Func<InscripcionComision, bool> RegularizadaEnMemoria = Regularizada.Compile();

    /// <summary>Misma regla que <see cref="Regularizada"/>, para colecciones ya materializadas.</summary>
    public static bool EstaRegularizada(InscripcionComision inscripcion) => RegularizadaEnMemoria(inscripcion);
}
