using System.Collections.ObjectModel;
using System.Net.Http;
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

    public InscripcionesCarreraViewModel(
        IInscripcionesCarreraApi api,
        IPersonasApi personasApi,
        ICarrerasApi carrerasApi,
        SessionService session)
        : base(session)
    {
        _api = api;
        _personasApi = personasApi;
        _carrerasApi = carrerasApi;

        EstadoFiltro = EstadosFiltro[0];
    }

    public ObservableCollection<InscripcionCarreraDto> Inscripciones { get; } = [];

    public ObservableCollection<OpcionSeleccion<CarreraDto?>> CarrerasFiltro { get; } = [];

    public IReadOnlyList<OpcionSeleccion<EstadoInscripcionCarrera?>> EstadosFiltro { get; } =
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
    private InscripcionCarreraDto? _selectedInscripcion;

    [ObservableProperty]
    private InscripcionCarreraEditorViewModel? _editor;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _visibleCount;

    [ObservableProperty]
    private bool _mostrarVacio;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        await LoadCatalogosAsync(ct);
        await LoadAsync(ct);
    }

    partial void OnSearchTextChanged(string value) => Rebuild();

    partial void OnCarreraFiltroChanged(OpcionSeleccion<CarreraDto?>? value) => Rebuild();

    partial void OnEstadoFiltroChanged(OpcionSeleccion<EstadoInscripcionCarrera?>? value) => Rebuild();

    protected override void OnCarreraActivaChanged()
    {
        var idCarrera = CarreraActivaId;
        CarreraFiltro = CarrerasFiltro.FirstOrDefault(opcion => opcion.Valor?.Id == idCarrera)
                        ?? CarrerasFiltro.FirstOrDefault();
    }

    [RelayCommand]
    private Task RefrescarAsync() => LoadAsync(Token);

    [RelayCommand]
    private void Nueva()
    {
        Editor = new InscripcionCarreraEditorViewModel(
            null, _personas, _carreras, CarreraActivaId);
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

        IsBusy = true;
        SetError(null);

        try
        {
            if (editor.EsAlta)
                await _api.CreateAsync(editor.ToCreateRequest(), Token);
            else
                await _api.UpdateEstadoAsync(editor.Id!.Value, editor.ToEstadoRequest(), Token);

            IsEditorOpen = false;
            Editor = null;
            await LoadAsync(Token);
        }
        catch (OperationCanceledException)
        {
            // La pantalla se cerró mientras se guardaba: no hay nada que mostrar.
        }
        catch (ApiException ex)
        {
            SetError(ex.Message);
        }
        catch (HttpRequestException)
        {
            SetError("No se pudo conectar con la API.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        IsBusy = true;
        SetError(null);

        try
        {
            var inscripciones = await _api.GetAllAsync(null, null, ct);

            _todas.Clear();
            _todas.AddRange(inscripciones);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ApiException ex)
        {
            SetError(ex.Message);
        }
        catch (HttpRequestException)
        {
            SetError("No se pudo conectar con la API. Verificá que esté corriendo.");
        }
        finally
        {
            IsBusy = false;
            Rebuild();
        }
    }

    private async Task LoadCatalogosAsync(CancellationToken ct)
    {
        try
        {
            var personas = await _personasApi.GetAllAsync(null, ct);
            var carreras = await _carrerasApi.GetAllAsync(ct);

            _personas = personas.ToList();
            _carreras = carreras.ToList();

            CarrerasFiltro.Clear();
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
            foreach (var carrera in _carreras.OrderBy(carrera => carrera.Nombre))
                CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));

            OnCarreraActivaChanged();
        }
        catch (OperationCanceledException)
        {
        }
        catch (ApiException ex)
        {
            SetError(ex.Message);
        }
        catch (HttpRequestException)
        {
            SetError("No se pudieron cargar los catálogos. Revisá la conexión con la API.");
        }
    }

    private void Rebuild()
    {
        var selectedId = SelectedInscripcion?.Id;
        var term = SearchText.Trim();
        var idCarrera = CarreraFiltro?.Valor?.Id;
        var estado = EstadoFiltro?.Valor;

        var visibles = _todas
            .Where(inscripcion =>
                (idCarrera is null || inscripcion.IdCarrera == idCarrera) &&
                (estado is null || inscripcion.Estado == estado) &&
                (term.Length == 0 ||
                 inscripcion.PersonaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 inscripcion.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(inscripcion => inscripcion.PersonaNombre)
            .ThenBy(inscripcion => inscripcion.CarreraNombre);

        Inscripciones.Clear();
        foreach (var inscripcion in visibles)
            Inscripciones.Add(inscripcion);

        SelectedInscripcion = Inscripciones.FirstOrDefault(
            inscripcion => inscripcion.Id == selectedId);

        TotalCount = _todas.Count;
        VisibleCount = Inscripciones.Count;
        MostrarVacio = !IsBusy && Inscripciones.Count == 0;
    }
}
