using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Web.Services;

/// <summary>Formato de presentación: fechas, notas y clases de badge por estado.</summary>
public static class UiFormat
{
    public static string Fecha(DateTime valor) => valor.ToString("dd/MM/yyyy");
    public static string FechaHora(DateTime valor) => valor.ToString("dd/MM/yyyy HH:mm");
    public static string Fecha(DateOnly valor) => valor.ToString("dd/MM/yyyy");
    public static string Nota(decimal? valor) => valor?.ToString("0.00") ?? "—";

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

        _ => "ga-badge ga-badge-neutral",
    };
}
