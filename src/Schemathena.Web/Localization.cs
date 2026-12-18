using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Schemathena.Core;

namespace Schemathena;

/// <summary>
/// Langue de l'interface : cookie du visiteur (choix dans l'en-tête), sinon réglage Schemathena:Language.
/// Les composants Blazor gardent la culture de la requête qui ouvre leur circuit.
/// </summary>
internal static class Localization
{
    public const string Cookie = "schemathena.lang";

    public static string LanguageOf(HttpContext ctx) =>
        Texts.Normalize(ctx.Request.Cookies[Cookie])
        ?? Texts.Normalize(ctx.RequestServices.GetRequiredService<IOptions<SchemathenaOptions>>().Value.Language)
        ?? "fr";

    public static Task Middleware(HttpContext ctx, Func<Task> next)
    {
        Texts.Use(LanguageOf(ctx));
        return next();
    }

    public static void MapLocalization(this IEndpointRouteBuilder app)
    {
        // « lang/en » : mémorise le choix puis revient à la page d'où vient le clic
        // back : adresse relative à la base de l'application (ajoutée par theme.js), sinon l'en-tête Referer
        app.MapGet("/lang/{language}", (string language, string? back, HttpContext ctx) =>
        {
            var basePath = ctx.Request.PathBase.ToUriComponent() + "/";
            if (Texts.Normalize(language) is { } l)
                ctx.Response.Cookies.Append(Cookie, l, new CookieOptions { Path = basePath, MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax, IsEssential = true });
            if (back != null)   // jamais d'adresse absolue : pas de redirection vers un autre site
                return Results.LocalRedirect(basePath + (back.StartsWith('/') || back.StartsWith('\\') || back.StartsWith("lang/") || back.Contains("://") ? "" : back));
            var referer = ctx.Request.Headers.Referer.ToString();
            var ok = Uri.TryCreate(referer, UriKind.Absolute, out var u) && u.Authority.Equals(ctx.Request.Host.Value, StringComparison.OrdinalIgnoreCase)
                && u.AbsolutePath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase) && !u.AbsolutePath.Contains("/lang/");
            return Results.LocalRedirect(ok ? u!.PathAndQuery : basePath);
        });

        // textes de la langue en cours, pour les scripts (window.SCHEMATHENA_TEXTS)
        app.MapGet("/texts.js", (HttpContext ctx) =>
        {
            ctx.Response.Headers.CacheControl = "no-cache";
            ctx.Response.Headers.Vary = "Cookie";
            var json = JsonSerializer.Serialize(Texts.For(Texts.Language));
            return Results.Text($"window.SCHEMATHENA_LANG={JsonSerializer.Serialize(Texts.Language)};window.SCHEMATHENA_TEXTS={json};", "text/javascript; charset=utf-8");
        });
    }

    /// <summary>Menu des langues de l'en-tête : langue en cours sur le bouton, une entrée par langue de Texts.Languages.</summary>
    public static string Menu()
    {
        static string Flag(string l) => $"<img src=\"_content/Schemathena.Web/icons/flag-{l}.svg\" alt=\"\" />";
        static string Enc(string s) => System.Net.WebUtility.HtmlEncode(s);
        var current = Texts.Language;
        var title = Enc(Texts.Tr("lang.choose"));
        var items = string.Concat(Texts.Languages.Select(l =>
            $"<a href=\"lang/{l}\" lang=\"{l}\" hreflang=\"{l}\" data-enhance-nav=\"false\" target=\"_self\"{(l == current ? " aria-current=\"true\"" : "")}>{Flag(l)}{Enc(Texts.For(l)["lang.name"])}</a>"));
        return $"<details class=\"lang\"><summary title=\"{title}\" aria-label=\"{title} ({current.ToUpperInvariant()})\">{Flag(current)}{current.ToUpperInvariant()}</summary>"
            + $"<div class=\"choices\" role=\"group\" aria-label=\"{title}\">{items}</div></details>";
    }

    /// <summary>Remplace les « {{clé}} » d'une page HTML par leurs textes (encodés).</summary>
    public static string Translate(string html) =>
        System.Text.RegularExpressions.Regex.Replace(html, @"\{\{([\w.-]+)\}\}", m =>
            m.Groups[1].Value switch
            {
                "lang" => Texts.Language,
                "lang.menu" => Menu(),
                var key => System.Net.WebUtility.HtmlEncode(Texts.Tr(key)),
            });
}
