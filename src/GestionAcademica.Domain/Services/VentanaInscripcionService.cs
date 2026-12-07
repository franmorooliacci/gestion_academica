namespace GestionAcademica.Domain.Services;

/// <summary>
/// Regla temporal de inscripción: el alumno solo puede anotarse o darse de baja antes
/// del inicio del cursado o de la fecha del examen. El mismo día del inicio ya queda
/// fuera del plazo. Es lógica pura para poder testearla sin base de datos.
/// </summary>
public static class VentanaInscripcionService
{
    /// <summary>Verdadero si hoy es estrictamente anterior al inicio del cursado.</summary>
    public static bool EstaAntesDelInicio(DateOnly fechaInicio, DateOnly hoy)
        => hoy < fechaInicio;

    /// <summary>Verdadero si hoy es estrictamente anterior al día del examen.</summary>
    public static bool EstaAntesDelInicio(DateTime fechaExamen, DateOnly hoy)
        => hoy < DateOnly.FromDateTime(fechaExamen);
}
