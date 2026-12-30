# Oracle sync

**English** · [Français](fr/synchro-oracle.md)

The sync reads the Oracle catalog (`ALL_*` views) and updates the model. It never writes to Oracle and does not need an
Oracle client.

## From the site

1. In **Administration → Sync**, add the database with **+ New database**: address (`host:port/service`), account, password
   and schemas. **Test the connection** checks them.
2. Click ▶ on its row: the changes are shown, nothing is written.
3. Click **Apply to the model**.

The tab is only available from the host machine by default. This right, saved passwords and scheduled sync are described in
[Sync from the site](configuration.md#sync-from-the-site).

## From the command line

```powershell
schemathena sync <user> <host:port/service> <SCHEMA1,SCHEMA2> --dry-run
```

The password is asked on screen, or read from the `ORACLE_PASSWORD` variable. It is not stored.

| Option | Effect |
|---|---|
| `--dry-run` | dry run: nothing is written to the model |
| `--prune` | deletes from the model the tables missing from the database |
| `--connector <type>` | database type, `oracle` by default |

Each run writes a Markdown report in the `reports` folder of the current directory.

## What is taken over

- **The database is authoritative** for the structure: columns, types, mandatory flag, keys, indexes.
- **The model is kept** for labels, entered comments and default values. An Oracle comment only fills an empty comment.
- A table missing from the database is reported, and deleted only with `--prune` or the matching box in the site. A table
  created by hand is never deleted.
- If no table is visible for a schema (insufficient privileges, most often), it is skipped.

[Schema names](configuration.md#schema-names) and [ignored tables](configuration.md#ignored-tables) are set in the
administration.

## From CSV files

Without direct access to the database:

```powershell
schemathena sync-csv <folder> <SCHEMA1,SCHEMA2>
```

The folder contains one subfolder per schema, with `tables.csv`, `columns.csv`, `pk.csv`, `fk.csv` and `indexes.csv`
(UTF-8, comma separator, column names on the first line). The queries that produce these files are in
[OracleRows.cs](../src/Schemathena.Oracle/OracleRows.cs).
