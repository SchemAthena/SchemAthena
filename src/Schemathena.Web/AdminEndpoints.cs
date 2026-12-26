using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Schemathena.Core;

namespace Schemathena;

/// <summary>Téléchargement de l'administration : le modèle en archive zip. Le reste de la page est un composant (Admin.razor).</summary>
internal static class AdminEndpoints
{
    public static void MapAdmin(this IEndpointRouteBuilder app) =>
        app.MapProtected("/admin/api").MapGet("/export", (ModelStore store) =>
            Results.File(Exchange.Zip(store.Documents), "application/zip", $"schemathena-{DateTime.Now:yyyyMMdd-HHmm}.zip"));
}
