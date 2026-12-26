using Schemathena.Core;

namespace Schemathena.Components.Dialogs;

/// <summary>Saisie d'une table dans TableDialog : lignes modifiables, puis table à enregistrer.</summary>
public class TableForm
{
    public class Column
    {
        /// <summary>Colonne d'origine ; null si elle vient d'être ajoutée.</summary>
        public ColumnDef? Was { get; init; }
        public bool Pk { get; set; }
        public string Code { get; set; } = "";
        public string Type { get; set; } = "";
        public bool Mandatory { get; set; }
        public string Label { get; set; } = "";
        public string Comment { get; set; } = "";
    }

    public class Key
    {
        public string Parent { get; set; } = "";
        public string Local { get; set; } = "";
        public string Target { get; set; } = "";
        public string Name { get; set; } = "";
        public string OnDelete { get; init; } = "";
    }

    private readonly TableDef? _was;
    public string Schema { get; set; }
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Comment { get; set; } = "";
    public List<Column> Columns { get; } = [];
    public List<Key> Keys { get; } = [];

    /// <summary>Nouvelle table, avec une colonne ID clé primaire.</summary>
    public TableForm(string schema)
    {
        Schema = schema;
        Columns.Add(new() { Code = "ID", Type = "number", Mandatory = true, Pk = true });
    }

    public TableForm(TableDef t)
    {
        _was = t;
        (Schema, Code, Label, Comment) = (t.Schema, t.Code, t.Label, t.Comment);
        Columns.AddRange(t.Columns.Select(c => new Column { Was = c, Pk = t.Pk.Contains(c.Code), Code = c.Code, Type = c.Type, Mandatory = c.Mandatory, Label = c.Label, Comment = c.Comment }));
        Keys.AddRange(t.ForeignKeys.Select(f => new Key { Parent = f.ParentId, Local = Join(f.Columns.Select(c => c.Child)), Target = Join(f.Columns.Select(c => c.Parent)), Name = f.Name, OnDelete = f.OnDelete }));
    }

    public static string Join(IEnumerable<string> columns) => string.Join(", ", columns);
    private static string[] Split(string columns) => columns.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // texte non retouché : on garde l'original (espaces, fins de ligne), pour ne pas créer de faux changements
    private static string Keep(string? was, string now) => was != null && now.ReplaceLineEndings("\n").Trim() == was.ReplaceLineEndings("\n").Trim() ? was : now.Trim();

    /// <summary>Colonnes renommées : ancien code → nouveau.</summary>
    public Dictionary<string, string> Renamed() => Columns.Where(c => c.Was != null && c.Code.Trim() is { Length: > 0 } code && code != c.Was.Code)
        .ToDictionary(c => c.Was!.Code, c => c.Code.Trim());

    /// <exception cref="ArgumentException">Clé étrangère mal écrite.</exception>
    public TableDef ToTable()
    {
        var rows = Columns.Where(c => c.Code.Trim() != "" || c.Type.Trim() != "").ToList();
        return new()
        {
            Schema = Schema.Trim(), Code = Code.Trim(), Label = Keep(_was?.Label, Label), Comment = Keep(_was?.Comment, Comment),
            Columns = rows.Select(c => new ColumnDef { Code = c.Code.Trim(), Type = c.Type.Trim(), Mandatory = c.Mandatory, Label = Keep(c.Was?.Label, c.Label), Comment = Keep(c.Was?.Comment, c.Comment), Default = c.Was?.Default ?? "" }).ToList(),
            Pk = rows.Where(c => c.Pk).Select(c => c.Code.Trim()).ToList(),
            ForeignKeys = Keys.Where(k => k.Parent.Trim() != "").Select(ToKey).ToList(),
        };
    }

    private static ForeignKeyDef ToKey(Key k)
    {
        var parent = k.Parent.Trim();
        var dot = parent.IndexOf('.');
        if (dot < 1) throw new ArgumentException(Texts.Tr("manage.errParent", parent));
        string[] from = Split(k.Local), to = Split(k.Target);
        if (from.Length != to.Length) throw new ArgumentException(Texts.Tr("manage.errColumns", parent));
        return new()
        {
            Name = k.Name.Trim(), ParentSchema = parent[..dot], ParentTable = parent[(dot + 1)..], OnDelete = k.OnDelete,
            Columns = from.Zip(to, (c, p) => new FkColumn { Child = c, Parent = p }).ToList(),
        };
    }
}
