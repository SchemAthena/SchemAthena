using System.Text.Json.Serialization;

namespace Schemathena.Core;

/// <summary>Colonne. Code/Type/Mandatory/Default viennent de la base (synchro) ; Label/Comment sont saisis dans l'application.</summary>
public class ColumnDef
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Comment { get; set; } = "";
    public string Type { get; set; } = "";
    public bool Mandatory { get; set; }
    public string Default { get; set; } = "";
}

public class IndexDef
{
    public string Name { get; set; } = "";
    public bool Unique { get; set; }
    public List<string> Columns { get; set; } = new();
}

public class FkColumn
{
    public string Child { get; set; } = "";
    public string Parent { get; set; } = "";
}

/// <summary>Clé étrangère, portée par la table enfant.</summary>
public class ForeignKeyDef
{
    public string Name { get; set; } = "";
    public string ParentSchema { get; set; } = "";
    public string ParentTable { get; set; } = "";
    public List<FkColumn> Columns { get; set; } = new();
    public string OnDelete { get; set; } = "";
    public string ParentId => ParentSchema + "." + ParentTable;
}

public class TableDef
{
    public string Schema { get; set; } = "";
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string Comment { get; set; } = "";
    /// <summary>Créée dans l'application : la synchro ne la signale pas absente et ne la supprime pas.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Manual { get; set; }
    public List<ColumnDef> Columns { get; set; } = new();
    public List<string> Pk { get; set; } = new();
    public List<IndexDef> Indexes { get; set; } = new();
    public List<ForeignKeyDef> ForeignKeys { get; set; } = new();

    [System.Text.Json.Serialization.JsonIgnore]
    public string Id => Schema + "." + Code;
}

public class DiagramTable
{
    public string Id { get; set; } = "";   // SCHEMA.TABLE
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    /// <summary>Table masquée dans ce diagramme (position conservée).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Hidden { get; set; }
    /// <summary>Colonnes repliées : seul l'en-tête de la table est affiché.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Collapsed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Color { get; set; }
}

public class DiagramPoint
{
    public double X { get; set; }
    public double Y { get; set; }
}

/// <summary>Lien ajouté à la main (« lien virtuel »), ou réglage d'un lien de clé étrangère (Fk = true).</summary>
public class DiagramLink
{
    public string Id { get; set; } = "";
    public string From { get; set; } = "";   // table (SCHEMA.TABLE) ou forme
    public string To { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Fk { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Hidden { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Label { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Style { get; set; }   // solid | dashed | dotted
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Start { get; set; }   // none | arrow | open | dot | diamond | crow
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? End { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Route { get; set; }   // straight | ortho | curve
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Color { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DiagramPoint>? Points { get; set; }
}

/// <summary>Élément graphique : groupe, rectangle, ellipse, note ou texte.</summary>
public class DiagramShape
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "rect";   // group | rect | ellipse | note | text
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Text { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Color { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Size { get; set; }   // taille du texte
}

/// <summary>Réglages d'affichage enregistrés avec le diagramme : le site l'ouvre comme dans l'éditeur.</summary>
public class DiagramViewOptions
{
    public bool Keys { get; set; } = true;
    public bool Data { get; set; } = true;
    public bool Labels { get; set; }
    public bool Types { get; set; } = true;   // type des colonnes et « NN »
    public int Max { get; set; } = 20;    // lignes par table, 0 = toutes
    public int Text { get; set; } = 100;  // %
}

public class DiagramDef
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Category { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Description { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DiagramViewOptions? View { get; set; }
    public List<DiagramTable> Tables { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DiagramLink>? Links { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DiagramShape>? Shapes { get; set; }

    /// <summary>Schéma choisi pour le diagramme, sinon le schéma majoritaire de ses tables.</summary>
    [JsonIgnore]
    public string CategoryName => !string.IsNullOrWhiteSpace(Category) ? Category
        : Tables.GroupBy(t => t.Id.Split('.')[0]).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? Texts.Tr("common.others");
}
