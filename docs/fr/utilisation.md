# Utilisation

[English](../usage.md) · **Français**

## Consulter les tables

La fiche d'une table montre ses colonnes, ses index, ses références, le graphe de ses relations, ses diagrammes et son
historique. Les colonnes techniques sont masquées au départ ; le bouton **Système** les affiche.

- La **recherche**, en haut de page, porte sur les tables, les colonnes et les diagrammes.
- **Exporter** télécharge le dictionnaire en Excel ou en CSV.
- L'onglet **Graphe** place à gauche ce que la table référence, à droite ce qui la référence, sur un à trois niveaux.
  Un clic sur une table ouvre son graphe.

La langue et le thème (clair, sombre ou automatique) se choisissent en haut à droite.

## Lire un diagramme

| Geste ou signe | Effet ou sens |
|---|---|
| molette | zoom |
| glisser le fond | déplacer la vue |
| double-clic sur une table | ouvrir sa fiche |
| clic sur un élément marqué ↗ | ouvrir le diagramme ou la page web liés |
| survol d'une colonne ou d'un lien | isoler la relation |
| tables en bleu | référencées par la table sélectionnée |
| tables en orange | référencent la table sélectionnée |
| en-tête vert | table de référence, selon vos [conventions](configuration.md#conventions-de-nommage) |
| `NN` | colonne obligatoire |

**SVG** et **PNG** téléchargent l'image.

## Dessiner un diagramme

Il faut avoir le [droit de modifier](configuration.md#droits-de-modification). Créez un diagramme avec **+** dans la liste,
puis ajoutez des tables avec **+ Tables**. **+ Liées** ajoute celles qui sont reliées à la sélection.

| Raccourci | Action |
|---|---|
| `V` | sélectionner, déplacer |
| `L` | créer un lien : origine, puis destination |
| `G` | dessiner un groupe, qui emporte son contenu quand on le déplace |
| `R`, `E`, `N`, `T` | rectangle, ellipse, note, texte |
| `D`, `U` | lien vers un autre diagramme, lien vers une page web |
| `B`, `P`, `K` | base de données ou système externe, acteur, légende des couleurs |
| `A` | ajouter des tables |
| `Suppr` | retirer la sélection du diagramme (la table reste dans le modèle) |
| `Ctrl+Z`, `Ctrl+Y` | annuler, rétablir |
| `Ctrl+S` | enregistrer |

Dans l'éditeur, un lien vers un diagramme ou une page web s'ouvre d'un double-clic.

## Modifier les tables

**Administration → Tables** permet de créer, modifier ou supprimer une table. Une table créée à la main porte la mention
« manuelle » : la synchro ne la supprime pas. Renommer une table met à jour les clés étrangères et les diagrammes.

## Suivre les versions

- **Version d'un diagramme**, avec le bouton **Versions** de l'éditeur : une copie du dessin, que l'on peut reprendre.
- **Version du modèle**, dans **Administration → Versions** : l'état de toutes les tables et de tous les diagrammes.

La page **Historique** montre ce qui a changé à chaque version du modèle et, en premier, les modifications non versionnées.
Supprimer la dernière version remet ses changements parmi elles.

Une version est numérotée `AA.SS.N` (année, semaine, rang dans la semaine), sauf si vous choisissez un numéro ou un autre
format.

## Sauvegarder

**Administration → Import / export** télécharge tout le modèle dans une archive zip, qui peut être réimportée.
Voir [Format d'échange](format-modele.md).

## Ligne de commande

| Commande | Effet |
|---|---|
| `schemathena [serve]` | lance le site |
| `schemathena import <dossier\|zip> [--replace]` | charge un modèle |
| `schemathena export <dossier\|fichier.zip>` | écrit le modèle (sauvegarde, git) |
| `schemathena version [--comment …] [--version …] [--dry-run] [--force]` | crée une version du modèle |
| `schemathena sync <utilisateur> <hote:port/service> <SCHEMAS> [--connector <type>] [--dry-run] [--prune]` | [synchronise depuis Oracle](synchro-oracle.md) |
| `schemathena sync-csv <dossier> <SCHEMAS> [--dry-run] [--prune]` | [synchronise depuis des CSV](synchro-oracle.md#depuis-des-fichiers-csv) |
| `schemathena normalize-schemas` | applique les [noms de schéma](configuration.md#noms-de-schéma) aux tables présentes |

Options communes : `--data <dossier>`, `--db <connexion>`, `--provider <nom>`, `--lang <fr|en>`.
Depuis les sources, remplacez `schemathena` par `dotnet run --project src/Schemathena.App --`.
