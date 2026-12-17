using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>Export du dictionnaire de données : une ligne par colonne (feuille « Colonnes ») et une par table (feuille « Tables »).</summary>
public static class DictionaryExport
{
    public static string[] ColumnHeaders => Headers("schema", "table", "tableLabel", "tableType", "column", "label", "type", "nature", "mandatory", "pk", "fkTo", "index", "default", "comment");
    public static string[] TableHeaders => Headers("schema", "table", "label", "comment", "tableType", "columnCount", "pk", "indexCount", "refCount", "refByCount", "diagrams");
    static string[] Headers(params string[] keys) => keys.Select(k => Texts.Tr("xport." + k)).ToArray();

    static string Yes(bool b) => b ? Texts.Tr("common.yes") : "";

    public static List<string[]> ColumnRows(IEnumerable<TableDef> tables)
    {
        var rows = new List<string[]>();
        foreach (var t in tables)
            foreach (var c in t.Columns)
            {
                var fks = t.ForeignKeys.SelectMany(f => f.Columns.Where(x => x.Child == c.Code).Select(x => (f.ParentSchema == t.Schema ? "" : f.ParentSchema + ".") + f.ParentTable + "." + x.Parent));
                var ixs = t.Indexes.Select(ix => (ix, pos: ix.Columns.IndexOf(c.Code))).Where(x => x.pos >= 0)
                    .Select(x => x.ix.Name + (x.ix.Unique ? " (" + Texts.Tr("table.unique").ToLowerInvariant() + ")" : "") + (x.ix.Columns.Count > 1 ? $" [{x.pos + 1}/{x.ix.Columns.Count}]" : ""));
                rows.Add(new[]
                {
                    t.Schema, t.Code, t.Label, t.Category().Label(), c.Code, c.Label, c.Type,
                    Texts.Tr(t.Kind(c) switch { ColKind.Key => "xport.kindKey", ColKind.System => "common.system", _ => "xport.kindData" }),
                    Yes(c.Mandatory), Yes(t.Pk.Contains(c.Code)), string.Join(" ; ", fks), string.Join(" ; ", ixs), c.Default, c.Comment,
                });
            }
        return rows;
    }

    public static List<string[]> TableRows(IEnumerable<TableDef> tables, ModelStore store) =>
        tables.Select(t => new[]
        {
            t.Schema, t.Code, t.Label, t.Comment, t.Category().Label(), t.Columns.Count.ToString(), string.Join(", ", t.Pk), t.Indexes.Count.ToString(),
            t.ForeignKeys.Select(f => f.ParentId).Distinct(StringComparer.OrdinalIgnoreCase).Count().ToString(),
            store.ReferencedBy(t.Id).Select(x => x.Child.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count().ToString(),
            string.Join(", ", store.DiagramsOf(t.Id).Select(d => d.Code).Order()),
        }).ToList();

    // ---------- CSV (séparateur « ; », UTF-8 avec BOM : s'ouvre directement dans Excel en français) ----------
    public static byte[] Csv(string[] headers, List<string[]> rows)
    {
        static string Q(string s) => s.Contains(';') || s.Contains('"') || s.Contains('\n') || s.Contains('\r') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        var sb = new StringBuilder();
        sb.Append(string.Join(';', headers.Select(Q))).Append("\r\n");
        foreach (var r in rows) sb.Append(string.Join(';', r.Select(Q))).Append("\r\n");
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    // ---------- XLSX (écrit à la main : aucune dépendance) ----------
    static readonly Regex Bad = new(@"[\x00-\x08\x0B\x0C\x0E-\x1F]", RegexOptions.Compiled);
    static string X(string s) => System.Security.SecurityElement.Escape(Bad.Replace(s ?? "", ""));
    static string Col(int i) { var s = ""; for (i++; i > 0; i = (i - 1) / 26) s = (char)('A' + (i - 1) % 26) + s; return s; }

    public static byte[] Xlsx(params (string Name, string[] Headers, List<string[]> Rows)[] sheets)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Add(string name, string content) { var e = zip.CreateEntry(name, CompressionLevel.Optimal); using var w = new StreamWriter(e.Open(), new UTF8Encoding(false)); w.Write(content); }
            Add("[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>"
                + string.Concat(sheets.Select((s, i) => $"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>")) + "</Types>");
            Add("_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Add("xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>"
                + string.Concat(sheets.Select((s, i) => $"<sheet name=\"{X(s.Name)}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>")) + "</sheets></workbook>");
            Add("xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + string.Concat(sheets.Select((s, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>"))
                + $"<Relationship Id=\"rId{sheets.Length + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
            Add("xl/styles.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font></fonts><fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF4F46E5\"/><bgColor indexed=\"64\"/></patternFill></fill></fills><borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs><cellXfs count=\"2\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/><xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/></cellXfs></styleSheet>");
            for (int i = 0; i < sheets.Length; i++)
            {
                var (_, headers, rows) = sheets[i];
                var sb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews><cols>");
                for (int c = 0; c < headers.Length; c++)
                {
                    var max = Math.Max(headers[c].Length, rows.Take(500).Select(r => c < r.Length ? Math.Min(r[c].Length, 60) : 0).DefaultIfEmpty(0).Max());
                    sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{Math.Clamp(max + 3, 8, 64)}\" customWidth=\"1\"/>");
                }
                sb.Append("</cols><sheetData><row r=\"1\">");
                for (int c = 0; c < headers.Length; c++) sb.Append($"<c r=\"{Col(c)}1\" t=\"inlineStr\" s=\"1\"><is><t>{X(headers[c])}</t></is></c>");
                sb.Append("</row>");
                for (int r = 0; r < rows.Count; r++)
                {
                    sb.Append($"<row r=\"{r + 2}\">");
                    for (int c = 0; c < rows[r].Length; c++)
                        if (rows[r][c] != "") sb.Append($"<c r=\"{Col(c)}{r + 2}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{X(rows[r][c])}</t></is></c>");
                    sb.Append("</row>");
                }
                sb.Append($"</sheetData><autoFilter ref=\"A1:{Col(headers.Length - 1)}{Math.Max(rows.Count + 1, 2)}\"/></worksheet>");
                Add($"xl/worksheets/sheet{i + 1}.xml", sb.ToString());
            }
        }
        return ms.ToArray();
    }
}
