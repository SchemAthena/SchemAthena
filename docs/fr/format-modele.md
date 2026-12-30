# Format d'échange

[English](../exchange-format.md) · **Français**

`export` et `import` utilisent un dossier (ou une archive zip) de fichiers JSON lisibles, faciles à versionner avec git.
[samples/demo-model](../../samples/demo-model) en est un exemple.

| Fichier | Contenu |
|---|---|
| `tables/SCHEMA/TABLE.json` | une table : colonnes, clés, index, libellés |
| `diagrams/CODE.json` | un diagramme : positions, liens, formes |
| `diagram-versions/CODE/VERSION.json` | une version d'un diagramme |
| `versions/VERSION.json` | une version du modèle et ses changements |
| `ignore/SCHEMA.txt` | motifs des tables ignorées par la synchro |
| `schema-names.json` | [noms de schéma](configuration.md#noms-de-schéma) |
| `conventions.json` | [conventions de nommage](configuration.md#conventions-de-nommage) |
| `version-format.json` | format des numéros de version |
| `CHANGELOG.md` | historique lisible, écrit par l'export et ignoré à l'import |

Une table, réduite à l'essentiel :

```json
{
  "schema": "VENTES",
  "code": "PAYS",
  "label": "Pays",
  "columns": [
    { "code": "CODE_PAYS", "type": "CHAR(2)", "mandatory": true, "label": "Code ISO" }
  ],
  "pk": ["CODE_PAYS"],
  "foreignKeys": []
}
```

## Import et export

Depuis **Administration → Import / export**, ou en [ligne de commande](utilisation.md#ligne-de-commande).

L'import complète la base et écrase les éléments de même nom. Avec `--replace`, tout ce qui n'est pas dans la source
est supprimé. Si un fichier est illisible, rien n'est importé.

L'export vers un dossier ne supprime pas les fichiers déjà présents : videz-le d'abord pour que les suppressions
apparaissent dans git.
