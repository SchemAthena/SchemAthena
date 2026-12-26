using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Schemathena;

/// <summary>Pages et API de modification : droit d'éditer, et écritures venant seulement de nos propres pages.</summary>
internal static class Protected
{
    public static RouteGroupBuilder MapProtected(this IEndpointRouteBuilder app, string prefix)
    {
        var group = app.MapGroup(prefix);
        group.AddEndpointFilter(async (c, next) =>
        {
            var ctx = c.HttpContext;
            if (ctx.Features.Get<IStatusCodePagesFeature>() is { } pages) pages.Enabled = false;   // les erreurs restent en texte
            ctx.Response.Headers.CacheControl = "no-store";
            if (!ctx.RequestServices.GetRequiredService<SchemathenaAccess>().CanEdit(ctx))
                return Results.Text(Core.Texts.Tr("err.forbidden"), statusCode: StatusCodes.Status403Forbidden);
            // un autre site ne peut pas ajouter cet en-tête sans que le navigateur le bloque ; l'origine est vérifiée en plus
            var write = !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method);
            var origin = ctx.Request.Headers.Origin.ToString();
            if (write && (ctx.Request.Headers["X-Editor"] != "1" || (origin != "" && (!Uri.TryCreate(origin, UriKind.Absolute, out var o) || !o.Authority.Equals(ctx.Request.Host.Value, StringComparison.OrdinalIgnoreCase)))))
                return Results.Text(Core.Texts.Tr("err.origin"), statusCode: StatusCodes.Status403Forbidden);
            return await next(c);
        });
        return group;
    }
}
