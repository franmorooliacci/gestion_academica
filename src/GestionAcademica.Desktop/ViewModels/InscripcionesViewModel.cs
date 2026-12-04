using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Fila de la grilla de inscripciones a comisión con materia y período resueltos.</summary>
public sealed record InscripcionComisionRow(
    InscripcionComisionDto Inscripcion,
    int? IdMateria,
    int? IdPeriodo,
    string PeriodoTexto)
{
    public string PersonaNombre => Inscripcion.PersonaNombre;

    public string MateriaNombre => Inscripcion.MateriaNombre;

    public string ComisionCodigo => Inscripcion.ComisionCodigo;

    public EstadoInscripcionComision Estado => Inscripcion.Estado;

    public string EstadoTexto => EnumTextos.EstadoInscripcionComision(Estado);

    public bool EsEnEspera => Estado == EstadoInscripcionComision.EnEspera;

    public bool EsBaja => Estado == EstadoInscripcionComision.Baja;

    public string CondicionTexto => Inscripcion.Condicion is { } condicion
        ? EnumTextos.CondicionCursada(condicion)
        : "—";

    public DateTime FechaInscripcion => Inscripcion.FechaInscripcion;
}

/// <summary>Consulta de solo lectura de las inscripciones a comisión.</summary>
public partial class InscripcionesViewModel : PageViewModelBase
{
    private readonly IInscripcionesComisionApi _api;
    private readonly IMateriasApi _materiasApi;
    private readonly IPeriodosApi _periodosApi;
    private readonly IComisionesApi _comisionesApi;
    private readonly ICarrerasApi _carrerasApi;
    private readonly List<InscripcionComisionRow> _todas = [];

    private Dictionary<int, ComisionDto> _comisionesPorId = [];
    private Dictionary<int, string> _periodosPorId = [];

    public InscripcionesViewModel(
        IInscripcionesComisionApi api,
        IMateriasApi materiasApi,
        IPeriodosApi periodosApi,
        IComisionesApi comisionesApi,
        ICarrerasApi carrerasApi)
    {
        _api = api;
        _materiasApi = materiasApi;
        _periodosApi = periodosApi;
        _comisionesApi = comisionesApi;
        _carrerasApi = carrerasApi;

        EstadoFiltro = EstadosFiltro[0];
    }

    public ObservableCollection<InscripcionComisionRow> Inscripciones { get; } = [];

    public ObservableCollection<OpcionSeleccion<MateriaDto?>> MateriasFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<PeriodoDto?>> PeriodosFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<CarreraDto?>> CarrerasFiltro { get; } = [];

    public IReadOnlyList<OpcionSeleccion<EstadoInscripcionComision?>> EstadosFiltro { get; } =
    [
        new(null, "Todos los estados"),
        new(EstadoInscripcionComision.Inscripto, "Inscripto"),
        new(EstadoInscripcionComision.EnEspera, "En espera"),
        new(EstadoInscripcionComision.Baja, "Baja"),
    ];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<MateriaDto?>? _materiaFiltro;

    [ObservableProperty]
    private OpcionSeleccion<PeriodoDto?>? _periodoFiltro;

    [ObservableProperty]
    private OpcionSeleccion<EstadoInscripcionComision?>? _estadoFiltro;

    [ObservableProperty]
    private OpcionSeleccion<CarreraDto?>? _carreraFiltro;

    [ObservableProperty]
    private DateTime? _fechaDesdeFiltro;

    [ObservableProperty]
    private DateTime? _fechaHastaFiltro;

