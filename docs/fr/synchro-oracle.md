# Synchro Oracle

[English](../oracle-sync.md) · **Français**

La synchro lit le catalogue Oracle (vues `ALL_*`) et met le modèle à jour. Elle n'écrit jamais dans Oracle, et
n'a pas besoin de client Oracle.

## Depuis le site

1. Dans **Administration → Synchro**, ajoutez la base avec **+ Nouvelle base** : adresse (`hote:port/service`), compte, mot
   de passe et schémas. **Tester la connexion** les vérifie.
2. Cliquez sur ▶ sur sa ligne : les changements s'affichent, sans rien écrire.
3. Cliquez sur **Appliquer au modèle**.

Par défaut, l'onglet n'est disponible que depuis la machine hôte. Ce droit, l'enregistrement des mots de passe et la synchro
planifiée sont décrits dans [Synchro depuis le site](configuration.md#synchro-depuis-le-site).

## En ligne de commande

```powershell
schemathena sync <utilisateur> <hote:port/service> <SCHEMA1,SCHEMA2> --dry-run
```

Le mot de passe est demandé à l'écran, ou lu dans la variable `ORACLE_PASSWORD`. Il n'est pas enregistré.

| Option | Effet |
|---|---|
| `--dry-run` | simulation : rien n'est écrit dans le modèle |
| `--prune` | supprime du modèle les tables absentes de la base |
| `--connector <type>` | type de base, `oracle` par défaut |

Chaque exécution écrit un rapport Markdown dans le dossier `reports` du répertoire courant.

## Ce qui est repris

- **La base fait foi** pour la structure : colonnes, types, caractère obligatoire, clés, index.
- **Le modèle est conservé** pour les libellés, les commentaires saisis et les valeurs par défaut. Un commentaire
  Oracle ne remplit qu'un commentaire vide.
- Une table absente de la base est signalée, et supprimée seulement avec `--prune` ou la case équivalente du site. Une table
  créée à la main n'est jamais supprimée.
- Si aucune table n'est visible pour un schéma (droits insuffisants, le plus souvent), il est ignoré.

Les [noms de schéma](configuration.md#noms-de-schéma) et les [tables ignorées](configuration.md#tables-ignorées)
se règlent dans l'administration.

## Depuis des fichiers CSV

Sans accès direct à la base :

```powershell
schemathena sync-csv <dossier> <SCHEMA1,SCHEMA2>
```

Le dossier contient un sous-dossier par schéma, avec `tables.csv`, `columns.csv`, `pk.csv`, `fk.csv` et
`indexes.csv` (UTF-8, séparateur virgule, noms de colonnes en première ligne). Les requêtes qui produisent ces
fichiers sont dans [OracleRows.cs](../../src/Schemathena.Oracle/OracleRows.cs).
