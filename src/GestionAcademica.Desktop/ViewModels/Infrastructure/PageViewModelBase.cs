using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GestionAcademica.Shared.Contracts.DTOs;
using Wpf.Ui.Abstractions.Controls;

namespace GestionAcademica.Desktop.ViewModels.Infrastructure;

/// <summary>
/// Base de las pantallas de operación: estado de carga/error/editor, ciclo de vida
/// de navegación con cancelación y paginación en memoria de las grillas.
/// Las pantallas concretas solo implementan la carga y la reconstrucción de la vista.
/// </summary>
public abstract partial class PageViewModelBase : ObservableViewModelBase, INavigationAware
{
    private CancellationTokenSource? _lifetimeCts;
    private bool _initialized;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private int _pageSize = 25;

    [ObservableProperty]
    private int _currentPage = 1;

    [ObservableProperty]
    private int _totalPages = 1;

    /// <summary>Cantidad de filas que sobreviven a los filtros (no a la página).</summary>
    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _pageStart;

    [ObservableProperty]
    private int _pageEnd;

    [ObservableProperty]
    private bool _mostrarVacio;

    /// <summary>Catálogo de materias por id, para resolver a qué carrera pertenece una fila.</summary>
    protected Dictionary<int, MateriaDto> MateriasPorId { get; set; } = [];

    /// <summary>Token de vida de la pantalla: se cancela al navegar afuera.</summary>
    protected CancellationToken Token => _lifetimeCts?.Token ?? CancellationToken.None;

    public bool CanGoPrevious => CurrentPage > 1;

    public bool CanGoNext => CurrentPage < TotalPages;

    public string MostrandoTexto => TotalCount == 0
        ? "Sin resultados"
        : $"Mostrando {PageStart}–{PageEnd} de {TotalCount}";

    /// <summary>Opciones del selector de tamaño de página.</summary>
    public IReadOnlyList<int> TamaniosPagina { get; } = [10, 25, 50, 100];

    public virtual Task OnNavigatedToAsync() => InitializeAsync();

    public virtual Task OnNavigatedFromAsync()
    {
        CancelPendingWork();
        return Task.CompletedTask;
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
        _lifetimeCts?.Cancel();
        _initialized = false;
    }

    /// <summary>Inicialización de la pantalla. Por defecto delega en <see cref="LoadAsync"/>.</summary>
    protected virtual Task InitializeCoreAsync(CancellationToken ct) => LoadAsync(ct);

    protected abstract Task LoadAsync(CancellationToken ct);

    /// <summary>
    /// Reconstruye la vista a partir de los datos ya cargados: aplica filtros y pagina.
    /// Lo invocan la carga, los filtros y la navegación de páginas.
    /// </summary>
    protected virtual void Rebuild()
    {
    }

    /// <summary>Vuelve a la primera página (se llama al cambiar un filtro).</summary>
    protected void ResetPage() => CurrentPage = 1;

    /// <summary>
    /// Indica si una materia pertenece a la carrera elegida en el filtro. Sin carrera
    /// filtrada no aplica. Si la materia no está en el catálogo, la fila se oculta.
    /// </summary>
    protected bool PerteneceACarrera(int? idMateria, int? idCarrera)
        => idCarrera is not int filtro
           || (idMateria is int id
               && MateriasPorId.TryGetValue(id, out var materia)
               && materia.IdCarrera == filtro);

    /// <summary>
    /// Vuelca en <paramref name="destino"/> la porción de <paramref name="filtrados"/>
    /// correspondiente a la página actual y actualiza el contador del pie.
    /// </summary>
    protected void Paginar<T>(IReadOnlyList<T> filtrados, ObservableCollection<T> destino)
    {
        TotalCount = filtrados.Count;
        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));

        CurrentPage = Math.Clamp(CurrentPage, 1, TotalPages);

        var inicio = (CurrentPage - 1) * PageSize;
        var items = filtrados.Skip(inicio).Take(PageSize).ToList();

        destino.Clear();
        foreach (var item in items)
            destino.Add(item);

        PageStart = TotalCount == 0 ? 0 : inicio + 1;
        PageEnd = inicio + items.Count;
        MostrarVacio = !IsBusy && TotalCount == 0;

        OnPropertyChanged(nameof(MostrandoTexto));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

    partial void OnPageSizeChanged(int value)
    {
        CurrentPage = 1;
        Rebuild();
    }

    [RelayCommand]
    private void PaginaAnterior()
    {
        if (!CanGoPrevious)
            return;

        CurrentPage--;
        Rebuild();
    }

    [RelayCommand]
    private void PaginaSiguiente()
    {
        if (!CanGoNext)
            return;

        CurrentPage++;
        Rebuild();
    }
}
