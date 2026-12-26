using System.Text;

namespace Schemathena.Oracle;

using Row = Dictionary<string, string>;

/// <summary>Lit des CSV extraits du catalogue (DOSSIER/SCHEMA/tables.csv, columns.csv, pk.csv, fk.csv, indexes.csv) : utile hors réseau et pour les tests.</summary>
public sealed class CsvRows : IRowSource
{
    private readonly string _dir;
    public CsvRows(string dir) { _dir = dir; }

    public List<Row> Rows(string query, string owner)
    {
        var file = Path.Combine(_dir, owner, query + ".csv");
        if (!File.Exists(file)) return new();
        var s = File.ReadAllText(file, Encoding.UTF8).TrimStart('﻿');
        var rows = new List<List<string>>(); var row = new List<string>(); var cur = new StringBuilder(); bool q = false;
        for (int i = 0; i < s.Length; i++)
        {
            var ch = s[i];
            if (q) { if (ch == '"') { if (i + 1 < s.Length && s[i + 1] == '"') { cur.Append('"'); i++; } else q = false; } else cur.Append(ch); }
            else if (ch == '"') q = true;
            else if (ch == ',') { row.Add(cur.ToString()); cur.Clear(); }
            else if (ch is '\n' or '\r')
            {
                if (ch == '\r' && i + 1 < s.Length && s[i + 1] == '\n') i++;
                row.Add(cur.ToString()); cur.Clear();
                if (row.Count > 1 || row[0] != "") rows.Add(row);
                row = new();
            }
            else cur.Append(ch);
        }
        if (cur.Length > 0 || row.Count > 0) { row.Add(cur.ToString()); rows.Add(row); }
        if (rows.Count == 0) return new();
        var head = rows[0].Select(h => h.ToLowerInvariant()).ToArray();
        return rows.Skip(1).Select(r => { var d = new Row(); for (int i = 0; i < head.Length; i++) d[head[i]] = i < r.Count ? r[i] : ""; return d; }).ToList();
    }

    public void Dispose() { }
}
