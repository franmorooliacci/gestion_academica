using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Web.Services;

/// <summary>Formato de presentación: fechas, notas y clases de badge por estado.</summary>
public static class UiFormat
{
    public static string Fecha(DateTime valor) => valor.ToString("dd/MM/yyyy");
    public static string FechaHora(DateTime valor) => valor.ToString("dd/MM/yyyy HH:mm");
    public static string Fecha(DateOnly valor) => valor.ToString("dd/MM/yyyy");
    public static string Nota(decimal? valor) => valor?.ToString("0.00") ?? "—";

    /// <summary>
    /// Estado de la materia para una cursada: si el final está aprobado (nota ≥ mínimo
    /// aprobatorio) muestra "Aprobada"; si no, la condición de la cursada. Evita mostrar
    /// "Inscripto" en cursadas ya resueltas o históricas.
    /// </summary>
    public static string EstadoCursada(
        InscripcionComisionDto cursada, IReadOnlySet<int> materiasAprobadas)
    {
        if (cursada.Estado == EstadoInscripcionComision.EnEspera)
            return "En espera";
        if (cursada.Estado == EstadoInscripcionComision.Baja)
            return "Baja";

        if (materiasAprobadas.Contains(cursada.IdMateria))
            return "Aprobada";

        return cursada.Condicion switch
        {
            CondicionCursada.Regular => "Regular",
            CondicionCursada.Libre => "Libre",
            _ => "Cursando",
        };
    }

    public static string BadgeCursada(
        InscripcionComisionDto cursada, IReadOnlySet<int> materiasAprobadas)
        => EstadoCursada(cursada, materiasAprobadas) switch
        {
            "Aprobada" => "ga-badge ga-badge-success",
            "En espera" => "ga-badge ga-badge-warning",
            "Baja" => "ga-badge ga-badge-danger",
            "Regular" => "ga-badge ga-badge-accent",
            "Libre" => "ga-badge ga-badge-danger",
            _ => "ga-badge ga-badge-warning",
        };

    /// <summary>
    /// Correlatividades que al alumno todavía le faltan aprobar para cursar una materia.
    /// </summary>
    public static string RequisitosPendientes(IReadOnlyList<CorrelatividadEstadoDto> correlatividades)
    {
        var pendientes = correlatividades
            .Where(c => !c.Cumple)
            .Select(c => c.MateriaRequisitoNombre)
            .ToList();

        return pendientes.Count == 0
            ? "—"
            : $"Falta aprobar: {string.Join(", ", pendientes)}";
    }

    public static string BadgeClass(object? valor) => valor switch
    {
        EstadoInscripcionCarrera.Activa => "ga-badge ga-badge-success",
        EstadoInscripcionCarrera.Graduado => "ga-badge ga-badge-accent",
        EstadoInscripcionCarrera.Inactiva => "ga-badge ga-badge-neutral",

        EstadoInscripcionComision.Inscripto => "ga-badge ga-badge-success",
        EstadoInscripcionComision.EnEspera => "ga-badge ga-badge-warning",
        EstadoInscripcionComision.Baja => "ga-badge ga-badge-danger",

        EstadoInscripcionExamen.Presente => "ga-badge ga-badge-success",
        EstadoInscripcionExamen.Inscripto => "ga-badge ga-badge-accent",
        EstadoInscripcionExamen.Ausente => "ga-badge ga-badge-danger",

        CondicionCursada.Regular => "ga-badge ga-badge-success",
        CondicionCursada.Libre => "ga-badge ga-badge-danger",

        EstadoMateria.Aprobada => "ga-badge ga-badge-success",
        EstadoMateria.Regular => "ga-badge ga-badge-accent",
        EstadoMateria.Cursando => "ga-badge ga-badge-warning",
        EstadoMateria.Habilitada => "ga-badge ga-badge-neutral",
        EstadoMateria.NoHabilitada => "ga-badge ga-badge-danger",

        _ => "ga-badge ga-badge-neutral",
    };
}
