# Changelog

**English** · [Français](CHANGELOG.fr.md)

Version numbers follow [semantic versioning](https://semver.org/).

## Unreleased

- Administration: new **Sync** tab to read the tables of an Oracle database, with a preview before writing. Reserved to
  the host machine by default (`Schemathena:Sync` setting). Other database types can be added with `ICatalogConnector`.
- Command line: `sync` uses the same connectors as the site, chosen with `--connector` (`oracle` by default).
- Sync: all schemas are read before anything is written; if one fails, the model is left untouched.
- Libraries: `Merger` and `SchemaReport` move from `Schemathena.Oracle` to `Schemathena.Core`.
- Header: the language button becomes a menu that shows the current language.
- Documentation in English by default, with the French version in `docs/fr`.

## 2.1.0

**Docker:** the `structuradb-data` volume becomes `schemathena-data`. Before updating, copy your data:
`docker run --rm -v structuradb-data:/from -v schemathena-data:/to alpine cp -a /from/. /to/`

- Interface in English or French: **EN** / **FR** button in the header (the choice is kept in a cookie), default language
  set with the `Schemathena:Language` setting or the `--lang` option. The texts are in
  `src/Schemathena.Core/Resources/i18n/{fr,en}.json`.
- Command line, sync report, exports and history in the chosen language.
- English documentation in `docs/en`.
- Header: flag on the language button, sun / moon / auto icons for the theme.
- History: one line per table added, deleted or ignored (`+`, `-`, `~`) and colored counters in the summary.
- Demo model: version 2 (table and column added, table and column deleted).
- History: changes are stored without a language and shown in the language of the person viewing them.

## 2.0.0

**StructuraDB becomes SchemAthena.** Back up your model before updating, then follow
[From StructuraDB 1.0.0](https://github.com/mikuznewycz/SchemAthena/blob/main/docs/installation.md#from-structuradb-100).

To change by hand:

- Configuration: the `StructuraDB` section becomes `Schemathena`. The application refuses to start with the old one.
- Command: `structura` becomes `schemathena`.
- Library: the `StructuraDB` package becomes `Schemathena.Web`, with `AddSchemathena` and `MapSchemathena`.
- Docker image: `ghcr.io/mikuznewycz/schemathena`. Keep the name of your current volume.

The existing database is taken over on first start; version 1.0.0 can no longer read it afterwards.

New:

- New logo.
- Dependency graph redone: successive levels, choice of direction, zoom, panning, keys, SVG and PNG export.
- Choice of light, dark or automatic theme in the header.
- Demo model: an empty initial version and a version 1 with its tables.

## 1.0.0

First public version.

- Data dictionary: tables, columns, indexes, references, search, Excel and CSV export.
- Diagrams: viewing, editor in the browser, versions, SVG and PNG export.
- Model versions and change history.
- Sync from the Oracle catalog, read-only, or from CSV files.
- Naming conventions, schema names and ignored tables can be set in the administration.
- Model import and export as JSON, suited to git.
- Three ways to use it: executable for Windows and Linux, Docker image, library for ASP.NET Core.

Known limits: the interface is in French only, there are no user accounts, and SQLite is the only database tested for
storage.
