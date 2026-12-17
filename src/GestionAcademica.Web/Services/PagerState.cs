namespace GestionAcademica.Web.Services;

/// <summary>Estado de paginación en memoria de una sección.</summary>
public sealed class PagerState
{
    private static readonly int[] DefaultPageSizes = [10, 25, 50];

    public int Page { get; set; } = 1;
    public void Reset() => Page = 1;
    public int PageSize { get; set; } = 10;
    public IReadOnlyList<int> PageSizes => DefaultPageSizes;

    public IReadOnlyList<T> Of<T>(IReadOnlyList<T> items)
    {
        var maxPage = Math.Max(1, (int)Math.Ceiling(items.Count / (double)PageSize));
        if (Page > maxPage)
            Page = maxPage;

        return items
            .Skip((Page - 1) * PageSize)
            .Take(PageSize)
            .ToList();
    }

    public void ChangeSize(int size)
    {
        PageSize = size <= 0 ? 10 : size;
        Page = 1;
    }
}
