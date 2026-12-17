# StructuraDB

[Français](README.md) · **English**

A data dictionary and database diagram tool: browse tables, edit diagrams, track model versions, and sync from Oracle.
It runs on .NET 10 with an embedded SQLite database. **The user interface and detailed documentation are in French.**

![A StructuraDB diagram](docs/images/diagramme.jpg)

## Install

Download the Windows or Linux build from the [releases page](https://github.com/mikuznewycz/StructuraDB/releases), run it,
and open <http://localhost:5080>. .NET is included.

## Run from source

You need the .NET 10 SDK or later. Load the demo model, then start the site:

```powershell
dotnet run --project src/StructuraDB.App -- import samples/demo-model --data ./data
```
```powershell
dotnet run --project src/StructuraDB.App -- serve --data ./data
```

Open <http://localhost:5080>.

## Before you expose it

StructuraDB has no user accounts. Anyone who can reach the site can read the model. By default, only the host machine
can edit. Behind a reverse proxy on the same machine, set `StructuraDB:Editing` to `None` or add authentication.

## Embed it in an ASP.NET Core app

```csharp
builder.AddStructuraDB(o => o.CanEdit = ctx => ctx.User.IsInRole("dba"));
var app = builder.Build();
app.MapStructuraDB("/structura");
```

## More

- [Configuration](docs/configuration.md), [integration](docs/integration.md), [Oracle sync](docs/synchro-oracle.md)
  and [exchange format](docs/format-modele.md) (in French)
- [Contributing](CONTRIBUTING.md): issues and pull requests are welcome in English
- [MIT license](LICENSE) and [third-party notices](THIRD-PARTY-NOTICES.md)
