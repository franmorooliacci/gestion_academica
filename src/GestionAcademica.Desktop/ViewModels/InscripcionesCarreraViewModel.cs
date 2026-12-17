using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>
/// Operación de inscripciones a carrera: alta, consulta por carrera/estado y
/// cambio de estado del expediente. La reinscripción anual la hace el alumno
/// desde la web; acá solo se administra la inscripción.
/// </summary>
public partial class InscripcionesCarreraViewModel : PageViewModelBase
{
    private readonly IInscripcionesCarreraApi _api;
    private readonly IPersonasApi _personasApi;
    private readonly ICarrerasApi _carrerasApi;
    private readonly List<InscripcionCarreraDto> _todas = [];

    private List<PersonaDto> _personas = [];
    private List<CarreraDto> _carreras = [];
    private bool _actualizandoFiltros;

    public InscripcionesCarreraViewModel(
        IInscripcionesCarreraApi api,
        IPersonasApi personasApi,
        ICarrerasApi carrerasApi)
    {
        _api = api;
        _personasApi = personasApi;
        _carrerasApi = carrerasApi;

        EstadoFiltro = EstadosFiltro[0];
    }

    public ObservableCollection<InscripcionCarreraDto> Inscripciones { get; } = [];

    public ObservableCollection<OpcionSeleccion<CarreraDto?>> CarrerasFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<EstadoInscripcionCarrera?>> EstadosFiltro { get; } =
    [
        new(null, "Todos los estados"),
        new(EstadoInscripcionCarrera.Activa, "Activa"),
        new(EstadoInscripcionCarrera.Inactiva, "Inactiva"),
        new(EstadoInscripcionCarrera.Graduado, "Graduado"),
    ];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<CarreraDto?>? _carreraFiltro;

    [ObservableProperty]
    private OpcionSeleccion<EstadoInscripcionCarrera?>? _estadoFiltro;

    [ObservableProperty]
    private DateTime? _fechaDesdeFiltro;

    [ObservableProperty]
    private DateTime? _fechaHastaFiltro;

    [ObservableProperty]
    private bool _soloActivas = true;

    [ObservableProperty]
    private InscripcionCarreraDto? _selectedInscripcion;

