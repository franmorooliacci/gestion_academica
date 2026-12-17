using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.Constants;
using GestionAcademica.Shared.Contracts.DTOs;
using GestionAcademica.Shared.Contracts.Enums;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>
/// Expediente de una persona organizado como reporte: datos personales, resumen
/// académico/laboral y pestañas de alumno y profesor con filtros propios.
/// La edición y la baja se hacen desde acá.
/// </summary>
public partial class PersonaPerfilViewModel : PageViewModelBase
{
    private readonly IPersonasApi _api;
    private readonly IRolesApi _rolesApi;
    private readonly IConfirmationService _confirmation;
    private readonly INavigationService _navigation;

    private readonly List<InscripcionCarreraDto> _todasInscripciones = [];
    private readonly List<InscripcionComisionDto> _todasCursadas = [];
    private readonly List<NotaFinalDto> _todasNotas = [];
    private readonly List<AsignacionDocenteDto> _todasAsignaciones = [];

    private List<RolDto> _roles = [];
    private int? _idPersona;
    private bool _actualizandoFiltros;

    public PersonaPerfilViewModel(
        IPersonasApi api,
        IRolesApi rolesApi,
        IConfirmationService confirmation,
        INavigationService navigation)
    {
        _api = api;
        _rolesApi = rolesApi;
        _confirmation = confirmation;
        _navigation = navigation;

        CargosFiltro.Add(new OpcionSeleccion<CargoDocente?>(null, "Todos los cargos"));
        foreach (var cargo in Enum.GetValues<CargoDocente>())
            CargosFiltro.Add(new OpcionSeleccion<CargoDocente?>(cargo, EnumTextos.CargoDocente(cargo)));

        PaginadorInscripciones = new PaginadorViewModel(RebuildAlumno, pageSize: 10);
        PaginadorCursadas = new PaginadorViewModel(RebuildAlumno, pageSize: 10);
        PaginadorNotas = new PaginadorViewModel(RebuildAlumno, pageSize: 10);
        PaginadorAsignaciones = new PaginadorViewModel(RebuildProfesor, pageSize: 10);
    }

    public PaginadorViewModel PaginadorInscripciones { get; }

    public PaginadorViewModel PaginadorCursadas { get; }

    public PaginadorViewModel PaginadorNotas { get; }

    public PaginadorViewModel PaginadorAsignaciones { get; }

    public ObservableCollection<InscripcionCarreraDto> InscripcionesCarrera { get; } = [];

    public ObservableCollection<InscripcionComisionDto> Cursadas { get; } = [];

    public ObservableCollection<NotaFinalDto> Notas { get; } = [];

    public ObservableCollection<AsignacionDocenteDto> Asignaciones { get; } = [];

    public ObservableCollection<OpcionSeleccion<int?>> CarrerasFiltroAlumno { get; } = [];

    public ObservableCollection<OpcionSeleccion<int?>> CarrerasFiltroProfesor { get; } = [];

    public ObservableCollection<OpcionSeleccion<EstadoInscripcionCarrera?>> EstadosInscripcionFiltro { get; } =
    [
        new(null, "Todos los estados"),
        new(EstadoInscripcionCarrera.Activa, "Activa"),
        new(EstadoInscripcionCarrera.Inactiva, "Inactiva"),
        new(EstadoInscripcionCarrera.Graduado, "Graduado"),
    ];

    public ObservableCollection<OpcionSeleccion<CargoDocente?>> CargosFiltro { get; } = [];

    // ---------------- Datos personales ----------------

    [ObservableProperty]
    private PersonaDto? _persona;

    [ObservableProperty]
    private string _nombreCompleto = string.Empty;

    [ObservableProperty]
    private string _estadoTexto = string.Empty;

    [ObservableProperty]
    private bool _estaActiva;

    /// <summary>Índice de la pestaña visible: evita seleccionar una pestaña colapsada.</summary>
    [ObservableProperty]
    private int _selectedTab;

    [ObservableProperty]
    private PersonaPerfilResumenDto _resumen = new(0, 0, 0, 0, null, 0);

    [ObservableProperty]
    private bool _esAlumno;

    [ObservableProperty]
    private bool _esProfesor;

    [ObservableProperty]
    private bool _puedeDarDeBaja;

    // ---------------- Filtros y resúmenes de reporte ----------------

    [ObservableProperty]
    private string _searchAlumno = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<int?>? _carreraFiltroAlumno;

    [ObservableProperty]
    private OpcionSeleccion<EstadoInscripcionCarrera?>? _estadoInscripcionFiltro;

    [ObservableProperty]
    private string _searchProfesor = string.Empty;

    [ObservableProperty]
    private OpcionSeleccion<int?>? _carreraFiltroProfesor;

