# Changelog

**English** · [Français](CHANGELOG.fr.md)

Version numbers follow [semantic versioning](https://semver.org/).

## Unreleased

- Support for StructuraDB, the former name of SchemAthena (1.0.0), is removed: the `structuradb.db` file, the
  `StructuraDocuments` table and the `StructuraDB` configuration section are no longer recognised. **To check when updating**:
  if your `data` folder contains `structuradb.db` and not `schemathena.db`, open it once with 4.2.0, stop the site, then
  rename it to `schemathena.db`. Also rename the `StructuraDB` section to `Schemathena`: otherwise its settings, including
  `Editing`, are ignored.
- The old addresses `/t/…`, `/d` and `/d/…`, replaced by `/tables/…` and `/diagrammes/…`, and the old tabs `admin#ignorees` and
  `admin#conventions`, replaced by `admin#regles`, are removed.
- Simpler documentation; the list of commands is in
  [Usage](https://github.com/SchemAthena/SchemAthena/blob/main/docs/usage.md#command-line).

## 4.2.0

- Deleting a model version no longer modifies the previous version: its changes become unversioned again, and the next version
  takes them over.
- **History** page and history tab of a table: **unversioned changes** are shown first.
- A version created before 4.2.0 can be deleted the same way. But if you then undo one of its changes in the model, both the
  change and its reversal are listed.

## 4.1.0

- Diagram editor: new items: link to another diagram, link to a web page, database, actor and colour legend. The links open
  with a click when viewing the diagram; renaming a diagram updates the links to it.

## 4.0.0

- Administration: a **Rules** tab replaces **Ignored tables** and **Conventions** (schema names included). In its grids, each
  row can be added, edited and removed, instead of text and JSON boxes. The stored format does not change.
- Administration: the page title is no longer outlined when the page opens.
- `Schemathena.Core` package: `IgnoreList.Read` and `IgnoreList.Save` are replaced by `IgnoreEditing`.
- HTTPS is handled by ASP.NET Core alone (`UseHttpsRedirection`, `UseHsts`, Kestrel certificate). SchemAthena no longer creates
  a certificate, and the `RequireHttps` setting is removed.
- **To check when updating from 3.0.0**: the default address is `http://localhost:5080` again, and the container port 8080. If
  you keep `https://localhost:5443` in `Urls`, give a certificate, otherwise the site does not start. Behind a reverse proxy,
  set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. In a host application, remove `o.RequireHttps` and call
  `UseHttpsRedirection`. See [HTTPS](https://github.com/SchemAthena/SchemAthena/blob/main/docs/configuration.md#https).

## 3.0.0

- Diagram editor: a shape or group covered by a larger one that contains it can be selected and moved on its own.
- Diagram editor: a plain click on an item of a multiple selection keeps only that item selected.
- Administration and editor dialogs rewritten in C# (Blazor); SweetAlert2 is no longer used. An error in a form is shown in
  the form, which stays open.
- The internal addresses under `/admin/api` and `/editeur/api` that the pages no longer need are removed; the zip export
  (`/admin/api/export`) stays.
- **To check when updating**: the site is served over HTTPS only, at <https://localhost:5443> instead of
  `http://localhost:5080`. Without a certificate in the configuration, one is created. If you keep your
  `appsettings.json`, replace its `Urls` address. With Docker, the container port is 8443 instead of 8080.
  Behind a reverse proxy or in a host application, read
  [HTTPS](https://github.com/SchemAthena/SchemAthena/blob/main/docs/configuration.md#https).
- `RequireHttps` setting (on by default): HTTP requests are redirected, never served. When it is off, a sync password cannot
  be entered over plain HTTP from another machine.

## 2.3.0

- Versions: the latest version can be deleted from the administration. The model is not touched and
  no change is lost: what the version described is attached to the previous one.
- Versions: choice of the automatic number format (`version-format.json` setting, `{yy}.{ww}.{n}` by default), also used
  for diagram versions.
- Sync: saved databases, with an encrypted password, synchronised on demand or on a cron schedule (Hangfire).
  The list of databases becomes the only way to sync from the site; its form has a **Test the connection** button.

## 2.2.0

- Administration: new **Sync** tab to read the tables of an Oracle database, with a preview before writing. Reserved to
  the host machine by default (`Schemathena:Sync` setting). Other database types can be added with `ICatalogConnector`.
- Command line: `sync` uses the same connectors as the site, chosen with `--connector` (`oracle` by default).
- Sync: all schemas are read before anything is written; if one fails, the model is left untouched.
- Libraries: `Merger` and `SchemaReport` move from `Schemathena.Oracle` to `Schemathena.Core`.
- Header: the language button becomes a menu that shows the current language.
- Documentation in English by default, with the French version in `docs/fr`.

## 2.1.0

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
