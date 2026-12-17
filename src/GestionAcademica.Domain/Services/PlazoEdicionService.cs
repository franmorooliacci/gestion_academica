namespace GestionAcademica.Domain.Services;

/// <summary>
/// Plazos de edición docente: la condición de cursada y el acta de examen se pueden
/// modificar hasta el día de cierre, inclusive. El día indicado se evalúa con la fecha
/// local del servidor.
/// </summary>
public static class PlazoEdicionService
{
    public static bool PlazoVigente(DateOnly hoy, DateOnly fechaCierre)
        => hoy <= fechaCierre;

    public static bool ActaEditable(DateOnly hoy, DateTime fechaExamen)
        => PlazoVigente(hoy, DateOnly.FromDateTime(fechaExamen));
}
