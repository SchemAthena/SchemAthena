# Oracle sync

**English** · [Français](fr/synchro-oracle.md)

The sync reads the Oracle catalog (`ALL_*` views) and updates the model. It never writes to Oracle and does not need an
Oracle client.

## From the site

In **Administration → Sync**, add the database with **+ New database**: address (`host:port/service`), account,
password and schemas; **Test the connection** checks them before saving. Then click ▶ on its row: the changes are
shown first, and nothing is written until you click **Apply to the model**. The same database can also be synchronised
automatically on a schedule: see [Saved databases](configuration.md#saved-databases-and-automatic-sync).

The tab is only available from the host machine by default: see
[Sync from the site](configuration.md#sync-from-the-site).

## From the command line

The command and the site share the same connectors and the same merge: the same choices give the same result.

```powershell
schemathena sync <user> <host:port/service> <SCHEMA1,SCHEMA2> --dry-run
```

The password is asked on screen, or read from the `ORACLE_PASSWORD` variable. It is not stored.

| Option | Effect |
|---|---|
| `--connector <type>` | database type, `oracle` by default |
| `--dry-run` | dry run: nothing is written to the model |
| `--prune` | deletes from the model the tables missing from the database |
| `--lang en` | messages and report in English |

Each command-line run writes a Markdown report in the `reports` folder of the current directory.

## What is taken over

- **The database is authoritative** for the structure: columns, types, mandatory flag, keys, indexes.
- **The model is kept** for labels, entered comments and default values. An Oracle comment only fills an empty comment.
- A table missing from the database is reported, and deleted only with `--prune` (or the matching box in the site). A table created by hand in SchemAthena
  is never deleted by `--prune`.
- If no table is visible for a schema (insufficient privileges, most often), it is skipped.

[Schema names](configuration.md#schema-names) and [ignored tables](configuration.md#ignored-tables) are set in the
administration.

## From CSV files

Without direct access to the database:

```powershell
schemathena sync-csv <folder> <SCHEMA1,SCHEMA2>
```

The folder contains one subfolder per schema, with `tables.csv`, `columns.csv`, `pk.csv`, `fk.csv` and `indexes.csv`
(UTF-8, comma separator, column names on the first line). The queries that produce these files, with the expected
columns, are in [RowSources.cs](../src/Schemathena.Oracle/RowSources.cs).
