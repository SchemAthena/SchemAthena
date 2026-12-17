# Intégrer dans une application ASP.NET Core

Référencez le projet `src/StructuraDB`, ou générez les paquets et ajoutez-les depuis un dossier local :

```powershell
dotnet pack StructuraDB.slnx -c Release -o artifacts
```

Puis, dans `Program.cs` :

```csharp
using StructuraDB;

var builder = WebApplication.CreateBuilder(args);
builder.AddStructuraDB(o => o.CanEdit = ctx => ctx.User.IsInRole("dba"));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapStructuraDB("/structura");   // "" pour la racine
app.Run();
```

Appelez `MapStructuraDB` après l'authentification si `CanEdit` s'appuie sur l'utilisateur.

`CanEdit` ne règle que la **modification**. Si la consultation doit être réservée elle aussi, filtrez le chemin dans
l'application hôte, avant `MapStructuraDB` :

```csharp
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/structura") && ctx.User.Identity?.IsAuthenticated != true)
        await ctx.ChallengeAsync();   // Microsoft.AspNetCore.Authentication
    else
        await next();
});
```

Les réglages de la section `StructuraDB` s'appliquent aussi ; ceux passés en code l'emportent.
Voir [Configuration](configuration.md).

Exemple complet : [samples/HostExample](../samples/HostExample/Program.cs).

```powershell
dotnet run --project samples/HostExample
```

Les réglages du modèle (noms de schéma, conventions) sont communs à tout le processus : une application ne peut
héberger qu'un seul modèle StructuraDB.
