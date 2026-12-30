# Embedding in an ASP.NET Core application

**English** · [Français](fr/integration.md)

Reference the `src/Schemathena.Web` project, or build the packages and add them from a local folder:

```powershell
dotnet pack Schemathena.slnx -c Release -o artifacts
```

Then, in `Program.cs`:

```csharp
using Schemathena;

var builder = WebApplication.CreateBuilder(args);
builder.AddSchemathena(o => { o.CanEdit = ctx => ctx.User.IsInRole("dba"); o.Language = "en"; });

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapSchemathena("/schemathena");   // "" for the root
app.Run();
```

`CanEdit` only governs **editing**. To restrict browsing too, filter the path before `MapSchemathena`:

```csharp
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/schemathena") && ctx.User.Identity?.IsAuthenticated != true)
        await ctx.ChallengeAsync();   // Microsoft.AspNetCore.Authentication
    else
        await next();
});
```

## Sync and database connectors

To read an Oracle database, also reference `src/Schemathena.Oracle` and register its connector:

```csharp
builder.Services.AddSingleton<ICatalogConnector, OracleConnector>();
```

The **Sync** tab then appears, if the [`Sync`](configuration.md#sync-from-the-site) setting allows it.

For another database, implement `ICatalogConnector` and `ICatalogSession`, following
[OracleConnector.cs](../src/Schemathena.Oracle/OracleConnector.cs), and register the class the same way.

## Settings

- Settings from the `Schemathena` section apply as well; those passed in code take precedence. See
  [Configuration](configuration.md).
- HTTPS is up to your application: call `app.UseHttpsRedirection()` and `app.UseHsts()` before `MapSchemathena`.
- Mounted at the root, SchemAthena applies the visitor's language (`CultureInfo.CurrentUICulture`) to all requests; mounted
  under a path, only to the requests under that path.
- An application can host only one SchemAthena model.
