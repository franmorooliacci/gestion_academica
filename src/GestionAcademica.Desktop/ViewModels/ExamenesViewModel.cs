using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>Fila de la grilla de mesas de examen con el período ya formateado.</summary>
public sealed record ExamenRow(ExamenDto Examen)
{
    public int Id => Examen.Id;

    public string MateriaNombre => Examen.MateriaNombre;

    public string PeriodoTexto => Examen.PeriodoAnio is not null && Examen.PeriodoTipo is not null
        ? EnumTextos.Periodo(Examen.PeriodoAnio.Value, Examen.PeriodoTipo.Value)
        : "Sin período";

    public DateTime Fecha => Examen.Fecha;

    public string? Aula => Examen.Aula;

    public bool InscripcionFinalesAbierta => Examen.InscripcionFinalesAbierta;
}

/// <summary>Operación de mesas de examen: programación por materia y período.</summary>
public partial class ExamenesViewModel : PageViewModelBase
{
    private readonly IExamenesApi _api;
    private readonly IMateriasApi _materiasApi;
    private readonly IPeriodosApi _periodosApi;
    private readonly ICarrerasApi _carrerasApi;
    private readonly IConfirmationService _confirmation;
    private readonly INavigationService _navigation;
    private readonly List<ExamenRow> _todas = [];

    private List<MateriaDto> _materias = [];
    private List<PeriodoDto> _periodos = [];
    private List<CarreraDto> _carreras = [];
    private bool _actualizandoFiltros;

    public ExamenesViewModel(
        IExamenesApi api,
        IMateriasApi materiasApi,
        IPeriodosApi periodosApi,
        ICarrerasApi carrerasApi,
        IConfirmationService confirmation,
        INavigationService navigation)
    {
        _api = api;
        _materiasApi = materiasApi;
        _periodosApi = periodosApi;
        _carrerasApi = carrerasApi;
        _confirmation = confirmation;
        _navigation = navigation;
    }

    public ObservableCollection<ExamenRow> Examenes { get; } = [];

    public ObservableCollection<OpcionSeleccion<MateriaDto?>> MateriasFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<PeriodoDto?>> PeriodosFiltro { get; } = [];

    public ObservableCollection<OpcionSeleccion<CarreraDto?>> CarrerasFiltro { get; } = [];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<MateriaDto?>? _materiaFiltro;

    [ObservableProperty]
    private OpcionSeleccion<PeriodoDto?>? _periodoFiltro;

    [ObservableProperty]
    private OpcionSeleccion<CarreraDto?>? _carreraFiltro;

    [ObservableProperty]
    private DateTime? _fechaDesdeFiltro;

    [ObservableProperty]
    private DateTime? _fechaHastaFiltro;

    [ObservableProperty]
    private ExamenRow? _selectedExamen;

    [ObservableProperty]
    private ExamenEditorViewModel? _editor;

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

    partial void OnPeriodoFiltroChanged(OpcionSeleccion<PeriodoDto?>? value)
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

    [RelayCommand]
    private Task RefrescarAsync() => LoadAsync(Token);

    [RelayCommand]
    private void VerActa()
    {
        if (SelectedExamen is not { } examen)
            return;

        _navigation.AbrirActa(examen.Id);
    }

    [RelayCommand]
    private void Nueva()
    {
        Editor = new ExamenEditorViewModel(
            null, _materias, _periodos, CarreraFiltro?.Valor?.Id);
        IsEditorOpen = true;
        SetError(null);
    }

    [RelayCommand]
    private void Editar(ExamenRow? examen)
    {
        examen ??= SelectedExamen;
        if (examen is null)
            return;

        Editor = new ExamenEditorViewModel(examen.Examen, _materias, _periodos);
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
        var examen = SelectedExamen;
        if (examen is null)
            return;

        var confirmado = await _confirmation.ConfirmAsync(
            "Dar de baja mesa de examen",
            $"¿Dar de baja la mesa de {examen.MateriaNombre} del {examen.Fecha:dd/MM/yyyy HH:mm}?\n\nQuedará inactiva.",
            "Dar de baja");

        if (!confirmado)
            return;

        await RunGuardedAsync(async token =>
        {
            await _api.DeleteAsync(examen.Id, token);
            await LoadAsync(token);
        }, Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var examenes = await _api.GetAllAsync(null, null, token);

            _todas.Clear();
            _todas.AddRange(examenes.Select(examen => new ExamenRow(examen)));
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadCatalogosAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var materias = await _materiasApi.GetAllAsync(null, token);
        var periodos = await _periodosApi.GetAllAsync(token);
        var carreras = await _carrerasApi.GetAllAsync(token);

        _materias = materias.ToList();
        _periodos = periodos.ToList();
        _carreras = carreras.ToList();
        MateriasPorId = _materias.ToDictionary(materia => materia.Id);

        MateriasFiltro.Clear();
        MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(null, "Todas las materias"));
        foreach (var materia in _materias)
            MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(materia, $"{materia.Codigo} · {materia.Nombre}"));

