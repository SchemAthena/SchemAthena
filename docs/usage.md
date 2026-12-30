# Usage

**English** · [Français](fr/utilisation.md)

## Browse tables

**Tables** lists tables by schema. A table page shows its columns, indexes, references, a graph of its relations, the
diagrams it appears in, and its history. Technical columns are hidden at first; the **System** button shows them.

The search box at the top of the page covers tables, columns and diagrams.

**Export** downloads the data dictionary as Excel (Tables and Columns sheets) or CSV.

## Follow a table's dependencies

The **Graph** tab of a table puts what it references on the left and what references it on the right. You choose the
direction, the number of levels (1 to 3) and the number of tables per level; **Keys** shows the join columns. Clicking a
table opens its graph, and the browser's back button returns to the previous table. **SVG** and **PNG** download the
image.

## Choose the theme

The illustrated button at the top right offers **Light**, **Dark** or **Auto** (system setting). The choice is
remembered in the browser.

## Change the language

The menu next to the theme shows the current language. Choose **English** or **Français**: the same page opens again in
that language. The choice is kept in a cookie. The default language is set in the [configuration](configuration.md#language).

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

The toolbar buttons set the columns shown, the text size and the labels. **SVG** and **PNG** download the image.

## Draw a diagram

You need the [right to edit](configuration.md#editing-rights). Create a diagram with **+** in the list, then add tables
with **+ Tables**. **+ Related** adds those linked to the selection.

| Shortcut | Action |
|---|---|
| `V` | select, move |
| `L` | create a link: source, then target |
| `G` | draw a group, which carries its content when moved; drag an item inside it to move that item alone |
| `R`, `E`, `N`, `T` | rectangle, ellipse, note, text |
| `D`, `U` | link to another diagram, link to a web page |
| `B`, `P`, `K` | database or external system, actor, colour legend |
| `A` | add tables |
| `Del` | remove the selection from the diagram |
| `Ctrl+Z`, `Ctrl+Y` | undo, redo |
| `Ctrl+S` | save |

A link to a diagram or a web page (`http` or `https`) opens with a click when viewing, and a double-click in the editor.
Renaming a diagram updates the links to it. After a deletion, the links stay and show "Diagram not found".

Removing a table from a diagram does not delete it from the model.

## Track versions

There are two kinds of versions:

- **Diagram versions**, with the editor's **Versions** button: a copy of the drawing that can be restored.
- **Model versions**, in **Administration → Versions**: a snapshot of all tables and all diagrams.
  The **History** page shows what changed in each version and, first, the unversioned changes.
  Deleting the latest version puts its changes back among them, without touching the previous versions.

Without a chosen number, a model version is numbered `YY.WW.N`: year, week, rank within the week.

## Edit tables

**Administration → Tables** lets you create, edit or delete a table. A table created by hand is marked "manual": the
sync does not delete it. Renaming a table updates the foreign keys and the diagrams.

## Back up

**Administration → Import / export** downloads the whole model as a zip archive, which can be imported again.
See [Exchange format](exchange-format.md).
