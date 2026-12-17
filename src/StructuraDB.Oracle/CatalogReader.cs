using System.Text.RegularExpressions;
using StructuraDB.Core;

namespace StructuraDB.Oracle;

using Row = Dictionary<string, string>;

/// <summary>Transforme les lignes du catalogue en TableDef (structure telle qu'elle est dans la base).</summary>
public static class CatalogReader
{
    // Représentation stable des types : en changer créerait de faux écarts avec les modèles existants.
    public static string DbType(Row r)
    {
        var b = r["data_type"];
        if (Regex.IsMatch(b, "^(VARCHAR2|NVARCHAR2|CHAR|NCHAR)$"))
            return $"{b}({(r["char_length"] != "" ? r["char_length"] : r["data_length"])}{(r["char_used"] == "C" ? " CHAR" : "")})";
        if (b == "NUMBER")
            return r["data_precision"] != "" ? $"NUMBER({r["data_precision"]}{(r["data_scale"] != "" && r["data_scale"] != "0" ? "," + r["data_scale"] : "")})" : "NUMBER";
        if (b.StartsWith("TIMESTAMP")) return Regex.Replace(b, @"\(\d\)", "");
        return b;
    }

    public static Dictionary<string, TableDef> Read(IRowSource src, string owner, IgnoreList ignore, List<string> ignored)
    {
        var tables = new Dictionary<string, TableDef>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in src.Rows("tables", owner))
        {
            if (TableFilter.IsExcluded(r["table_name"])) continue;
            else if (ignore.Matches(SchemaNames.Normalize(owner), r["table_name"])) ignored.Add(r["table_name"]);
            else tables[r["table_name"]] = new TableDef { Schema = SchemaNames.Normalize(owner), Code = r["table_name"], Comment = r["table_comment"] };
        }
        if (tables.Count == 0) return tables;

        foreach (var r in src.Rows("columns", owner))
            if (tables.TryGetValue(r["table_name"], out var t))
                t.Columns.Add(new ColumnDef { Code = r["column_name"], Type = DbType(r), Mandatory = r["nullable"] == "N", Comment = r["column_comment"] });

        foreach (var r in src.Rows("pk", owner))
            if (tables.TryGetValue(r["table_name"], out var t)) t.Pk.Add(r["column_name"]);

        var fks = new Dictionary<string, ForeignKeyDef>();
        foreach (var r in src.Rows("fk", owner))
        {
            if (!tables.TryGetValue(r["child_table"], out var t)) continue;
            var key = r["child_table"] + "|" + r["constraint_name"];
            if (!fks.TryGetValue(key, out var fk))
            {
                fks[key] = fk = new ForeignKeyDef { Name = r["constraint_name"], ParentSchema = SchemaNames.Normalize(r["parent_owner"] != "" ? r["parent_owner"] : owner), ParentTable = r["parent_table"], OnDelete = r["delete_rule"] };
                t.ForeignKeys.Add(fk);
            }
            fk.Columns.Add(new FkColumn { Child = r["child_column"], Parent = r["parent_column"] });
        }

        var ixs = new Dictionary<string, IndexDef>();
        foreach (var r in src.Rows("indexes", owner))
        {
            if (!tables.TryGetValue(r["table_name"], out var t)) continue;
            var key = r["table_name"] + "|" + r["index_name"];
            if (!ixs.TryGetValue(key, out var ix)) { ixs[key] = ix = new IndexDef { Name = r["index_name"], Unique = r["uniqueness"] == "UNIQUE" }; t.Indexes.Add(ix); }
            ix.Columns.Add(r["column_name"]);
        }
        return tables;
    }
}
