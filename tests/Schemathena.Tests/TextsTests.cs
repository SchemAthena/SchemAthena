using System.Globalization;
using System.Text.RegularExpressions;
using Schemathena.Core;

namespace Schemathena.Tests;

public class TextsTests
{
    [Fact]
    public void Every_language_has_the_same_keys_and_placeholders()
    {
        var fr = Texts.For("fr");
        foreach (var language in Texts.Languages)
        {
            var other = Texts.For(language);
            Assert.Equal(fr.Keys.Order(), other.Keys.Order());
            foreach (var (key, text) in fr)
                Assert.True(Placeholders(text).SetEquals(Placeholders(other[key])), $"{language}: {key}");
        }
    }

    static HashSet<string> Placeholders(string s) => Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).ToHashSet();

    [Fact]
    public void Text_follows_the_current_language()
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            Texts.Use("en");
            Assert.Equal("Table not found: X.Y", Texts.Tr("table.notFound", "X.Y"));
            Texts.Use("fr");
            Assert.Equal("Table introuvable : X.Y", Texts.Tr("table.notFound", "X.Y"));
            Assert.Equal("no.such.key", Texts.Tr("no.such.key"));
        }
        finally { CultureInfo.CurrentUICulture = before; }
    }
}
