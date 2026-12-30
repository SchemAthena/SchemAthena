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

`CanEdit` ne règle que la **modification**. Pour réserver aussi la consultation, filtrez le chemin avant `MapSchemathena` :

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

Pour lire une base Oracle, référencez aussi `src/Schemathena.Oracle` et enregistrez son connecteur :

```csharp
builder.Services.AddSingleton<ICatalogConnector, OracleConnector>();
```

L'onglet **Synchro** apparaît alors, si le réglage [`Sync`](configuration.md#synchro-depuis-le-site) l'autorise.

Pour une autre base, implémentez `ICatalogConnector` et `ICatalogSession`, sur le modèle de
[OracleConnector.cs](../../src/Schemathena.Oracle/OracleConnector.cs), et enregistrez la classe de la même façon.

## Réglages

- Les réglages de la section `Schemathena` s'appliquent aussi ; ceux passés en code l'emportent. Voir
  [Configuration](configuration.md).
- Le HTTPS relève de votre application : appelez `app.UseHttpsRedirection()` et `app.UseHsts()` avant `MapSchemathena`.
- Monté à la racine, SchemAthena applique la langue du visiteur (`CultureInfo.CurrentUICulture`) à toutes les requêtes ; monté
  sous un chemin, seulement à celles de ce chemin.
- Une application ne peut héberger qu'un seul modèle SchemAthena.