        PeriodosFiltro.Clear();
        PeriodosFiltro.Add(new OpcionSeleccion<PeriodoDto?>(null, "Todos los períodos"));
        foreach (var periodo in _periodos)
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

    protected override void Rebuild()
    {
        if (!_actualizandoFiltros)
            ReconstruirOpcionesFiltro();

        var selectedId = SelectedExamen?.Id;
        var visibles = AplicarFiltros()
            .OrderByDescending(row => row.Fecha)
            .ToList();

        Paginar(visibles, Examenes);

        SelectedExamen = Examenes.FirstOrDefault(examen => examen.Id == selectedId);
    }

    private IEnumerable<ExamenRow> AplicarFiltros(
        bool materia = true,
        bool periodo = true,
        bool carrera = true,
        bool fechas = true,
        bool texto = true)
    {
        var term = SearchText.Trim();
        var idMateria = MateriaFiltro?.Valor?.Id;
        var idPeriodo = PeriodoFiltro?.Valor?.Id;
        var idCarrera = CarreraFiltro?.Valor?.Id;
        var desde = FechaDesdeFiltro?.Date;
        var hasta = FechaHastaFiltro?.Date;

        var consulta = _todas.AsEnumerable();
        if (materia && idMateria is not null)
            consulta = consulta.Where(row => row.Examen.IdMateria == idMateria);
        if (periodo && idPeriodo is not null)
            consulta = consulta.Where(row => row.Examen.IdPeriodo == idPeriodo);
        if (carrera && idCarrera is not null)
            consulta = consulta.Where(row => PerteneceACarrera(row.Examen.IdMateria, idCarrera));
        if (fechas && desde is not null)
            consulta = consulta.Where(row => row.Fecha.Date >= desde.Value);
        if (fechas && hasta is not null)
            consulta = consulta.Where(row => row.Fecha.Date <= hasta.Value);
        if (texto && term.Length > 0)
        {
            consulta = consulta.Where(row =>
                row.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (row.Aula?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return consulta;
    }

    private void ReconstruirOpcionesFiltro()
    {
        _actualizandoFiltros = true;
        try
        {
            var idMateria = MateriaFiltro?.Valor?.Id;
            var idPeriodo = PeriodoFiltro?.Valor?.Id;
            var idCarrera = CarreraFiltro?.Valor?.Id;

            var materiasBase = AplicarFiltros(materia: false)
                .Select(row => row.Examen.IdMateria).ToHashSet();
            MateriasFiltro.Clear();
            MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(null, "Todas las materias"));
            foreach (var materia in _materias.Where(m => materiasBase.Contains(m.Id))
                         .OrderBy(m => m.Codigo).ThenBy(m => m.Nombre))
            {
                MateriasFiltro.Add(new OpcionSeleccion<MateriaDto?>(
                    materia, $"{materia.Codigo} · {materia.Nombre}"));
            }
            MateriaFiltro = Seleccionar(MateriasFiltro, idMateria, o => o.Valor?.Id);

            var periodosBase = AplicarFiltros(periodo: false)
                .Select(row => row.Examen.IdPeriodo)
                .Where(id => id is not null)
                .Select(id => id!.Value)
                .ToHashSet();
            PeriodosFiltro.Clear();
            PeriodosFiltro.Add(new OpcionSeleccion<PeriodoDto?>(null, "Todos los períodos"));
            foreach (var periodo in _periodos.Where(p => periodosBase.Contains(p.Id)))
            {
                PeriodosFiltro.Add(new OpcionSeleccion<PeriodoDto?>(
                    periodo, EnumTextos.Periodo(periodo.Anio, periodo.Tipo)));
            }
            PeriodoFiltro = Seleccionar(PeriodosFiltro, idPeriodo, o => o.Valor?.Id);

            var carrerasBase = AplicarFiltros(carrera: false)
                .Select(row => MateriasPorId.TryGetValue(row.Examen.IdMateria, out var m) ? m.IdCarrera : (int?)null)
                .Where(id => id is not null)
                .Select(id => id!.Value)
                .ToHashSet();
            CarrerasFiltro.Clear();
            CarrerasFiltro.Add(new OpcionSeleccion<CarreraDto?>(null, "Todas las carreras"));
            foreach (var carrera in _carreras.Where(c => carrerasBase.Contains(c.Id)).OrderBy(c => c.Nombre))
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
