namespace GestionAcademica.Shared.Contracts.Constants;

/// <summary>
/// Reglas de calificación compartidas entre la API y los clientes. La nota mínima de
/// aprobación es única para todo el sistema; la lógica de acreditación sigue viviendo
/// en el backend (<c>EstadoAcademicoService</c>).
/// </summary>
public static class Calificaciones
{
    /// <summary>Nota mínima de final que se considera aprobatoria.</summary>
    public const decimal NotaAprobatoria = 6m;
}
