namespace StructuraDB.Components;

/// <summary>Page courante d'une grille.</summary>
public class Paging
{
    public static readonly int[] Sizes = [50, 100, 200, 500];
    public int Page { get; set; } = 1;
    public int Size { get; set; } = Sizes[0];
    private string _of = "";

    public int Pages(int total) => Math.Max(1, (total + Size - 1) / Size);

    /// <summary>Lignes de la page. of résume les filtres et le tri : quand il change, on revient à la première page.</summary>
    public IEnumerable<T> Slice<T>(IReadOnlyCollection<T> rows, string of)
    {
        if (of != _of) { _of = of; Page = 1; }
        Page = Math.Clamp(Page, 1, Pages(rows.Count));
        return rows.Skip((Page - 1) * Size).Take(Size);
    }
}
