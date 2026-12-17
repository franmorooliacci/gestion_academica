using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Fila del listado de inscriptos de una comisión.</summary>
public sealed record InscripcionComisionRow(InscripcionComisionDto Inscripcion)
{
    public string PersonaNombre => Inscripcion.PersonaNombre;

    public string PersonaDni => Inscripcion.PersonaDni;

    public string CarreraNombre => Inscripcion.CarreraNombre;

    public EstadoInscripcionComision Estado => Inscripcion.Estado;

    public string EstadoTexto => EnumTextos.EstadoInscripcionComision(Estado);

    public bool EsEnEspera => Estado == EstadoInscripcionComision.EnEspera;

    public string CondicionTexto => Inscripcion.Condicion is { } condicion
        ? EnumTextos.CondicionCursada(condicion)
        : "—";

    public DateTime FechaInscripcion => Inscripcion.FechaInscripcion;
}

/// <summary>
/// Detalle de una comisión: consulta de sus inscriptos vigentes (inscriptos y en espera).
/// Las altas y bajas las generan los alumnos desde la web; acá solo se consultan.
/// </summary>
public partial class ComisionInscriptosViewModel : PageViewModelBase
{
    private readonly IInscripcionesComisionApi _api;
    private readonly IComisionesApi _comisionesApi;
    private readonly IPeriodosApi _periodosApi;
    private readonly INavigationService _navigation;
    private readonly List<InscripcionComisionRow> _todas = [];

    private int? _idComision;
    private bool _actualizandoFiltros;

    public ComisionInscriptosViewModel(
        IInscripcionesComisionApi api,
        IComisionesApi comisionesApi,
        IPeriodosApi periodosApi,
        INavigationService navigation)
    {
        _api = api;
        _comisionesApi = comisionesApi;
        _periodosApi = periodosApi;
        _navigation = navigation;

        EstadoFiltro = EstadosFiltro[0];
    }

    public ObservableCollection<InscripcionComisionRow> Inscripciones { get; } = [];

    public ObservableCollection<OpcionSeleccion<EstadoInscripcionComision?>> EstadosFiltro { get; } =
    [
        new(null, "Todos los estados"),
        new(EstadoInscripcionComision.Inscripto, "Inscripto"),
        new(EstadoInscripcionComision.EnEspera, "En espera"),
    ];

    [ObservableProperty]
    private string _titulo = "Inscriptos";

    [ObservableProperty]
    private string _detalle = string.Empty;

    [ObservableProperty]
    private string _resumen = string.Empty;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<EstadoInscripcionComision?>? _estadoFiltro;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        _idComision = _navigation.Context.IdComision;

        if (_idComision is not int idComision)
        {
            SetError("No se indicó la comisión a mostrar.");
            return;
        }

        await LoadComisionAsync(idComision, ct);

        if (HasError)
            return;

        await LoadAsync(ct);
    }

    partial void OnSearchTextChanged(string value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnEstadoFiltroChanged(OpcionSeleccion<EstadoInscripcionComision?>? value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    [RelayCommand]
    private async Task RefrescarAsync()
    {
        if (_idComision is not int idComision)
            return;

        await LoadComisionAsync(idComision, Token);

        if (HasError)
            return;

        await LoadAsync(Token);
    }

    [RelayCommand]
    private void Volver() => _navigation.AbrirComisiones();

    protected override async Task LoadAsync(CancellationToken ct)
    {
        if (_idComision is not int idComision)
            return;

        await RunGuardedAsync(async token =>
        {
            var inscripciones = await _api.GetAllAsync(idComision, token);

            _todas.Clear();
            _todas.AddRange(inscripciones
                .Where(inscripcion => inscripcion.Estado != EstadoInscripcionComision.Baja)
                .Select(inscripcion => new InscripcionComisionRow(inscripcion))
                .OrderBy(row => row.PersonaNombre));

            Resumen = BuildResumen(_todas);
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadComisionAsync(int idComision, CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var comision = await _comisionesApi.GetByIdAsync(idComision, token);
        var periodos = await _periodosApi.GetAllAsync(token);
        var periodo = periodos.FirstOrDefault(p => p.Id == comision.IdPeriodo);

        Titulo = $"Inscriptos · {comision.MateriaNombre}";

        var partes = new[]
        {
            $"Comisión {comision.Codigo}",
            EnumTextos.Turno(comision.Turno),
            EnumTextos.ModalidadDictado(comision.ModalidadDictado),
            periodo is null ? null : EnumTextos.Periodo(periodo.Anio, periodo.Tipo),
        };

        Detalle = string.Join(" · ", partes.Where(parte => !string.IsNullOrWhiteSpace(parte)));
    }, ct, "No se pudo cargar la comisión. Verificá que la API esté corriendo.");

    private static string BuildResumen(IReadOnlyCollection<InscripcionComisionRow> filas)
    {
        var inscriptos = filas.Count(row => row.Estado == EstadoInscripcionComision.Inscripto);
        var enEspera = filas.Count(row => row.EsEnEspera);

        return $"{Cantidad(inscriptos, "inscripto", "inscriptos")} · " +
               $"{Cantidad(enEspera, "en espera", "en espera")}";
    }

    private static string Cantidad(int cantidad, string singular, string plural)
        => $"{cantidad} {(cantidad == 1 ? singular : plural)}";

    protected override void Rebuild()
    {
        if (!_actualizandoFiltros)
            ReconstruirOpcionesFiltro();

        var term = SearchText.Trim();
        var estado = EstadoFiltro?.Valor;

        var visibles = _todas
            .Where(row =>
                (estado is null || row.Estado == estado) &&
                (term.Length == 0 ||
                 row.PersonaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 row.PersonaDni.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 row.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Paginar(visibles, Inscripciones);
    }

    private void ReconstruirOpcionesFiltro()
    {
        _actualizandoFiltros = true;
        try
        {
            var estadoActual = EstadoFiltro?.Valor;
            var term = SearchText.Trim();
            var estadosBase = _todas
                .Where(row => term.Length == 0 ||
                              row.PersonaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                              row.PersonaDni.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                              row.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase))
                .Select(row => row.Estado)
                .ToHashSet();

            EstadosFiltro.Clear();
            EstadosFiltro.Add(new OpcionSeleccion<EstadoInscripcionComision?>(null, "Todos los estados"));
            foreach (var estado in Enum.GetValues<EstadoInscripcionComision>()
                         .Where(e => e != EstadoInscripcionComision.Baja && estadosBase.Contains(e)))
            {
                EstadosFiltro.Add(new OpcionSeleccion<EstadoInscripcionComision?>(
                    estado, EnumTextos.EstadoInscripcionComision(estado)));
            }

            EstadoFiltro = estadoActual is null
                ? EstadosFiltro[0]
                : EstadosFiltro.FirstOrDefault(o => o.Valor == estadoActual) ?? EstadosFiltro[0];
        }
        finally
        {
            _actualizandoFiltros = false;
        }
    }
}
