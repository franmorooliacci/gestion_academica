using CommunityToolkit.Mvvm.ComponentModel;
using GestionAcademica.Desktop.Services;
using GestionAcademica.Shared.Contracts.DTOs;
using Wpf.Ui.Abstractions.Controls;

namespace GestionAcademica.Desktop.ViewModels.Infrastructure;

/// <summary>
/// Base de las pantallas de operación: estado de carga/error/editor, ciclo de vida
/// de navegación con cancelación y filtro por la carrera activa del shell.
/// Las pantallas concretas solo implementan la carga.
/// </summary>
public abstract partial class PageViewModelBase : ObservableViewModelBase, INavigationAware
{
    private readonly SessionService? _session;
    private CancellationTokenSource? _lifetimeCts;
    private bool _initialized;
    private bool _observingSession;

    protected PageViewModelBase()
    {
    }

    /// <summary>Pantalla que participa del contexto de sesión (carrera activa).</summary>
    protected PageViewModelBase(SessionService session) => _session = session;

    /// <summary>Carrera elegida en el shell; <c>null</c> significa "todas las carreras".</summary>
    protected int? CarreraActivaId => _session?.CarreraActiva?.Id;

    /// <summary>Catálogo de materias por id, para resolver a qué carrera pertenece una fila.</summary>
    protected Dictionary<int, MateriaDto> MateriasPorId { get; set; } = [];

    [ObservableProperty]
    private bool _isEditorOpen;

    /// <summary>Token de vida de la pantalla: se cancela al navegar afuera.</summary>
    protected CancellationToken Token => _lifetimeCts?.Token ?? CancellationToken.None;

    public virtual Task OnNavigatedToAsync()
    {
        if (_session is not null && !_observingSession)
        {
            _session.CarreraActivaChanged += OnSessionCarreraChanged;
            _observingSession = true;
        }

        return InitializeAsync();
    }

    public virtual Task OnNavigatedFromAsync()
    {
        CancelPendingWork();
        return Task.CompletedTask;
    }

    private void OnSessionCarreraChanged(object? sender, EventArgs e) => OnCarreraActivaChanged();

    /// <summary>Reacción al cambio de carrera activa en el shell.</summary>
    protected virtual void OnCarreraActivaChanged()
    {
    }

    /// <summary>
    /// Carga inicial de la pantalla. Es idempotente: la invocan tanto
    /// <see cref="OnNavigatedToAsync"/> (WPF-UI) como el <c>Loaded</c> de la página —que además
    /// sirve de red de seguridad si la navegación no dispara el ciclo de vida—, pero solo la
    /// primera llamada carga datos. <see cref="CancelPendingWork"/> la habilita de nuevo.
    /// </summary>
    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        _initialized = true;

        _lifetimeCts?.Dispose();
        _lifetimeCts = new CancellationTokenSource();

        await InitializeCoreAsync(_lifetimeCts.Token);
    }

    /// <summary>
    /// Cancela el trabajo en curso al salir de la pantalla y deja el ViewModel listo
    /// para volver a inicializarse si la página se reutiliza.
    /// </summary>
    public virtual void CancelPendingWork()
    {
        // También se ejecuta desde Unloaded: ahí se suelta la suscripción al contexto
        // de sesión aunque la navegación no haya disparado OnNavigatedFromAsync.
        if (_session is not null && _observingSession)
        {
            _session.CarreraActivaChanged -= OnSessionCarreraChanged;
            _observingSession = false;
        }

        _lifetimeCts?.Cancel();
        _initialized = false;
    }

    /// <summary>Inicialización de la pantalla. Por defecto delega en <see cref="LoadAsync"/>.</summary>
    protected virtual Task InitializeCoreAsync(CancellationToken ct) => LoadAsync(ct);

    protected abstract Task LoadAsync(CancellationToken ct);

    /// <summary>
    /// Indica si la materia pertenece a la carrera activa del shell. Sin carrera activa
    /// el filtro no aplica. Si la materia no está en el catálogo, la fila se oculta.
    /// </summary>
    protected bool PerteneceACarreraActiva(int? idMateria)
        => CarreraActivaId is not int idCarrera
           || (idMateria is int id
               && MateriasPorId.TryGetValue(id, out var materia)
               && materia.IdCarrera == idCarrera);
}
