using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Fila del acta de una mesa: alumno, estado y nota registrados por el profesor.</summary>
public sealed record ActaRow(InscripcionExamenDto Inscripcion)
{
    public string PersonaNombre => Inscripcion.PersonaNombre;

    public string PersonaDni => Inscripcion.PersonaDni;

    public EstadoInscripcionExamen Estado => Inscripcion.Estado;

    public string EstadoTexto => EnumTextos.EstadoInscripcionExamen(Estado);

    public string CondicionTexto => EnumTextos.CondicionCursada(Inscripcion.Condicion);

    public bool EsPresente => Estado == EstadoInscripcionExamen.Presente;

    public bool EsAusente => Estado == EstadoInscripcionExamen.Ausente;

    public string NotaTexto => Inscripcion.Nota is { } nota ? nota.ToString("0.##") : "—";

    public DateTime FechaInscripcion => Inscripcion.FechaInscripcion;
}

/// <summary>
/// Detalle de una mesa de examen: consulta de su acta. El cierre y la carga de notas
/// son responsabilidad del profesor desde la web; acá solo se consultan.
/// </summary>
public partial class ActaViewModel : PageViewModelBase
{
    private readonly IExamenesApi _api;
    private readonly INavigationService _navigation;

    private int? _idExamen;

    public ActaViewModel(IExamenesApi api, INavigationService navigation)
    {
        _api = api;
        _navigation = navigation;
    }

    public ObservableCollection<ActaRow> Acta { get; } = [];

    [ObservableProperty]
    private string _titulo = "Acta";

    [ObservableProperty]
    private string _detalle = string.Empty;

    [ObservableProperty]
    private string _resumen = string.Empty;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        _idExamen = _navigation.Context.IdExamen;

        if (_idExamen is null)
        {
            SetError("No se indicó la mesa de examen a mostrar.");
            return;
        }

        await LoadAsync(ct);
    }

    [RelayCommand]
    private Task RefrescarAsync() => LoadAsync(Token);

    [RelayCommand]
    private void Volver() => _navigation.AbrirExamenes();

    protected override async Task LoadAsync(CancellationToken ct)
    {
        if (_idExamen is not int idExamen)
            return;

        await RunGuardedAsync(async token =>
        {
            var examen = await _api.GetByIdAsync(idExamen, token);

            Titulo = $"Acta · {examen.MateriaNombre}";
            Detalle = BuildDetalle(examen);

            var inscripciones = await _api.GetInscripcionesAsync(idExamen, token);

            Acta.Clear();
            foreach (var inscripcion in inscripciones)
                Acta.Add(new ActaRow(inscripcion));

            Resumen = BuildResumen(inscripciones);
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        MostrarVacio = !IsBusy && Acta.Count == 0;
    }

    private static string BuildDetalle(ExamenDto examen)
    {
        var detalle = $"{examen.Fecha:dd/MM/yyyy HH:mm} · " +
                      (examen.PeriodoAnio is not null && examen.PeriodoTipo is not null
                          ? EnumTextos.Periodo(examen.PeriodoAnio.Value, examen.PeriodoTipo.Value)
                          : "Sin período");

        return string.IsNullOrWhiteSpace(examen.Aula)
            ? detalle
            : $"{detalle} · Aula {examen.Aula}";
    }

    private static string BuildResumen(IReadOnlyCollection<InscripcionExamenDto> inscripciones)
    {
        var ausentes = inscripciones.Count(i => i.Estado == EstadoInscripcionExamen.Ausente);
        var pendientes = inscripciones.Count(i => i.Estado == EstadoInscripcionExamen.Inscripto);

        var resumen = $"{Cantidad(inscripciones.Count, "inscripto", "inscriptos")} · " +
                      $"{Cantidad(ausentes, "ausente", "ausentes")}";

        return pendientes > 0
            ? $"{resumen} · {pendientes} sin cerrar"
            : resumen;
    }

    private static string Cantidad(int cantidad, string singular, string plural)
        => $"{cantidad} {(cantidad == 1 ? singular : plural)}";
}
