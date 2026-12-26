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
builder.AddSchemathena(o =>
{
    o.CanEdit = ctx => ctx.User.IsInRole("dba");
    o.Language = "en";                 // default language; visitors can still switch
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapSchemathena("/schemathena");   // "" for the root
app.Run();
```

Call `MapSchemathena` after authentication if `CanEdit` relies on the user.

`CanEdit` only governs **editing**. If browsing must be restricted too, filter the path in the host application, before
`MapSchemathena`:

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

The **Sync** tab appears when a connector is registered and the [`Sync`](configuration.md#sync-from-the-site) setting
allows it. For Oracle, also reference `src/Schemathena.Oracle`:

```csharp
builder.Services.AddSingleton<ICatalogConnector, OracleConnector>();
```

To support another database, implement `ICatalogConnector` (name, address format, opening) and `ICatalogSession`
(reading the tables of a schema), both in `Schemathena.Core`, then register the class the same way. The preview, the
merge and the page need no change. [OracleConnector.cs](../src/Schemathena.Oracle/OracleConnector.cs) is an example.

## Settings

Settings from the `Schemathena` section apply as well; those passed in code take precedence.
See [Configuration](configuration.md).

HTTP requests to SchemAthena are redirected to HTTPS, without changing the rest of your application, except that HSTS is
sent when mounted at the root. If your application does not use HTTPS, set `o.RequireHttps = false`: see
[HTTPS](configuration.md#https).

SchemAthena sets the UI culture (`CultureInfo.CurrentUICulture`) of its requests to the chosen language. Mounted under a
path, only the requests under that path are affected; mounted at the root, all requests are.

Model settings (schema names, conventions) are shared by the whole process: an application can host only one
SchemAthena model.
