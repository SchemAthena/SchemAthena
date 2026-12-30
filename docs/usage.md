# Usage

**English** · [Français](fr/utilisation.md)

## Browse tables

A table page shows its columns, indexes, references, the graph of its relations, its diagrams and its history. Technical
columns are hidden at first; the **System** button shows them.

- The **search** box at the top of the page covers tables, columns and diagrams.
- **Export** downloads the data dictionary as Excel or CSV.
- The **Graph** tab puts what the table references on the left and what references it on the right, over one to three
  levels. Clicking a table opens its graph.

The language and the theme (light, dark or automatic) are chosen at the top right.

## Read a diagram

| Gesture or sign | Effect or meaning |
|---|---|
| mouse wheel | zoom |
| drag the background | pan |
| double-click a table | open its page |
| click an item marked ↗ | open the linked diagram or web page |
| hover a column or a link | isolate the relation |
| tables in blue | referenced by the selected table |
| tables in orange | reference the selected table |
| green header | reference table, according to your [conventions](configuration.md#naming-conventions) |
| `NN` | mandatory column |

**SVG** and **PNG** download the image.

## Draw a diagram

You need the [right to edit](configuration.md#editing-rights). Create a diagram with **+** in the list, then add tables
with **+ Tables**. **+ Related** adds those linked to the selection.

| Shortcut | Action |
|---|---|
| `V` | select, move |
| `L` | create a link: source, then target |
| `G` | draw a group, which carries its content when moved |
| `R`, `E`, `N`, `T` | rectangle, ellipse, note, text |
| `D`, `U` | link to another diagram, link to a web page |
| `B`, `P`, `K` | database or external system, actor, colour legend |
| `A` | add tables |
| `Del` | remove the selection from the diagram (the table stays in the model) |
| `Ctrl+Z`, `Ctrl+Y` | undo, redo |
| `Ctrl+S` | save |

In the editor, a link to a diagram or a web page opens with a double-click.

## Edit tables

**Administration → Tables** lets you create, edit or delete a table. A table created by hand is marked "manual": the
sync does not delete it. Renaming a table updates the foreign keys and the diagrams.

## Track versions

- **Diagram version**, with the editor's **Versions** button: a copy of the drawing that can be restored.
- **Model version**, in **Administration → Versions**: the state of all tables and all diagrams.

The **History** page shows what changed in each model version and, first, the unversioned changes. Deleting the latest
version puts its changes back among them.

A version is numbered `YY.WW.N` (year, week, rank within the week), unless you choose a number or another format.

## Back up

**Administration → Import / export** downloads the whole model as a zip archive, which can be imported again.
See [Exchange format](exchange-format.md).

## Command line

| Command | Effect |
|---|---|
| `schemathena [serve]` | starts the site |
| `schemathena import <folder\|zip> [--replace]` | loads a model |
| `schemathena export <folder\|file.zip>` | writes the model (backup, git) |
| `schemathena version [--comment …] [--version …] [--dry-run] [--force]` | creates a model version |
| `schemathena sync <user> <host:port/service> <SCHEMAS> [--connector <type>] [--dry-run] [--prune]` | [syncs from Oracle](oracle-sync.md) |
| `schemathena sync-csv <folder> <SCHEMAS> [--dry-run] [--prune]` | [syncs from CSV files](oracle-sync.md#from-csv-files) |
| `schemathena normalize-schemas` | applies [schema names](configuration.md#schema-names) to the tables already present |

Common options: `--data <folder>`, `--db <connection>`, `--provider <name>`, `--lang <fr|en>`.
From source, replace `schemathena` with `dotnet run --project src/Schemathena.App --`.
