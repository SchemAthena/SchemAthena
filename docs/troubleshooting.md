# Troubleshooting

**English** · [Français](fr/depannage.md)

## "Editing is not allowed from this machine"

By default, only the machine hosting SchemAthena can edit, and only through `localhost` or `127.0.0.1`.
Open the site at that address, or change the [editing rights](configuration.md#editing-rights).

## The site no longer answers at `http://localhost:5080`

The site is served over HTTPS only: open <https://localhost:5443>.

## The browser says the connection is not private

SchemAthena created its own certificate. Confirm the visit, or [use your own certificate](configuration.md#https).

## The port is already in use

Choose another one:

```powershell
.\schemathena.exe serve --urls https://localhost:8090
```

## The site is empty although I imported a model

The import and the site probably do not use the same database. Without `--data`, the database is in the `data` folder
next to the program; with the option, give the same folder to both commands. If the site was running during the
command-line import, restart it, or click **⟳** in the editor.

## The sync finds no table

The account used cannot see the schema. Grant it read access to its tables, or connect with the owner account. The model
is not changed in that case.

## An expected table does not appear after the sync

Check the schema's [ignored tables](configuration.md#ignored-tables), then the report written in the `reports` folder.

## My technical columns are not recognised

They depend on your [naming conventions](configuration.md#naming-conventions).

## The interface is in the wrong language

The language menu in the header changes it for your browser. The default for new visitors is the `Language`
[setting](configuration.md#language).

## The problem persists

[Open an issue](https://github.com/SchemAthena/SchemAthena/issues) with the version used, the steps and the error
message. Do not attach a real model: reproduce with the demo model if possible.
