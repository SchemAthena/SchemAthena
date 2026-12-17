using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Schemathena.Components;

/// <summary>Texte HTML-encodé avec les mots recherchés entourés de &lt;mark&gt;.</summary>
public static class Hl
{
    public static string[] Terms(string? q) => (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    public static bool Match(string text, string[] terms) => terms.All(t => text.Contains(t, StringComparison.OrdinalIgnoreCase));

    public static MarkupString Of(string? text, string[] terms)
    {
        text ??= "";
        if (terms.Length == 0 || text.Length == 0) return new MarkupString(WebUtility.HtmlEncode(text));
        var re = new Regex(string.Join("|", terms.OrderByDescending(t => t.Length).Select(Regex.Escape)), RegexOptions.IgnoreCase);
        var sb = new StringBuilder(); var last = 0;
        foreach (Match m in re.Matches(text))
        {
            sb.Append(WebUtility.HtmlEncode(text[last..m.Index])).Append("<mark>").Append(WebUtility.HtmlEncode(m.Value)).Append("</mark>");
            last = m.Index + m.Length;
        }
        sb.Append(WebUtility.HtmlEncode(text[last..]));
        return new MarkupString(sb.ToString());
    }
}
