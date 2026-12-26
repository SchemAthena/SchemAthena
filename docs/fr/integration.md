# Intégrer dans une application ASP.NET Core

[English](../integration.md) · **Français**

Référencez le projet `src/Schemathena.Web`, ou générez les paquets et ajoutez-les depuis un dossier local :

```powershell
dotnet pack Schemathena.slnx -c Release -o artifacts
```

Puis, dans `Program.cs` :

```csharp
using Schemathena;

var builder = WebApplication.CreateBuilder(args);
builder.AddSchemathena(o => o.CanEdit = ctx => ctx.User.IsInRole("dba"));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapSchemathena("/schemathena");   // "" pour la racine
app.Run();
```

Appelez `MapSchemathena` après l'authentification si `CanEdit` s'appuie sur l'utilisateur.

`CanEdit` ne règle que la **modification**. Si la consultation doit être réservée elle aussi, filtrez le chemin dans
l'application hôte, avant `MapSchemathena` :

```csharp
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/schemathena") && ctx.User.Identity?.IsAuthenticated != true)
        await ctx.ChallengeAsync();   // Microsoft.AspNetCore.Authentication
    else
        await next();
});
```

## Synchro et connecteurs de base

L'onglet **Synchro** apparaît quand un connecteur est enregistré et que le réglage
[`Sync`](configuration.md#synchro-depuis-le-site) l'autorise. Pour Oracle, référencez aussi `src/Schemathena.Oracle` :

```csharp
builder.Services.AddSingleton<ICatalogConnector, OracleConnector>();
```

Pour prendre en charge une autre base, implémentez `ICatalogConnector` (nom, forme de l'adresse, ouverture) et
`ICatalogSession` (lecture des tables d'un schéma), tous deux dans `Schemathena.Core`, puis enregistrez la classe de la
même façon. L'aperçu, la fusion et la page n'ont pas à changer.
[OracleConnector.cs](../../src/Schemathena.Oracle/OracleConnector.cs) sert d'exemple.

## Réglages

Les réglages de la section `Schemathena` s'appliquent aussi ; ceux passés en code l'emportent.
Voir [Configuration](configuration.md).

Les requêtes HTTP vers SchemAthena sont redirigées vers HTTPS, sans toucher au reste de votre application, sauf l'envoi de
HSTS si elle est montée à la racine. Si votre application n'est pas en HTTPS, indiquez `o.RequireHttps = false` : voir
[HTTPS](configuration.md#https).

Les réglages du modèle (noms de schéma, conventions) sont communs à tout le processus : une application ne peut
héberger qu'un seul modèle SchemAthena.
