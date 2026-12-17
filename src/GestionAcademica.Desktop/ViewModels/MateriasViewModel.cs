using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Fila de la grilla de materias: DTO + nombre de carrera resuelto.</summary>
public sealed record MateriaRow(MateriaDto Materia, string CarreraNombre)
{
    public int Id => Materia.Id;

    public string Codigo => Materia.Codigo;

    public string Nombre => Materia.Nombre;

    public short AnioEnCarrera => Materia.AnioEnCarrera;

    public RegimenCursada RegimenCursada => Materia.RegimenCursada;

    public int CargaHorariaTotal => Materia.CargaHorariaTotal;

    public bool Activa => Materia.Activa;
}

/// <summary>Operación de materias y correlatividades: grilla densa + editor lateral.</summary>
public partial class MateriasViewModel : PageViewModelBase
{
    private readonly IMateriasApi _api;
    private readonly ICarrerasApi _carrerasApi;
    private readonly IConfirmationService _confirmation;
    private readonly List<MateriaRow> _todas = [];

    private List<CarreraDto> _carreras = [];
    private List<MateriaDto> _materias = [];
    private bool _actualizandoFiltros;

    public MateriasViewModel(
        IMateriasApi api,
        ICarrerasApi carrerasApi,
        IConfirmationService confirmation)
    {
        _api = api;
        _carrerasApi = carrerasApi;
        _confirmation = confirmation;
    }

    public ObservableCollection<MateriaRow> Materias { get; } = [];

    public ObservableCollection<OpcionSeleccion<CarreraDto?>> CarrerasFiltro { get; } = [];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<CarreraDto?>? _carreraFiltro;

    [ObservableProperty]
    private bool _soloActivas = true;

    [ObservableProperty]
    private MateriaRow? _selectedMateria;

    [ObservableProperty]
    private MateriaEditorViewModel? _editor;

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
        Editor = new MateriaEditorViewModel(
            null,
            _carreras,
            _materias,
            CarreraFiltro?.Valor?.Id);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private async Task EditarAsync(MateriaRow? materia)
    {
        materia ??= SelectedMateria;
        if (materia is null)
            return;

        var editor = new MateriaEditorViewModel(materia.Materia, _carreras, _materias);
        Editor = editor;
        IsEditorOpen = true;
        SetError(null);

        await RunGuardedAsync(
            token => CargarCorrelatividadesAsync(editor, token),
            Token,
            "No se pudieron cargar las correlatividades.");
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
        var materia = SelectedMateria;
        if (materia is null)
            return;

        var confirmado = await _confirmation.ConfirmAsync(
            "Dar de baja materia",
            $"¿Dar de baja la materia {materia.Codigo} · {materia.Nombre}?\n\nQuedará inactiva.",
            "Dar de baja");

        if (!confirmado)
            return;

        await RunGuardedAsync(async token =>
        {
            await _api.DeleteAsync(materia.Id, token);
            await LoadAsync(token);
        }, Token);
    }

    [RelayCommand]
    private async Task AgregarCorrelatividadAsync()
    {
        var editor = Editor;
        if (editor?.Id is not int idMateria)
            return;

        if (editor.RequisitoSeleccionado is null)
        {
            SetError("Elegí la materia requisito antes de agregar la correlatividad.");
            return;
        }

        await RunGuardedAsync(async token =>
        {
            await _api.AddCorrelatividadAsync(
                idMateria,
                new CrearCorrelatividadRequest(editor.RequisitoSeleccionado.Valor.Id),
                token);

            await CargarCorrelatividadesAsync(editor, token);
            editor.RequisitoSeleccionado = null;
        }, Token);
    }

    [RelayCommand]
    private async Task QuitarCorrelatividadAsync(CorrelatividadDto? correlatividad)
    {
        var editor = Editor;
        if (correlatividad is null || editor?.Id is not int idMateria)
            return;

        var confirmado = await _confirmation.ConfirmAsync(
            "Quitar correlatividad",
            $"¿Quitar la correlatividad con {correlatividad.MateriaRequisitoNombre}?",
            "Quitar");

        if (!confirmado)
            return;

        await RunGuardedAsync(async token =>
        {
            await _api.DeleteCorrelatividadAsync(idMateria, correlatividad.Id, token);
            await CargarCorrelatividadesAsync(editor, token);
        }, Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var materias = await _api.GetAllAsync(null, token);

            _materias = materias.ToList();
            BuildRows();
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadCatalogosAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var carreras = await _carrerasApi.GetAllAsync(token);

        _carreras = carreras.ToList();

        CarrerasFiltro.Clear();
        CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
        foreach (var carrera in _carreras)
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));

        CarreraFiltro = CarrerasFiltro[0];
    }, ct, "No se pudieron cargar las carreras. Revisá la conexión con la API.");

    private async Task CargarCorrelatividadesAsync(MateriaEditorViewModel editor, CancellationToken ct)
    {
        if (editor.Id is not int idMateria)
            return;

        var correlatividades = await _api.GetCorrelatividadesAsync(idMateria, ct);

        if (ReferenceEquals(Editor, editor))
            editor.SetCorrelatividades(correlatividades);
    }

    private void BuildRows()
    {
        var nombresCarrera = _carreras.ToDictionary(carrera => carrera.Id, carrera => carrera.Nombre);

        _todas.Clear();
        foreach (var materia in _materias)
        {
            var carreraNombre = nombresCarrera.GetValueOrDefault(materia.IdCarrera, string.Empty);
            _todas.Add(new MateriaRow(materia, carreraNombre));
        }
    }

    protected override void Rebuild()
    {
        if (!_actualizandoFiltros)
            ReconstruirOpcionesFiltro();

        var selectedId = SelectedMateria?.Id;
        var visibles = AplicarFiltros().ToList();

        Paginar(visibles, Materias);

        SelectedMateria = Materias.FirstOrDefault(materia => materia.Id == selectedId);
    }

    private IEnumerable<MateriaRow> AplicarFiltros(
        bool carrera = true,
        bool soloActivas = true,
        bool texto = true)
    {
        var term = SearchText.Trim();
        var idCarrera = CarreraFiltro?.Valor?.Id;

        var consulta = _todas.AsEnumerable();
        if (soloActivas && SoloActivas)
            consulta = consulta.Where(row => row.Activa);
        if (carrera && idCarrera is not null)
            consulta = consulta.Where(row => row.Materia.IdCarrera == idCarrera);
        if (texto && term.Length > 0)
        {
            consulta = consulta.Where(row =>
                row.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                row.Codigo.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return consulta;
    }

    private void ReconstruirOpcionesFiltro()
    {
        _actualizandoFiltros = true;
        try
        {
            var idCarrera = CarreraFiltro?.Valor?.Id;
            var carrerasBase = AplicarFiltros(carrera: false)
                .Select(row => row.Materia.IdCarrera).ToHashSet();

            CarrerasFiltro.Clear();
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
            foreach (var carrera in _carreras.Where(c => carrerasBase.Contains(c.Id)).OrderBy(c => c.Nombre))
                CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(carrera, carrera.Nombre));

            CarreraFiltro = idCarrera is null
                ? CarrerasFiltro[0]
                : CarrerasFiltro.FirstOrDefault(o => o.Valor?.Id == idCarrera) ?? CarrerasFiltro[0];
        }
        finally
        {
            _actualizandoFiltros = false;
        }
    }
}
