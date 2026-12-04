using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Operación de asignaciones docentes por materia y comisión.</summary>
public partial class AsignacionesDocentesViewModel : PageViewModelBase
{
    private readonly IAsignacionesDocentesApi _api;
    private readonly IMateriasApi _materiasApi;
    private readonly IPersonasApi _personasApi;
    private readonly IComisionesApi _comisionesApi;
    private readonly ICarrerasApi _carrerasApi;
    private readonly IConfirmationService _confirmation;
    private readonly List<AsignacionDocenteDto> _todas = [];

    private List<MateriaDto> _materias = [];
    private List<PersonaDto> _docentes = [];
    private List<ComisionDto> _comisiones = [];

    public AsignacionesDocentesViewModel(
        IAsignacionesDocentesApi api,
        IMateriasApi materiasApi,
        IPersonasApi personasApi,
        IComisionesApi comisionesApi,
        ICarrerasApi carrerasApi,
        IConfirmationService confirmation)
    {
        _api = api;
        _materiasApi = materiasApi;
        _personasApi = personasApi;
        _comisionesApi = comisionesApi;
        _carrerasApi = carrerasApi;
        _confirmation = confirmation;
    }

    public ObservableCollection<AsignacionDocenteDto> Asignaciones { get; } = [];

    public ObservableCollection<OpcionSeleccion<MateriaDto?>> MateriasFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<PersonaDto?>> DocentesFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<CarreraDto?>> CarrerasFiltro { get; } = [];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<MateriaDto?>? _materiaFiltro;

    [ObservableProperty]
    private OpcionSeleccion<PersonaDto?>? _docenteFiltro;

    [ObservableProperty]
    private OpcionSeleccion<CarreraDto?>? _carreraFiltro;

    [ObservableProperty]
    private DateTime? _fechaDesdeFiltro;

    [ObservableProperty]
    private DateTime? _fechaHastaFiltro;

    [ObservableProperty]
    private bool _soloActivas = true;

    [ObservableProperty]
    private AsignacionDocenteDto? _selectedAsignacion;

    [ObservableProperty]
    private AsignacionEditorViewModel? _editor;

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

    partial void OnDocenteFiltroChanged(OpcionSeleccion<PersonaDto?>? value)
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

    [RelayCommand]
    private void Nueva()
    {
        Editor = new AsignacionEditorViewModel(
            null, _materias, _docentes, _comisiones, CarreraFiltro?.Valor?.Id);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private void Editar(AsignacionDocenteDto? asignacion)
    {
        asignacion ??= SelectedAsignacion;
        if (asignacion is null)
            return;

        Editor = new AsignacionEditorViewModel(asignacion, _materias, _docentes, _comisiones);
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
                await _api.UpdateAsync(editor.Id!.Value, editor.ToUpdateRequest(), token);

            IsEditorOpen = false;
            Editor = null;
            await LoadAsync(token);
        }, Token);
    }

    [RelayCommand]
    private async Task DarDeBajaAsync()
    {
        var asignacion = SelectedAsignacion;
        if (asignacion is null)
            return;

        var confirmado = await _confirmation.ConfirmAsync(
            "Dar de baja asignación",
            $"¿Dar de baja la asignación de {asignacion.DocenteNombre} en {asignacion.MateriaNombre}?\n\nQuedará inactiva.",
            "Dar de baja");

        if (!confirmado)
            return;

        await RunGuardedAsync(async token =>
        {
            await _api.DeleteAsync(asignacion.Id, token);
            await LoadAsync(token);
        }, Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var asignaciones = await _api.GetAllAsync(null, null, token);

            _todas.Clear();
            _todas.AddRange(asignaciones);
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadCatalogosAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var materias = await _materiasApi.GetAllAsync(null, token);
        var personas = await _personasApi.GetAllAsync(null, token);
        var comisiones = await _comisionesApi.GetAllAsync(null, null, token);
        var carreras = await _carrerasApi.GetAllAsync(token);

        _materias = materias.ToList();
        MateriasPorId = _materias.ToDictionary(materia => materia.Id);
        _docentes = personas
            .Where(persona => persona.Activo &&
                              persona.Roles.Any(rol => rol.Nombre == AppRoles.Profesor))
            .OrderBy(persona => persona.Apellido)
            .ThenBy(persona => persona.Nombre)
            .ToList();
        _comisiones = comisiones.ToList();

        MateriasFiltro.Clear();
        MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(null, "Todas las materias"));
        foreach (var materia in _materias)
            MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(materia, $"{materia.Codigo} · {materia.Nombre}"));

        DocentesFiltro.Clear();
        DocentesFiltro.Add(new OpcionSeleccion<PersonaDto?>(null, "Todos los docentes"));
        foreach (var docente in _docentes)
            DocentesFiltro.Add(new OpcionSeleccion<PersonaDto?>(docente, $"{docente.Apellido}, {docente.Nombre}"));

        CarrerasFiltro.Clear();
        CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
        foreach (var carrera in carreras.OrderBy(carrera => carrera.Nombre))
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));

        MateriaFiltro = MateriasFiltro[0];
        DocenteFiltro = DocentesFiltro[0];
        CarreraFiltro = CarrerasFiltro[0];
    }, ct, "No se pudieron cargar los catálogos. Revisá la conexión con la API.");

    protected override void Rebuild()
    {
        var selectedId = SelectedAsignacion?.Id;
        var term = SearchText.Trim();
        var idMateria = MateriaFiltro?.Valor?.Id;
        var idPersona = DocenteFiltro?.Valor?.Id;
        var idCarrera = CarreraFiltro?.Valor?.Id;
        var desde = FechaDesdeFiltro?.Date;
        var hasta = FechaHastaFiltro?.Date;

        var visibles = _todas
            .Where(asignacion =>
                (!SoloActivas || asignacion.Activo) &&
                (idMateria is null || asignacion.IdMateria == idMateria) &&
                (idPersona is null || asignacion.IdPersona == idPersona) &&
                PerteneceACarrera(asignacion.IdMateria, idCarrera) &&
                (desde is null || asignacion.FechaDesde.ToDateTime(TimeOnly.MinValue) >= desde) &&
                (hasta is null || asignacion.FechaDesde.ToDateTime(TimeOnly.MinValue) <= hasta) &&
                (term.Length == 0 ||
                 asignacion.DocenteNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 asignacion.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Paginar(visibles, Asignaciones);

        SelectedAsignacion = Asignaciones.FirstOrDefault(asignacion => asignacion.Id == selectedId);
    }
}
