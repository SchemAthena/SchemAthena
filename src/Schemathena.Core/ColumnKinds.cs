namespace Schemathena.Core;

/// <summary>Classement des colonnes (clés / données / système) et notion de « table de référence ».</summary>
public static class ColumnKinds
{
    public static bool IsSystem(this TableDef t, ColumnDef c) => Conventions.Matches(Conventions.Current.SystemColumns, t, c);

    public static bool IsKey(this TableDef t, ColumnDef c) =>
        t.Pk.Contains(c.Code) || t.ForeignKeys.Any(f => f.Columns.Any(x => x.Child == c.Code));

    public static ColKind Kind(this TableDef t, ColumnDef c) =>
        t.IsKey(c) ? ColKind.Key : t.IsSystem(c) ? ColKind.System : ColKind.Data;

    public static bool IsReference(this TableDef t) => t.Columns.Any(c => Conventions.Matches(Conventions.Current.ReferenceColumns, t, c));

    public static List<ColumnDef> Visible(this TableDef t, bool keys, bool data, bool system) =>
        t.Columns.Where(c => t.Kind(c) switch { ColKind.Key => keys, ColKind.Data => data, _ => system }).ToList();
}
