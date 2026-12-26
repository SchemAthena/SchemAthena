# SchemAthena

**English** · [Français](README.fr.md) · [Website](https://schemathena.github.io/SchemAthena/)

A data dictionary and database diagram tool, built with .NET 10 and an embedded SQLite database. The interface is
available in **English and French**.

![A SchemAthena diagram](docs/images/diagramme.jpg)

- **Browse**: search, table pages, relations, data dictionary export.
- **Draw**: diagram editor in the browser, SVG and PNG export.
- **Track**: model and diagram versions, with the list of changes.
- **Sync**: reads the Oracle catalog, never writes to it.
- **Embed**: standalone executable, Docker container or library for ASP.NET Core.

## Install

Download the Windows or Linux executable from the [releases page](https://github.com/SchemAthena/SchemAthena/releases),
run it and open <https://localhost:5443>. Docker and the other options are described in
[Installation](docs/installation.md).

## Run from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) or later. Load the demo model, then start the site
(here in English):

```powershell
dotnet run --project src/Schemathena.App -- import samples/demo-model --data ./data
```
```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data --lang en
```

The site is at <https://localhost:5443>. To start from scratch, skip the import and create your tables in
**Administration**.

### With Docker

```powershell
docker compose up -d --build
```

The site is at <https://localhost:8020>, reachable from your machine only. Load the model in
**Administration → Import / export**.

### Standalone executable

```powershell
dotnet publish src/Schemathena.App -c Release -r win-x64 --self-contained -o publish
```

Nothing to install on the target machine: run `publish\schemathena.exe`. The database is created in `publish\data`.

## Language

Each visitor picks the language from the language menu in the header. The default language is the
`Schemathena:Language` setting (`fr` or `en`) or the `--lang` option. See [Language](docs/configuration.md#language),
which also explains how to add a language.

## Before you expose the site

SchemAthena has no user accounts. Anyone who reaches the site can browse it, and only the host machine can edit by
default. Behind a reverse proxy or on a network, read [Editing rights](docs/configuration.md#editing-rights).

## Command line

| Command | Effect |
|---|---|
| `schemathena [serve]` | starts the site |
| `schemathena import <folder\|zip> [--replace]` | loads a model |
| `schemathena export <folder\|file.zip>` | writes the model (backup, git) |
| `schemathena version [--comment …] [--version …] [--dry-run] [--force]` | freezes a model version |
| `schemathena sync <user> <host:port/service> <SCHEMAS> [--connector <type>] [--dry-run] [--prune]` | syncs from a database (Oracle) |
| `schemathena sync-csv <folder> <SCHEMAS> [--dry-run] [--prune]` | syncs from CSV files |
| `schemathena normalize-schemas` | applies schema names to the tables already present |

Common options: `--data <folder>`, `--db <connection>`, `--provider <name>`, `--lang <fr|en>`.
From source, replace `schemathena` with `dotnet run --project src/Schemathena.App --`.

## Embed it in an ASP.NET Core app

```csharp
builder.AddSchemathena(o => { o.CanEdit = ctx => ctx.User.IsInRole("dba"); o.Language = "en"; });
var app = builder.Build();
app.MapSchemathena("/schemathena");
```

## Documentation

- [Installation](docs/installation.md) and updates
- [Usage](docs/usage.md): tables, diagrams, versions, shortcuts
- [Configuration](docs/configuration.md): settings, language, rights, naming conventions, other databases
- [Integration](docs/integration.md) in an ASP.NET Core application
- [Oracle sync](docs/oracle-sync.md)
- [Exchange format](docs/exchange-format.md)
- [Troubleshooting](docs/troubleshooting.md)

## Code layout

| Folder | Content |
|---|---|
| `src/Schemathena.Core` | model, comparison, versions, export, translations (`Resources/i18n`) |
| `src/Schemathena.Data` | embedded database and database providers |
| `src/Schemathena.Oracle` | Oracle catalog reading and merge |
| `src/Schemathena.Web` | embeddable library: pages, editor, administration |
| `src/Schemathena.App` | `schemathena` executable |
| `samples` | demo model |
| `tests` | automated tests |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md): issues and pull requests are welcome in English. For a security issue, follow
[SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE). Third-party components, including the Oracle driver, have their own licenses:
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
