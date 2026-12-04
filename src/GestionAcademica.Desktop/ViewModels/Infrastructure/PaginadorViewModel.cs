using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GestionAcademica.Desktop.ViewModels.Infrastructure;

/// <summary>
/// Estado de paginación independiente para una grilla. Permite que una misma pantalla
/// pagine varias colecciones (por ejemplo, las secciones del expediente de una persona)
/// sin compartir la página actual entre ellas.
/// </summary>
public sealed partial class PaginadorViewModel : ObservableObject
{
    private readonly Action _alCambiarPagina;

    public PaginadorViewModel(Action alCambiarPagina, int pageSize = 25)
    {
        _alCambiarPagina = alCambiarPagina;
        _pageSize = pageSize;
    }

    [ObservableProperty]
    private int _pageSize;

    [ObservableProperty]
    private int _currentPage = 1;

    [ObservableProperty]
    private int _totalPages = 1;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _pageStart;

    [ObservableProperty]
    private int _pageEnd;

    /// <summary>Opciones del selector de tamaño de página.</summary>
    public IReadOnlyList<int> TamaniosPagina { get; } = [10, 25, 50, 100];

    public bool CanGoPrevious => CurrentPage > 1;

    public bool CanGoNext => CurrentPage < TotalPages;

    public string MostrandoTexto => TotalCount == 0
        ? "Sin resultados"
        : $"Mostrando {PageStart}–{PageEnd} de {TotalCount}";

    /// <summary>
    /// Vuelve a la primera página (se usa al cambiar un filtro). No reconstruye:
    /// el llamador debe repaginar después.
    /// </summary>
    public void Reset() => CurrentPage = 1;

    /// <summary>
    /// Calcula la página actual sobre <paramref name="filtrados"/> y devuelve la porción
    /// que debe mostrarse, actualizando el contador y el estado de las flechas.
    /// </summary>
    public IReadOnlyList<T> Paginar<T>(IReadOnlyList<T> filtrados)
    {
        TotalCount = filtrados.Count;
        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));

        CurrentPage = Math.Clamp(CurrentPage, 1, TotalPages);

        var inicio = (CurrentPage - 1) * PageSize;
        var items = filtrados.Skip(inicio).Take(PageSize).ToList();

        PageStart = TotalCount == 0 ? 0 : inicio + 1;
        PageEnd = inicio + items.Count;

        OnPropertyChanged(nameof(MostrandoTexto));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));

        return items;
    }

    partial void OnPageSizeChanged(int value)
    {
        CurrentPage = 1;
        _alCambiarPagina();
    }

    [RelayCommand]
    private void PaginaAnterior()
    {
        if (!CanGoPrevious)
            return;

        CurrentPage--;
        _alCambiarPagina();
    }

    [RelayCommand]
    private void PaginaSiguiente()
    {
        if (!CanGoNext)
            return;

        CurrentPage++;
        _alCambiarPagina();
    }
}