    [ObservableProperty]
    private bool _soloActivas = true;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        await LoadCatalogosAsync(ct);
        await LoadAsync(ct);
    }

    partial void OnSearchTextChanged(string value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnMateriaFiltroChanged(OpcionSeleccion<MateriaDto?>? value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnPeriodoFiltroChanged(OpcionSeleccion<PeriodoDto?>? value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnEstadoFiltroChanged(OpcionSeleccion<EstadoInscripcionComision?>? value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnCarreraFiltroChanged(OpcionSeleccion<CarreraDto?>? value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnFechaDesdeFiltroChanged(DateTime? value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnFechaHastaFiltroChanged(DateTime? value)
    {
        ResetPage();
        Rebuild();
    }

    partial void OnSoloActivasChanged(bool value)
    {
        ResetPage();
        Rebuild();
    }

    [RelayCommand]
    private Task RefrescarAsync() => LoadAsync(Token);

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var inscripciones = await _api.GetAllAsync(null, token);

            _todas.Clear();
            _todas.AddRange(inscripciones
                .Select(ToRow)
                .OrderByDescending(inscripcion => inscripcion.FechaInscripcion));
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadCatalogosAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var materias = await _materiasApi.GetAllAsync(null, token);
        var periodos = await _periodosApi.GetAllAsync(token);
        var comisiones = await _comisionesApi.GetAllAsync(null, null, token);
        var carreras = await _carrerasApi.GetAllAsync(token);

        _comisionesPorId = comisiones.ToDictionary(comision => comision.Id);
        MateriasPorId = materias.ToDictionary(materia => materia.Id);
        _periodosPorId = periodos.ToDictionary(
            periodo => periodo.Id,
            periodo => EnumTextos.Periodo(periodo.Anio, periodo.Tipo));

        MateriasFiltro.Clear();
        MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(null, "Todas las materias"));
        foreach (var materia in materias.OrderBy(materia => materia.Nombre))
            MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(materia, $"{materia.Codigo} · {materia.Nombre}"));

        PeriodosFiltro.Clear();
        PeriodosFiltro.Add(new OpcionSeleccion<PeriodoDto?>(null, "Todos los períodos"));
        foreach (var periodo in periodos.OrderByDescending(periodo => periodo.Anio).ThenBy(periodo => periodo.Tipo))
        {
            PeriodosFiltro.Add(new OpcionSeleccion<PeriodoDto?>(
                periodo,
                EnumTextos.Periodo(periodo.Anio, periodo.Tipo)));
        }

        CarrerasFiltro.Clear();
        CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
        foreach (var carrera in carreras.OrderBy(carrera => carrera.Nombre))
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));

        MateriaFiltro = MateriasFiltro[0];
        PeriodoFiltro = PeriodosFiltro[0];
        CarreraFiltro = CarrerasFiltro[0];
    }, ct, "No se pudieron cargar los catálogos. Revisá la conexión con la API.");

    private InscripcionComisionRow ToRow(InscripcionComisionDto inscripcion)
    {
        _comisionesPorId.TryGetValue(inscripcion.IdComision, out var comision);

        var periodoTexto = comision is not null
                           && _periodosPorId.TryGetValue(comision.IdPeriodo, out var periodo)
            ? periodo
            : "—";

        return new InscripcionComisionRow(
            inscripcion,
            comision?.IdMateria,
            comision?.IdPeriodo,
            periodoTexto);
    }

    protected override void Rebuild()
    {
        var term = SearchText.Trim();
        var idMateria = MateriaFiltro?.Valor?.Id;
        var idPeriodo = PeriodoFiltro?.Valor?.Id;
        var estado = EstadoFiltro?.Valor;
        // El checkbox "Solo activas" excluye las bajas cuando no se filtró un estado.
        var filtrarActivas = SoloActivas && estado is null;
        var idCarrera = CarreraFiltro?.Valor?.Id;
        var desde = FechaDesdeFiltro?.Date;
        var hasta = FechaHastaFiltro?.Date;

        var visibles = _todas
            .Where(row =>
                (filtrarActivas is false || row.Estado != EstadoInscripcionComision.Baja) &&
                (estado is null || row.Estado == estado) &&
                (idMateria is null || row.IdMateria == idMateria) &&
                (idPeriodo is null || row.IdPeriodo == idPeriodo) &&
                PerteneceACarrera(row.IdMateria, idCarrera) &&
                (desde is null || row.FechaInscripcion.Date >= desde) &&
                (hasta is null || row.FechaInscripcion.Date <= hasta) &&
                (term.Length == 0 ||
                 row.PersonaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 row.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 row.ComisionCodigo.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Paginar(visibles, Inscripciones);
    }
}