    [ObservableProperty]
    private OpcionSeleccion<CargoDocente?>? _cargoFiltro;

    [ObservableProperty]
    private bool _soloActivasProfesor = true;

    [ObservableProperty]
    private DateTime? _fechaDesdeFiltro;

    [ObservableProperty]
    private DateTime? _fechaHastaFiltro;

    [ObservableProperty]
    private int _asignacionesTotales;

    [ObservableProperty]
    private PersonaEditorViewModel? _editor;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        _idPersona = _navigation.Context.PersonaId;

        if (_idPersona is null)
        {
            SetError("No se indicó la persona a mostrar.");
            return;
        }

        await LoadRolesAsync(ct);
        await LoadAsync(ct);
    }

    partial void OnPersonaChanged(PersonaDto? value)
    {
        NombreCompleto = value is null ? string.Empty : $"{value.Apellido}, {value.Nombre}";
        EstadoTexto = value is null ? string.Empty : (value.Activo ? "Activa" : "Inactiva");
        EstaActiva = value?.Activo ?? false;

        // La baja de un administrativo está permitida; el backend solo la rechaza
        // si se trata del último administrativo activo.
        PuedeDarDeBaja = value is not null;
    }

    partial void OnSearchAlumnoChanged(string value) { if (!_actualizandoFiltros) FiltrarAlumno(); }

    partial void OnCarreraFiltroAlumnoChanged(OpcionSeleccion<int?>? value) { if (!_actualizandoFiltros) FiltrarAlumno(); }

    partial void OnEstadoInscripcionFiltroChanged(OpcionSeleccion<EstadoInscripcionCarrera?>? value) { if (!_actualizandoFiltros) FiltrarAlumno(); }

    partial void OnSearchProfesorChanged(string value) { if (!_actualizandoFiltros) FiltrarProfesor(); }

    partial void OnCarreraFiltroProfesorChanged(OpcionSeleccion<int?>? value) { if (!_actualizandoFiltros) FiltrarProfesor(); }

    partial void OnCargoFiltroChanged(OpcionSeleccion<CargoDocente?>? value) { if (!_actualizandoFiltros) FiltrarProfesor(); }

    partial void OnSoloActivasProfesorChanged(bool value) { if (!_actualizandoFiltros) FiltrarProfesor(); }

    partial void OnFechaDesdeFiltroChanged(DateTime? value) { if (!_actualizandoFiltros) FiltrarProfesor(); }

    partial void OnFechaHastaFiltroChanged(DateTime? value) { if (!_actualizandoFiltros) FiltrarProfesor(); }

    private void FiltrarAlumno()
    {
        PaginadorInscripciones.Reset();
        PaginadorCursadas.Reset();
        PaginadorNotas.Reset();
        RebuildAlumno();
    }

    private void FiltrarProfesor()
    {
        PaginadorAsignaciones.Reset();
        RebuildProfesor();
    }

    [RelayCommand]
    private void Volver() => _navigation.AbrirPersonas();

    [RelayCommand]
    private void Editar()
    {
        if (Persona is null)
            return;

        Editor = new PersonaEditorViewModel(Persona, _roles.ToArray());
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
        if (editor is null || _idPersona is not int id)
            return;

        var validationError = editor.Validate();
        if (validationError is not null)
        {
            SetError(validationError);
            return;
        }

        await RunGuardedAsync(async token =>
        {
            await _api.UpdateAsync(id, editor.ToUpdateRequest(), token);

            IsEditorOpen = false;
            Editor = null;
            await LoadAsync(token);
        }, Token);
    }

    [RelayCommand]
    private async Task DarDeBajaAsync()
    {
        if (Persona is null || _idPersona is not int id)
            return;

        var confirmado = await _confirmation.ConfirmAsync(
            "Dar de baja persona",
            $"¿Dar de baja a {NombreCompleto} (DNI {Persona.Dni})?\n\nLa persona quedará inactiva.",
            "Dar de baja");

        if (!confirmado)
            return;

        await RunGuardedAsync(async token =>
        {
            await _api.DeleteAsync(id, token);
            _navigation.AbrirPersonas();
        }, Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        if (_idPersona is not int id)
            return;

        await RunGuardedAsync(async token =>
        {
            var perfil = await _api.GetPerfilAsync(id, token);

            Persona = perfil.Persona;
            Resumen = perfil.Resumen;

            EsAlumno = perfil.Persona.Roles.Any(rol => rol.Nombre == AppRoles.Alumno)
                       || perfil.InscripcionesCarrera.Count > 0;
            EsProfesor = perfil.Persona.Roles.Any(rol => rol.Nombre == AppRoles.Profesor)
                         || perfil.AsignacionesDocentes.Count > 0;

            _todasInscripciones.Clear();
            _todasInscripciones.AddRange(perfil.InscripcionesCarrera);

            _todasCursadas.Clear();
            _todasCursadas.AddRange(perfil.Cursadas);

            _todasNotas.Clear();
            _todasNotas.AddRange(perfil.Notas);

            _todasAsignaciones.Clear();
            _todasAsignaciones.AddRange(perfil.AsignacionesDocentes);

            // Selecciona la primera pestaña realmente visible: si la persona es solo
            // docente, la pestaña de alumno está colapsada y no debe quedar seleccionada.
            SelectedTab = EsAlumno ? 0 : EsProfesor ? 1 : 0;
        }, ct, "No se pudo cargar el perfil. Revisá la conexión con la API.");

        PaginadorInscripciones.Reset();
        PaginadorCursadas.Reset();
        PaginadorNotas.Reset();
        PaginadorAsignaciones.Reset();

        Rebuild();
    }

    protected override void Rebuild()
    {
        RebuildAlumno();
        RebuildProfesor();
    }

    private void ReconstruirFiltrosAlumno()
    {
        _actualizandoFiltros = true;
        try
        {
            var term = SearchAlumno.Trim();
            var idCarrera = CarreraFiltroAlumno?.Valor;
            var estadoActual = EstadoInscripcionFiltro?.Valor;

            var baseInscripciones = _todasInscripciones
                .Where(inscripcion => term.Length == 0 ||
                                      inscripcion.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase));

            var carreras = baseInscripciones
                .Where(inscripcion => estadoActual is null || inscripcion.Estado == estadoActual)
                .GroupBy(inscripcion => inscripcion.IdCarrera)
                .ToDictionary(g => g.Key, g => g.First().CarreraNombre);
            CarrerasFiltroAlumno.Clear();
            CarrerasFiltroAlumno.Add(new OpcionSeleccion<int?>(null, "Todas las carreras"));
            foreach (var carrera in carreras.OrderBy(par => par.Value))
                CarrerasFiltroAlumno.Add(new OpcionSeleccion<int?>(carrera.Key, carrera.Value));
            CarreraFiltroAlumno = idCarrera is null
                ? CarrerasFiltroAlumno[0]
                : CarrerasFiltroAlumno.FirstOrDefault(o => o.Valor == idCarrera) ?? CarrerasFiltroAlumno[0];

            var carreraElegida = CarreraFiltroAlumno.Valor;
            var estadosBase = baseInscripciones
                .Where(inscripcion => carreraElegida is null || inscripcion.IdCarrera == carreraElegida)
                .Select(inscripcion => inscripcion.Estado)
                .ToHashSet();
            EstadosInscripcionFiltro.Clear();
            EstadosInscripcionFiltro.Add(new OpcionSeleccion<EstadoInscripcionCarrera?>(null, "Todos los estados"));
            foreach (var estado in Enum.GetValues<EstadoInscripcionCarrera>().Where(estadosBase.Contains))
            {
                EstadosInscripcionFiltro.Add(new OpcionSeleccion<EstadoInscripcionCarrera?>(
                    estado, EnumTextos.EstadoInscripcionCarrera(estado)));
            }
            EstadoInscripcionFiltro = estadoActual is null
                ? EstadosInscripcionFiltro[0]
                : EstadosInscripcionFiltro.FirstOrDefault(o => o.Valor == estadoActual)
                  ?? EstadosInscripcionFiltro[0];
        }
        finally
        {
            _actualizandoFiltros = false;
        }
    }

    private void ReconstruirFiltrosProfesor()
    {
        _actualizandoFiltros = true;
        try
        {
            var term = SearchProfesor.Trim();
            var idCarrera = CarreraFiltroProfesor?.Valor;
            var cargoActual = CargoFiltro?.Valor;
            var desde = FechaDesdeFiltro?.Date;
            var hasta = FechaHastaFiltro?.Date;

            var baseAsignaciones = _todasAsignaciones
                .Where(asignacion => !SoloActivasProfesor || asignacion.Activo)
                .Where(asignacion => desde is null || asignacion.FechaDesde.ToDateTime(TimeOnly.MinValue) >= desde.Value)
                .Where(asignacion => hasta is null || asignacion.FechaDesde.ToDateTime(TimeOnly.MinValue) <= hasta.Value)
                .Where(asignacion => term.Length == 0 ||
                                     asignacion.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                     (asignacion.ComisionCodigo?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                                     asignacion.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase));

            var carreras = baseAsignaciones
                .Where(asignacion => cargoActual is null || asignacion.Cargo == cargoActual)
                .Where(asignacion => asignacion.IdCarrera != 0)
                .GroupBy(asignacion => asignacion.IdCarrera)
                .ToDictionary(g => g.Key, g => g.First().CarreraNombre);
            CarrerasFiltroProfesor.Clear();
            CarrerasFiltroProfesor.Add(new OpcionSeleccion<int?>(null, "Todas las carreras"));
            foreach (var carrera in carreras.OrderBy(par => par.Value))
                CarrerasFiltroProfesor.Add(new OpcionSeleccion<int?>(carrera.Key, carrera.Value));
            CarreraFiltroProfesor = idCarrera is null
                ? CarrerasFiltroProfesor[0]
                : CarrerasFiltroProfesor.FirstOrDefault(o => o.Valor == idCarrera) ?? CarrerasFiltroProfesor[0];

            var carreraElegida = CarreraFiltroProfesor.Valor;
            var cargosBase = baseAsignaciones
                .Where(asignacion => carreraElegida is null || asignacion.IdCarrera == carreraElegida)
                .Select(asignacion => asignacion.Cargo)
                .ToHashSet();
            CargosFiltro.Clear();
            CargosFiltro.Add(new OpcionSeleccion<CargoDocente?>(null, "Todos los cargos"));
            foreach (var cargo in Enum.GetValues<CargoDocente>().Where(cargosBase.Contains))
                CargosFiltro.Add(new OpcionSeleccion<CargoDocente?>(cargo, EnumTextos.CargoDocente(cargo)));
            CargoFiltro = cargoActual is null
                ? CargosFiltro[0]
                : CargosFiltro.FirstOrDefault(o => o.Valor == cargoActual) ?? CargosFiltro[0];
        }
        finally
        {
            _actualizandoFiltros = false;
        }
    }

    private void RebuildAlumno()
    {
        if (!_actualizandoFiltros)
            ReconstruirFiltrosAlumno();

        var term = SearchAlumno.Trim();
        var idCarrera = CarreraFiltroAlumno?.Valor;
        var estado = EstadoInscripcionFiltro?.Valor;

        var inscripciones = _todasInscripciones
            .Where(inscripcion =>
                (idCarrera is null || inscripcion.IdCarrera == idCarrera) &&
                (estado is null || inscripcion.Estado == estado) &&
                (term.Length == 0 ||
                 inscripcion.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var cursadas = _todasCursadas
            .Where(cursada =>
                (idCarrera is null || cursada.IdCarrera == idCarrera) &&
                (term.Length == 0 ||
                 cursada.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 cursada.ComisionCodigo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 cursada.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var notas = _todasNotas
            .Where(nota =>
                (idCarrera is null || nota.IdCarrera == idCarrera) &&
                (term.Length == 0 ||
                 nota.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 nota.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Rellenar(InscripcionesCarrera, PaginadorInscripciones.Paginar(inscripciones));
        Rellenar(Cursadas, PaginadorCursadas.Paginar(cursadas));
        Rellenar(Notas, PaginadorNotas.Paginar(notas));
    }

    private void RebuildProfesor()
    {
        if (!_actualizandoFiltros)
            ReconstruirFiltrosProfesor();

        var term = SearchProfesor.Trim();
        var idCarrera = CarreraFiltroProfesor?.Valor;
        var cargo = CargoFiltro?.Valor;
        var desde = FechaDesdeFiltro?.Date;
        var hasta = FechaHastaFiltro?.Date;

        var asignaciones = _todasAsignaciones
            .Where(asignacion =>
                (!SoloActivasProfesor || asignacion.Activo) &&
                (idCarrera is null || asignacion.IdCarrera == idCarrera) &&
                (cargo is null || asignacion.Cargo == cargo) &&
                (desde is null || asignacion.FechaDesde.ToDateTime(TimeOnly.MinValue) >= desde.Value) &&
                (hasta is null || asignacion.FechaDesde.ToDateTime(TimeOnly.MinValue) <= hasta.Value) &&
                (term.Length == 0 ||
                 asignacion.MateriaNombre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 (asignacion.ComisionCodigo?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 asignacion.CarreraNombre.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        AsignacionesTotales = _todasAsignaciones.Count;
        Rellenar(Asignaciones, PaginadorAsignaciones.Paginar(asignaciones));
    }

    private static void Rellenar<T>(ObservableCollection<T> destino, IReadOnlyList<T> origen)
    {
        destino.Clear();
        foreach (var item in origen)
            destino.Add(item);
    }

    private Task LoadRolesAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var roles = await _rolesApi.GetAllAsync(token);
        _roles = roles.ToList();
    }, ct, "No se pudieron cargar los roles. Revisá la conexión con la API.");
}
