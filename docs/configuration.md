# Configuration

**English** · [Français](fr/configuration.md)

Application settings (database, rights, language) are in `appsettings.json`. Model settings (conventions, schema names,
ignored tables) are stored in the database and edited in **Administration → Rules**.

## Application settings

`Schemathena` section of `appsettings.json`, or environment variables (`Schemathena__Editing=None`).

| Key | Default | Purpose |
|---|---|---|
| `Editing` | `Local` | who can edit, see [Editing rights](#editing-rights) |
| `Sync` | `Local` | who can sync from the site, see [Sync from the site](#sync-from-the-site) |
| `Language` | `fr` | default language: `fr` or `en` |
| `DataDirectory` | `data` | data folder, relative to the application folder |
| `Provider` | `sqlite` | database engine |
| `ConnectionString` | empty | empty = `schemathena.db` file in `DataDirectory` |
| `KeysDirectory` | empty | keys that encrypt saved passwords; empty = `keys` in `DataDirectory` |
| `Path` | empty | mount path, standalone executable only (for example `/schemathena`) |
| `ConfigureHangfire` | `true` | `false` if the host application already configures Hangfire |

The listening address is the `Urls` key, outside the section (`http://localhost:5080` by default), or the `--urls` option.

## Language

`Language`, or the `--lang` option for one run, sets the default language of the site and the command line. Each visitor
can change it in the header; their choice is kept in a cookie.

## HTTPS

By default the site listens over HTTP on your machine only. To open it to a network, give a certificate and an `https`
address in `appsettings.json`:

```json
{
  "Urls": "https://0.0.0.0:5443;http://0.0.0.0:5080",
  "Kestrel": { "Certificates": { "Default": { "Path": "site.pfx", "Password": "" } } }
}
```

HTTP requests are then redirected to HTTPS.

- **With Docker**, uncomment the lines marked `[https]` in [docker-compose.yml](../docker-compose.yml).
- **Behind a reverse proxy that handles HTTPS**, keep an `http` address that only the proxy can reach, have the proxy send
  `X-Forwarded-For` and `X-Forwarded-Proto`, and set the environment variable `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.
- **From source**, `dotnet dev-certs https --trust` creates the development certificate and makes browsers accept it.

## Editing rights

SchemAthena has **no user accounts**. Anyone who reaches the site can browse it.
The editor and the administration depend on `Editing`:

| Value | Who can edit |
|---|---|
| `Local` | requests coming from the host machine, addressed to `localhost`, with no proxy |
| `Everyone` | everyone who reaches the site |
| `None` | nobody |

In a host application, the `CanEdit` rule replaces `Editing`: see [Integration](integration.md).

> **Behind a reverse proxy on the same machine**, do not use `Local`: depending on the headers the proxy sends, all its
> visitors may look local. Choose `None`, or protect access with authentication.

## Sync from the site

The **Sync** tab makes the server connect to the address that was entered. On top of the right to edit, it therefore
requires the right given by `Sync`, which takes the same values as `Editing`.

With `Local`, the tab is hidden from other machines and in a container, where no request is local. `docker-compose.yml`
opens it with `Schemathena__Sync: Everyone`, on a port bound to `127.0.0.1`. On a network, only open it behind
authentication and over [HTTPS](#https): the database password goes through the site, and cannot be entered over plain HTTP
from another machine.

### Saved databases and automatic sync

Each saved database can be synchronised on demand, with a preview, or on a cron schedule (`0 3 * * *`: every night at
3 am). Automatic sync **applies** the changes without a preview; its last result is shown in the list.

- Passwords are encrypted, with keys kept in `data/keys`. **Back up this folder with the database and protect it**: without
  it, passwords must be entered again.
- Without a saved password, it is asked for at each manual sync.
- Saved databases are not part of exports or imports.
- Schedules are run by [Hangfire](https://www.hangfire.io/) inside the site's process. A host application that has its own
  Hangfire sets `ConfigureHangfire` to `false`: the jobs are added to it.

## Naming conventions

In **Administration → Rules**, or in a `conventions.json` file imported with the model:

```json
{
  "systemColumns": ["CREATED_AT", "{TABLE}_UPDATED_*"],
  "referenceColumns": ["IS_ACTIVE"]
}
```

- `systemColumns`: technical columns, hidden by default on a table page and absent from diagrams.
  Default: `CREATED_AT`, `CREATED_BY`, `UPDATED_AT`, `UPDATED_BY`, `DELETED_AT`.
- `referenceColumns`: a table containing one of these columns is a "reference table" (green header).
  Default: none.

In patterns, `*` stands for any sequence, `?` for one character and `{TABLE}` for the table name.
Case does not matter.

## Schema names

A mapping brings different database accounts, for example one per environment, together under one schema. Same tab, or
`schema-names.json` file:

```json
{
  "SALES_TEST": "SALES",
  "SALES_DEV?": "SALES"
}
```

An exact name wins over a pattern, then the first pattern wins. The mapping applies to later syncs;
`schemathena normalize-schemas` applies it to the tables already present.

## Ignored tables

Same tab: one list of patterns per schema. The sync does not read these tables, and removes them from the model if they are
there. Technical tables whose name starts with one to four letters followed by `$` (`BIN$…`, `DR$…`, `C$_…`) are always
excluded.

## Other databases

Only SQLite is supplied and tested. In a host application, another database managed by EF Core is added by referencing its
package and then, before startup:

```csharp
DatabaseProviders.Register("sqlserver", (options, cs) => options.UseSqlServer(cs));
```

with `Provider=sqlserver` and `ConnectionString`. For non-relational storage, implement `IDocumentStore` and set `o.Store`.
To move from one database to another: `export`, then `import`.
