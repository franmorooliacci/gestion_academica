using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Desktop.ViewModels.Infrastructure;
using GestionAcademica.Shared.Contracts.DTOs;

namespace GestionAcademica.Desktop.ViewModels;

/// <summary>
/// Pantalla de personas: búsqueda, grilla densa paginada y alta. Al hacer clic en
/// una fila se abre el expediente de la persona; la edición ocurre desde el perfil.
/// </summary>
public partial class PersonasViewModel : PageViewModelBase
{
    private const int SearchDebounceMilliseconds = 300;

    private readonly IPersonasApi _api;
    private readonly IRolesApi _rolesApi;
    private readonly INavigationService _navigation;
    private readonly List<PersonaDto> _todas = [];
    private List<RolDto> _roles = [];
    private bool _actualizandoFiltros;

    private CancellationTokenSource? _searchCts;

    public PersonasViewModel(
        IPersonasApi api,
        IRolesApi rolesApi,
        INavigationService navigation)
    {
        _api = api;
        _rolesApi = rolesApi;
        _navigation = navigation;
    }

    public ObservableCollection<PersonaDto> Personas { get; } = [];

    public ObservableCollection<RolOpcion> RolesDisponibles { get; } = [];

    /// <summary>Opciones del filtro por rol: "Todos los roles" + cada rol disponible.</summary>
    public ObservableCollection<OpcionSeleccion<RolDto?>> RolesFiltro { get; } = [];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _soloActivos = true;

    [ObservableProperty]
    private OpcionSeleccion<RolDto?>? _rolFiltro;

    [ObservableProperty]
    private PersonaDto? _selectedPersona;

    [ObservableProperty]
    private PersonaEditorViewModel? _editor;

    protected override async Task InitializeCoreAsync(CancellationToken ct)
    {
        await LoadRolesAsync(ct);
        await LoadAsync(ct);
    }

    public override void CancelPendingWork()
    {
        base.CancelPendingWork();
        _searchCts?.Cancel();
    }

    partial void OnSearchTextChanged(string value) => _ = SearchDebouncedAsync();

    partial void OnSoloActivosChanged(bool value)
    {
        if (_actualizandoFiltros) return;
        ResetPage();
        Rebuild();
    }

    partial void OnRolFiltroChanged(OpcionSeleccion<RolDto?>? value)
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
        Editor = new PersonaEditorViewModel(null, RolesDisponibles.Select(rol => rol.Rol).ToArray());
        IsEditorOpen = true;
        SetError(null);
    }

    /// <summary>Abre el expediente de la persona (clic en la fila).</summary>
    [RelayCommand]
    private void AbrirPerfil(PersonaDto? persona)
    {
        persona ??= SelectedPersona;
        if (persona is null)
            return;

        _navigation.AbrirPersona(persona.Id);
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
        if (Editor is null)
            return;

        var validationError = Editor.Validate();
        if (validationError is not null)
        {
            SetError(validationError);
            return;
        }

        await RunGuardedAsync(async token =>
        {
            if (Editor.EsAlta)
                await _api.CreateAsync(Editor.ToCreateRequest(), token);
            else
                await _api.UpdateAsync(Editor.Id!.Value, Editor.ToUpdateRequest(), token);

            IsEditorOpen = false;
            Editor = null;
            await LoadAsync(token);
        }, Token);
    }

    private async Task SearchDebouncedAsync()
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();

        var cts = CancellationTokenSource.CreateLinkedTokenSource(Token);
        _searchCts = cts;

        try
        {
            await Task.Delay(SearchDebounceMilliseconds, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        ResetPage();
        await LoadAsync(cts.Token);
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await RunGuardedAsync(async token =>
        {
            var personas = await _api.GetAllAsync(SearchText.Trim(), token);

            _todas.Clear();
            _todas.AddRange(personas);
        }, ct, "No se pudo conectar con la API. Verificá que esté corriendo.");

        Rebuild();
    }

    private Task LoadRolesAsync(CancellationToken ct) => RunGuardedAsync(async token =>
    {
        var roles = await _rolesApi.GetAllAsync(token);
        _roles = roles.ToList();

        RolesDisponibles.Clear();
        foreach (var rol in roles)
            RolesDisponibles.Add(new RolOpcion(rol, false));

        RolesFiltro.Clear();
        RolesFiltro.Add(new OpcionSeleccion<RolDto?>(null, "Todos los roles"));
        foreach (var rol in roles.OrderBy(rol => rol.Nombre))
            RolesFiltro.Add(new OpcionSeleccion<RolDto?>(rol, rol.Nombre));

        RolFiltro = RolesFiltro[0];
    }, ct, "No se pudieron cargar los roles. Revisá la conexión con la API.");

    protected override void Rebuild()
    {
        if (!_actualizandoFiltros)
            ReconstruirOpcionesFiltro();

        var selectedId = SelectedPersona?.Id;
        var idRol = RolFiltro?.Valor?.Id;

        var visibles = _todas
            .Where(persona => SoloActivos is false || persona.Activo)
            .Where(persona => idRol is null || persona.Roles.Any(rol => rol.Id == idRol.Value))
            .ToList();

        Paginar(visibles, Personas);

        SelectedPersona = Personas.FirstOrDefault(persona => persona.Id == selectedId);
    }

    private void ReconstruirOpcionesFiltro()
    {
        _actualizandoFiltros = true;
        try
        {
            var idRol = RolFiltro?.Valor?.Id;
            var rolesBase = _todas
                .Where(persona => SoloActivos is false || persona.Activo)
                .SelectMany(persona => persona.Roles)
                .Select(rol => rol.Id)
                .ToHashSet();

            RolesFiltro.Clear();
            RolesFiltro.Add(new OpcionSeleccion<RolDto?>(null, "Todos los roles"));
            foreach (var rol in _roles.Where(r => rolesBase.Contains(r.Id)).OrderBy(r => r.Nombre))
                RolesFiltro.Add(new OpcionSeleccion<RolDto?>(rol, rol.Nombre));

            RolFiltro = idRol is null
                ? RolesFiltro[0]
                : RolesFiltro.FirstOrDefault(o => o.Valor?.Id == idRol) ?? RolesFiltro[0];
        }
        finally
        {
            _actualizandoFiltros = false;
        }
    }
}
