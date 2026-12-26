# Configuration

**English** · [Français](fr/configuration.md)

SchemAthena has two kinds of settings: application settings (where the database is, who can edit, which language) and
model settings (naming conventions), stored in the database with the tables.

## Application settings

`Schemathena` section of `appsettings.json`, or environment variables (`Schemathena__Editing=None`).

| Key | Default | Purpose |
|---|---|---|
| `Provider` | `sqlite` | database engine |
| `ConnectionString` | empty | empty = `schemathena.db` file in `DataDirectory` |
| `DataDirectory` | `data` | relative to the application folder |
| `Editing` | `Local` | who can edit, see below |
| `Sync` | `Local` | who can sync from the site, see [below](#sync-from-the-site) |
| `Path` | empty | mount path, standalone executable only (for example `/schemathena`) |
| `Language` | `fr` | default interface language: `fr` or `en`, see below |
| `KeysDirectory` | empty | keys that encrypt the passwords of saved databases; empty = `keys` in `DataDirectory` |
| `ConfigureHangfire` | `true` | `false` if the host application already configures Hangfire |

The listening address is the `Urls` key, outside the section (`http://localhost:5080` by default), or the `--urls` option.

## Language

The interface exists in French and English. `Language` sets the default language of the site and of the command-line
messages; the `--lang en` option does the same for one run. Each visitor can switch language from the menu in the
header: their choice is kept in a cookie.

```json
{
  "Schemathena": { "Language": "en" }
}
```

The texts live in `src/Schemathena.Core/Resources/i18n`: one JSON file per language (`fr.json`, `en.json`), read by
`Texts.Tr("key")` on the server and `t('key')` in the scripts. To add a language, copy `en.json` under the language code
(`de.json`…), translate the values, add the code to `Texts.Languages` and a `flag-de.svg` flag to
`src/Schemathena.Web/wwwroot/icons`. A test checks that every file has the same keys
and the same `{0}`, `{1}`… placeholders as `fr.json`.

The changes of a version are shown in the visitor's language. Those recorded as plain text by an older version of
SchemAthena stay in their original language.

## HTTPS

HTTPS is handled by ASP.NET Core. By default the site listens on `http://localhost:5080`, reachable from your machine only. To
open it to a network, give a certificate and an `https` address in `appsettings.json`:

```json
{
  "Urls": "https://0.0.0.0:5443;http://0.0.0.0:5080",
  "Kestrel": { "Certificates": { "Default": { "Path": "site.pfx", "Password": "" } } }
}
```

HTTP requests are then redirected to the HTTPS address, and browsers are told to use only HTTPS for this host name (HSTS, never
on `localhost`). Without an `https` address, nothing is redirected: ASP.NET Core only logs `Failed to determine the https port
for redirect`.

**From source**, `dotnet run` listens on <https://localhost:5443> with the .NET development certificate, and redirects
`http://localhost:5080` to it. `dotnet dev-certs https --trust` creates the certificate and makes browsers accept it.

**With Docker**, the container serves HTTP on port 8080. For HTTPS, mount the certificate and publish both ports. The container
user must be able to read the file, and `ASPNETCORE_HTTPS_PORT` is the port seen by the browser:

```yaml
    ports:
      - "8020:8080"
      - "8443:8443"
    environment:
      Urls: https://+:8443;http://+:8080
      ASPNETCORE_HTTPS_PORT: "8443"
      Kestrel__Certificates__Default__Path: /https/site.pfx
      Kestrel__Certificates__Default__Password: ""
    volumes:
      - ./https:/https:ro
```

**Behind a reverse proxy that handles HTTPS**, keep an `http` address that only the proxy can reach, have the proxy send
`X-Forwarded-For` and `X-Forwarded-Proto`, and set the environment variable `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.

## Editing rights

SchemAthena has **no user accounts**. Anyone who reaches the site can browse it.
The editor and the administration depend on `Editing`:

| Value | Who can edit |
|---|---|
| `Local` | requests coming from the host machine, addressed to `localhost`, with no proxy |
| `Everyone` | everyone who reaches the site |
| `None` | nobody |

In a host application, the `CanEdit` rule replaces `Editing`: see [Integration](integration.md).

> **Behind a reverse proxy on the same machine**, do not use `Local`. The proxy connects from the machine itself: if it
> rewrites the `Host` header and adds no proxy header (`X-Forwarded-For`, `Forwarded`, `Via`…), all its visitors look
> local. Choose `None`, or protect access with authentication.

## Sync from the site

The **Sync** tab makes the server connect to the address that was entered. It therefore has its own setting, `Sync`, with
the same values as `Editing`. It comes on top of the right to edit (`Editing` or `CanEdit`), it does not replace it.

With the default value, `Local`, the tab is hidden from other machines, and also **with Docker**: seen from the
container, no request is local. To enable it there, set `Schemathena__Sync: Everyone` and keep the port bound to
`127.0.0.1`. On a network, only open it behind authentication: the database password goes through the site.
Passwords cannot be entered on a page opened over plain HTTP from another machine: use [HTTPS](#https).

### Saved databases and automatic sync

The **Sync** tab keeps a list of databases (type, address, account, schemas): it is the only way to sync from the site.
A database's form has a **Test the connection** button. Each one can be synchronised on demand (▶: preview, then
**Apply to the model**) or on a cron schedule (`0 3 * * *`: every night at 3 am), run by [Hangfire](https://www.hangfire.io/) inside the site's
process. Automatic sync **applies** the changes to the model; the result of the last run is shown in the list.

- The password is encrypted with ASP.NET Core data protection and never sent back to the browser. The keys are in
  `data/keys` (on Windows, themselves encrypted with DPAPI). **Back up this folder with the database and protect it**:
  without it, passwords must be entered again; with Docker, it is in the `data` volume.
- Saved databases are not part of exports or imports.
- The server always uses the saved type, address and account: the password cannot be sent to another database.
  Without a saved password, it is asked for at each manual sync.
- Hangfire keeps its jobs in memory; schedules are read again from the database at each start. A host application that
  has its own Hangfire sets `ConfigureHangfire` to `false`: the jobs are added to it.

## Naming conventions

Enter them row by row in **Administration → Rules**, or in a `conventions.json` file imported with the model.

```json
{
  "systemColumns": ["CREATED_AT", "{TABLE}_UPDATED_*"],
  "referenceColumns": ["IS_ACTIVE"]
}
```

- `systemColumns`: technical columns, hidden by default on a table page and absent from diagrams.
  Without a setting: `CREATED_AT`, `CREATED_BY`, `UPDATED_AT`, `UPDATED_BY`, `DELETED_AT`.
- `referenceColumns`: a table containing one of these columns is a "reference table" (green header).
  Without a setting: none.

In patterns, `*` stands for any sequence, `?` for one character and `{TABLE}` for the table code.
Case does not matter.

## Schema names

When database accounts do not carry the name of the logical schema, for example one account per environment, a mapping
brings them together. Same tab, or `schema-names.json` file:

```json
{
  "SALES_TEST": "SALES",
  "SALES_DEV?": "SALES"
}
```

An exact name wins over a pattern, then the first pattern wins. In the grid, the arrow moves a row up. The mapping applies to later syncs; to apply it to tables
already present:

```powershell
schemathena normalize-schemas
```

## Ignored tables

One list of patterns per schema, entered row by row in **Administration → Rules**. These tables are not read by the sync, and it
removes them from the model if they are there. Technical tables whose name starts with one to four letters followed by
`$` (`BIN$…`, `DR$…`, `C$_…`) are always excluded.

## Other databases

In a host application, a database managed by EF Core is added by referencing its package and then, before startup:

```csharp
DatabaseProviders.Register("sqlserver", (options, cs) => options.UseSqlServer(cs));
```

with `Provider=sqlserver` and `ConnectionString`. The `SchemathenaDocuments` table is created if needed. Only SQLite is
supplied and tested. For non-relational storage, implement `IDocumentStore` (five methods) and set `o.Store`.

To move from one database to another: `export`, then `import`.
