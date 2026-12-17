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
    private List<CarreraDto> _carreras = [];
    private bool _actualizandoFiltros;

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
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnMateriaFiltroChanged(OpcionSeleccion<MateriaDto?>? value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnDocenteFiltroChanged(OpcionSeleccion<PersonaDto?>? value)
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
        _carreras = carreras.ToList();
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
        if (!_actualizandoFiltros)
            ReconstruirOpcionesFiltro();

        var selectedId = SelectedAsignacion?.Id;
        var visibles = AplicarFiltros().ToList();

        Paginar(visibles, Asignaciones);

        SelectedAsignacion = Asignaciones.FirstOrDefault(asignacion => asignacion.Id == selectedId);
    }

    private IEnumerable<AsignacionDocenteDto> AplicarFiltros(
        bool materia = true,
        bool docente = true,
        bool carrera = true,
        bool fechas = true,
        bool soloActivas = true,
        bool texto = true)
    {
        var term = SearchText.Trim();
        var idMateria = MateriaFiltro?.Valor?.Id;
        var idPersona = DocenteFiltro?.Valor?.Id;
        var idCarrera = CarreraFiltro?.Valor?.Id;
        var desde = FechaDesdeFiltro?.Date;
        var hasta = FechaHastaFiltro?.Date;

        var consulta = _todas.AsEnumerable();
        if (soloActivas && SoloActivas)
            consulta = consulta.Where(a => a.Activo);
        if (materia && idMateria is not null)
            consulta = consulta.Where(a => a.IdMateria == idMateria);
        if (docente && idPersona is not null)
            consulta = consulta.Where(a => a.IdPersona == idPersona);
        if (carrera && idCarrera is not null)
            consulta = consulta.Where(a => PerteneceACarrera(a.IdMateria, idCarrera));
        if (fechas && desde is { } fechaDesde)
            consulta = consulta.Where(a => a.FechaDesde.ToDateTime(TimeOnly.MinValue) >= fechaDesde);
        if (fechas && hasta is { } fechaHasta)
            consulta = consulta.Where(a => a.FechaDesde.ToDateTime(TimeOnly.MinValue) <= fechaHasta);
        if (texto && term.Length > 0)
        {
            consulta = consulta.Where(a =>
                a.DocenteNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.PersonaDni.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return consulta;
    }

    private void ReconstruirOpcionesFiltro()
    {
        _actualizandoFiltros = true;
        try
        {
            var idMateria = MateriaFiltro?.Valor?.Id;
            var idDocente = DocenteFiltro?.Valor?.Id;
            var idCarrera = CarreraFiltro?.Valor?.Id;

            var materiasBase = AplicarFiltros(materia: false).Select(a => a.IdMateria).ToHashSet();
            var materias = _materias
                .Where(m => materiasBase.Contains(m.Id))
                .OrderBy(m => m.Codigo).ThenBy(m => m.Nombre)
                .ToList();
            MateriasFiltro.Clear();
            MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(null, "Todas las materias"));
            foreach (var materia in materias)
                MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(materia, $"{materia.Codigo} · {materia.Nombre}"));
            MateriaFiltro = Seleccionar(MateriasFiltro, idMateria, o => o.Valor?.Id);

            var docentesBase = AplicarFiltros(docente: false).Select(a => a.IdPersona).ToHashSet();
            var docentes = _docentes.Where(d => docentesBase.Contains(d.Id)).ToList();
            DocentesFiltro.Clear();
            DocentesFiltro.Add(new OpcionSeleccion<PersonaDto?>(null, "Todos los docentes"));
            foreach (var docente in docentes)
                DocentesFiltro.Add(new OpcionSeleccion<PersonaDto?>(docente, docente.NombreCompleto));
            DocenteFiltro = Seleccionar(DocentesFiltro, idDocente, o => o.Valor?.Id);

            var carrerasBase = AplicarFiltros(carrera: false)
                .Select(a => MateriasPorId.TryGetValue(a.IdMateria, out var m) ? m.IdCarrera : (int?)null)
                .Where(id => id is not null)
                .Select(id => id!.Value)
                .ToHashSet();
            var carreras = _carreras.Where(c => carrerasBase.Contains(c.Id)).OrderBy(c => c.Nombre).ToList();
            CarrerasFiltro.Clear();
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
            foreach (var carrera in carreras)
                CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));
            CarreraFiltro = Seleccionar(CarrerasFiltro, idCarrera, o => o.Valor?.Id);
        }
        finally
        {
            _actualizandoFiltros = false;
        }
    }

    private static OpcionSeleccion<T?> Seleccionar<T>(
        IEnumerable<OpcionSeleccion<T?>> opciones, int? id, Func<OpcionSeleccion<T?>, int?> idDe)
        where T : class
    {
        var lista = opciones.ToList();
        return id is null
            ? lista[0]
            : lista.FirstOrDefault(o => idDe(o) == id) ?? lista[0];
    }
}
