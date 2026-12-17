namespace Schemathena.Core;

/// <summary>Type d'une table : données ou table de référence (voir Conventions.ReferenceColumns).</summary>
public enum TableCategory { Data, Reference }

public static class TableCategories
{
    public static readonly TableCategory[] All = { TableCategory.Data, TableCategory.Reference };

    public static TableCategory Category(this TableDef t) => t.IsReference() ? TableCategory.Reference : TableCategory.Data;
    public static string Label(this TableCategory c) => Texts.Tr(c == TableCategory.Reference ? "category.reference" : "category.data");
    public static string Code(this TableCategory c) => c == TableCategory.Reference ? "ref" : "datas";

    /// <summary>Paramètre d'adresse « type=datas,ref » ; absent = les deux, « aucun » = aucun.</summary>
    public static HashSet<TableCategory> Parse(string? param) => string.IsNullOrWhiteSpace(param)
        ? new(All)
        : new(All.Where(c => param.Split(',').Contains(c.Code(), StringComparer.OrdinalIgnoreCase)));

    public static string? ToParam(IReadOnlySet<TableCategory> set) =>
        set.SetEquals(All) ? null : set.Count == 0 ? "aucun" : string.Join(",", All.Where(set.Contains).Select(Code));
}
