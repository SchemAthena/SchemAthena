namespace Schemathena.Components;

/// <summary>Tri d'une grille : colonne courante + sens, avec écriture/lecture dans l'adresse (« code » ou « -code »).</summary>
public class Sorter
{
    public string Key { get; private set; } = "";
    public bool Desc { get; private set; }

    public void Toggle(string key) { if (Key == key) Desc = !Desc; else { Key = key; Desc = false; } }
    public void Reset() { Key = ""; Desc = false; }

    public string? ToParam() => Key == "" ? null : (Desc ? "-" : "") + Key;
    public void FromParam(string? p)
    {
        if (string.IsNullOrEmpty(p)) { Reset(); return; }
        Desc = p.StartsWith('-'); Key = p.TrimStart('-');
    }

    sealed class Cmp : IComparer<object?>
    {
        public int Compare(object? a, object? b) => (a, b) switch
        {
            (string x, string y) => string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase),
            (IComparable x, _) when b != null && a!.GetType() == b.GetType() => x.CompareTo(b),
            _ => 0
        };
    }
    static readonly Cmp C = new();

    /// <summary>Trie selon la colonne courante ; les valeurs vides vont toujours à la fin. Sans colonne, l'ordre d'origine est conservé.</summary>
    public IEnumerable<T> Apply<T>(IEnumerable<T> src, IReadOnlyDictionary<string, Func<T, object?>> keys)
    {
        if (Key == "" || !keys.TryGetValue(Key, out var k)) return src;
        var o = src.OrderBy(x => k(x) is null or "");
        return Desc ? o.ThenByDescending(k, C) : o.ThenBy(k, C);
    }
}
