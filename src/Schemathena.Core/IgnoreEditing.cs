using System.Text.RegularExpressions;

namespace Schemathena.Core;

/// <summary>
/// Ajout, modification et retrait des motifs de tables ignorées (voir IgnoreList). Les documents restent du texte, un motif par ligne :
/// les autres lignes, commentaires compris, sont conservées.
/// </summary>
public static class IgnoreEditing
{
    private static readonly Regex SchemaName = new(@"^[\p{L}\p{N}_$#]+$");

    public static List<IgnoreRule> All(IDocumentStore documents) => documents.All(Collections.Ignore)
        .OrderBy(d => d.Key, StringComparer.OrdinalIgnoreCase)
        .SelectMany(d => Rules(d.Key, Lines(d.Content)))
        .ToList();

    /// <summary>Ajoute un motif (previous absent) ou en remplace un, à la même place si le schéma ne change pas.</summary>
    /// <exception cref="ArgumentException">Saisie incorrecte, motif déjà présent, ou motif à remplacer disparu ; rien n'est écrit.</exception>
    public static void Save(IDocumentStore documents, IgnoreRule? previous, IgnoreRule rule)
    {
        var pattern = rule.Pattern.Trim();
        if (pattern == "") throw new ArgumentException(Texts.Tr("err.patternRequired"));
        if (pattern.StartsWith('#') || pattern.Contains('\n')) throw new ArgumentException(Texts.Tr("err.badIgnorePattern", pattern));

        var key = KeyOf(documents, rule.Schema);
        var lines = Read(documents, key);
        List<string>? oldLines = null;   // liste de l'ancien schéma, si le motif en change
        var at = -1;
        if (previous != null)
        {
            if (previous.Schema.Equals(key, StringComparison.OrdinalIgnoreCase)) at = Remove(lines, previous.Pattern);
            else Remove(oldLines = Read(documents, previous.Schema), previous.Pattern);
        }
        if (lines.Contains(pattern, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException(Texts.Tr("err.patternExists", pattern));

        if (at < 0)
        {
            // un commentaire isolé en fin de liste ne doit pas devenir celui du nouveau motif
            if (lines.Count > 0 && IsComment(lines[^1])) lines.Add("");
            at = lines.Count;
        }
        lines.Insert(at, pattern);
        var comment = string.Join(" ", rule.Comment.Split('\n', '\r').Select(l => l.Trim())).TrimStart('#').Trim();
        if (comment != "") lines.Insert(at, "# " + comment);

        documents.Batch(() =>
        {
            Write(documents, key, lines);
            if (oldLines != null) Write(documents, previous!.Schema, oldLines);
        });
    }

    /// <exception cref="ArgumentException">Le motif n'est plus dans la liste.</exception>
    public static void Delete(IDocumentStore documents, IgnoreRule rule)
    {
        var lines = Read(documents, rule.Schema);
        Remove(lines, rule.Pattern);
        Write(documents, rule.Schema, lines);
    }

    private static IEnumerable<IgnoreRule> Rules(string schema, List<string> lines) => lines
        .Select((line, i) => (line, i))
        .Where(x => x.line != "" && !IsComment(x.line))
        .DistinctBy(x => x.line, StringComparer.OrdinalIgnoreCase)
        .Select(x => new IgnoreRule(schema, x.line, string.Join(" ", lines[CommentStart(lines, x.i)..x.i].Select(l => l.TrimStart('#').Trim()))));

    /// <summary>Clé de la liste du schéma ; une liste existante garde sa casse.</summary>
    private static string KeyOf(IDocumentStore documents, string schema)
    {
        var name = schema.Trim();
        if (name == "") throw new ArgumentException(Texts.Tr("admin.schemaRequired"));
        if (documents.All(Collections.Ignore).Select(d => d.Key).FirstOrDefault(k => k.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } key) return key;
        if (!SchemaName.IsMatch(name)) throw new ArgumentException(Texts.Tr("admin.notSchema", name));
        return name.ToUpperInvariant();
    }

    /// <summary>Retire un motif, ses doublons et leurs commentaires ; rend la place du premier.</summary>
    private static int Remove(List<string> lines, string pattern)
    {
        var first = -1;
        for (int i; (i = lines.FindIndex(l => l.Equals(pattern, StringComparison.OrdinalIgnoreCase))) >= 0;)
        {
            var start = CommentStart(lines, i);
            lines.RemoveRange(start, i - start + 1);
            if (first < 0) first = start;
        }
        return first >= 0 ? first : throw new ArgumentException(Texts.Tr("err.patternGone", pattern));
    }

    private static int CommentStart(List<string> lines, int i)
    {
        while (i > 0 && IsComment(lines[i - 1])) i--;
        return i;
    }

    private static bool IsComment(string line) => line.StartsWith('#');

    private static List<string> Lines(string text) => text.TrimEnd().Split('\n').Select(l => l.Trim()).ToList();

    private static List<string> Read(IDocumentStore documents, string key) =>
        documents.Get(Collections.Ignore, key) is { } text && !string.IsNullOrWhiteSpace(text) ? Lines(text) : [];

    private static void Write(IDocumentStore documents, string key, List<string> lines)
    {
        if (lines.All(l => l == "")) documents.Delete(Collections.Ignore, key);
        else documents.Put(Collections.Ignore, key, string.Join("\n", lines));
    }
}
