# Exchange format

[Français](../format-modele.md) · **English**

`export` and `import` use a folder (or a zip archive) of readable JSON files, easy to version with git.
[samples/demo-model](../../samples/demo-model) is an example.

| File | Content |
|---|---|
| `tables/SCHEMA/TABLE.json` | a table: columns, keys, indexes, labels |
| `diagrams/CODE.json` | a diagram: positions, links, shapes |
| `diagram-versions/CODE/VERSION.json` | a version of a diagram |
| `versions/VERSION.json` | a model version and its changes |
| `ignore/SCHEMA.txt` | patterns of the tables ignored by the sync |
| `schema-names.json` | [schema names](configuration.md#schema-names) |
| `conventions.json` | [naming conventions](configuration.md#naming-conventions) |
| `CHANGELOG.md` | readable history, written by the export and ignored by the import |

A table, stripped to the essentials:

```json
{
  "schema": "SALES",
  "code": "COUNTRY",
  "label": "Country",
  "columns": [
    { "code": "COUNTRY_CODE", "type": "CHAR(2)", "mandatory": true, "label": "ISO code" }
  ],
  "pk": ["COUNTRY_CODE"],
  "foreignKeys": []
}
```

## Import

```powershell
schemathena import <folder|file.zip>
```

The import adds to the database and overwrites items with the same name. With `--replace`, everything not in the source
is deleted. If a file is unreadable, nothing is imported.

## Export

```powershell
schemathena export <folder|file.zip>
```

Exporting to a folder does not delete files already there: empty it first so that deletions show up in git.
`CHANGELOG.md` is written in the current language (`--lang`).