    [ObservableProperty]
    private InscripcionCarreraEditorViewModel? _editor;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        await LoadCatalogosAsync(ct);
        await LoadAsync(ct);
    }

    partial void OnSearchTextChanged(string value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnCarreraFiltroChanged(OpcionSeleccion<CarreraDto?>? value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnEstadoFiltroChanged(OpcionSeleccion<EstadoInscripcionCarrera?>? value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnFechaDesdeFiltroChanged(DateTime? value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnFechaHastaFiltroChanged(DateTime? value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnSoloActivasChanged(bool value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    [RelayCommand]
    private Task RefrescarAsync() => LoadAsync(Token);

    [RelayCommand]
    private void Nueva()
    {
        Editor = new InscripcionCarreraEditorViewModel(
            null, _personas, _carreras, CarreraFiltro?.Valor?.Id);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private void Editar(InscripcionCarreraDto? inscripcion)
    {
        inscripcion ??= SelectedInscripcion;
        if (inscripcion is null)
            return;

        Editor = new InscripcionCarreraEditorViewModel(
            inscripcion, _personas, _carreras, null);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private void CancelarEdicion()
    {
        IsEditorOpen = false;
        Editor = null;
        SetError(null);
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        var editor = Editor;
        if (editor is null)
            return;

        var validationError = editor.Validate();
        if (validationError is not null)
        {
            SetError(validationError);
            return;
        }

        await RunGuardedAsync(async token =>
        {
            if (editor.EsAlta)
                await _api.CreateAsync(editor.ToCreateRequest(), token);
            else
                await _api.UpdateEstadoAsync(editor.Id!.Value, editor.ToEstadoRequest(), token);

            IsEditorOpen = false;
            Editor = null;
            await LoadAsync(token);
        }, Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var inscripciones = await _api.GetAllAsync(null, null, token);

            _todas.Clear();
            _todas.AddRange(inscripciones);
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadCatalogosAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var personas = await _personasApi.GetAllAsync(null, token);
        var carreras = await _carrerasApi.GetAllAsync(token);

        _personas = personas.ToList();
        _carreras = carreras.ToList();

        CarrerasFiltro.Clear();
        CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
        foreach (var carrera in _carreras.OrderBy(carrera => carrera.Nombre))
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));

        CarreraFiltro = CarrerasFiltro[0];
    }, ct, "No se pudieron cargar los catálogos. Revisá la conexión con la API.");

    protected override void Rebuild()
    {
        if (!_actualizandoFiltros)
            ReconstruirOpcionesFiltro();

        var selectedId = SelectedInscripcion?.Id;
        var visibles = AplicarFiltros()
            .OrderBy(inscripcion => inscripcion.PersonaNombre)
            .ThenBy(inscripcion => inscripcion.CarreraNombre)
            .ToList();

        Paginar(visibles, Inscripciones);

        SelectedInscripcion = Inscripciones.FirstOrDefault(inscripcion => inscripcion.Id == selectedId);
    }

    private IEnumerable<InscripcionCarreraDto> AplicarFiltros(
        bool carrera = true,
        bool estado = true,
        bool fechas = true,
        bool soloActivas = true,
        bool texto = true)
    {
        var term = SearchText.Trim();
        var idCarrera = CarreraFiltro?.Valor?.Id;
        var valorEstado = EstadoFiltro?.Valor;
        var filtrarActivas = soloActivas && SoloActivas && valorEstado is null;
        var desde = FechaDesdeFiltro?.Date;
        var hasta = FechaHastaFiltro?.Date;

        var consulta = _todas.AsEnumerable();
        if (carrera && idCarrera is not null)
            consulta = consulta.Where(inscripcion => inscripcion.IdCarrera == idCarrera);
        if (filtrarActivas)
            consulta = consulta.Where(inscripcion => inscripcion.Estado == EstadoInscripcionCarrera.Activa);
        if (estado && valorEstado is not null)
            consulta = consulta.Where(inscripcion => inscripcion.Estado == valorEstado);
        if (fechas && desde is not null)
            consulta = consulta.Where(inscripcion => inscripcion.FechaInscripcion.Date >= desde.Value);
        if (fechas && hasta is not null)
            consulta = consulta.Where(inscripcion => inscripcion.FechaInscripcion.Date <= hasta.Value);
        if (texto && term.Length > 0)
        {
            consulta = consulta.Where(inscripcion =>
                inscripcion.PersonaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                inscripcion.PersonaDni.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                inscripcion.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return consulta;
    }

    private void ReconstruirOpcionesFiltro()
    {
        _actualizandoFiltros = true;
        try
        {
            var idCarrera = CarreraFiltro?.Valor?.Id;
            var estadoActual = EstadoFiltro?.Valor;

            var carrerasBase = AplicarFiltros(carrera: false)
                .Select(inscripcion => inscripcion.IdCarrera).ToHashSet();
            CarrerasFiltro.Clear();
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
            foreach (var carrera in _carreras.Where(c => carrerasBase.Contains(c.Id)).OrderBy(c => c.Nombre))
                CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));
            CarreraFiltro = idCarrera is null
                ? CarrerasFiltro[0]
                : CarrerasFiltro.FirstOrDefault(o => o.Valor?.Id == idCarrera) ?? CarrerasFiltro[0];

            // Para listar estados disponibles se ignora tanto el estado elegido como
            // "Solo activas", que es el estado por defecto cuando no hay uno explícito.
            var estadosBase = AplicarFiltros(estado: false, soloActivas: false)
                .Select(inscripcion => inscripcion.Estado).ToHashSet();
            EstadosFiltro.Clear();
            EstadosFiltro.Add(new OpcionSeleccion<EstadoInscripcionCarrera?>(null, "Todos los estados"));
            foreach (var estado in Enum.GetValues<EstadoInscripcionCarrera>().Where(estadosBase.Contains))
            {
                EstadosFiltro.Add(new OpcionSeleccion<EstadoInscripcionCarrera?>(
                    estado, EnumTextos.EstadoInscripcionCarrera(estado)));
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
