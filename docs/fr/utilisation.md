# Utilisation

[English](../usage.md) · **Français**

## Consulter les tables

**Tables** liste les tables par schéma. La fiche d'une table montre ses colonnes, ses index, ses références, un graphe de
ses relations, les diagrammes où elle figure et son historique. Les colonnes techniques sont masquées au départ ; le bouton
**Système** les affiche.

La recherche, en haut de page, porte sur les tables, les colonnes et les diagrammes.

**Exporter** télécharge le dictionnaire en Excel (feuilles Tables et Colonnes) ou en CSV.

## Suivre les dépendances d'une table

L'onglet **Graphe** d'une table place à gauche ce qu'elle référence et à droite ce qui la référence. On choisit le sens,
le nombre de niveaux (1 à 3) et le nombre de tables par niveau ; **Clés** affiche les colonnes de jointure. Un clic sur une
table ouvre son graphe, et le bouton « précédent » du navigateur revient à la table d'avant. **SVG** et **PNG**
téléchargent l'image.

## Choisir le thème

Le bouton illustré, en haut à droite, propose **Clair**, **Sombre** ou **Auto** (réglage du système). Le choix est mémorisé
dans le navigateur.

## Changer de langue

Le menu à côté du thème affiche la langue en cours. Choisissez **English** ou **Français** : la même page se rouvre dans
cette langue.
Le choix est mémorisé dans un cookie. La langue par défaut se règle dans la [configuration](configuration.md#langue).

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

Les boutons de la barre règlent les colonnes affichées, la taille du texte et les libellés. **SVG** et **PNG** téléchargent
l'image.

## Dessiner un diagramme

Il faut avoir le [droit de modifier](configuration.md#droits-de-modification). Créez un diagramme avec **+** dans la liste,
puis ajoutez des tables avec **+ Tables**. **+ Liées** ajoute celles qui sont reliées à la sélection.

| Raccourci | Action |
|---|---|
| `V` | sélectionner, déplacer |
| `L` | créer un lien : origine, puis destination |
| `G` | dessiner un groupe, qui emporte son contenu quand on le déplace ; glisser un élément du groupe ne déplace que lui |
| `R`, `E`, `N`, `T` | rectangle, ellipse, note, texte |
| `D`, `U` | lien vers un autre diagramme, lien vers une page web |
| `B`, `P`, `K` | base de données ou système externe, acteur, légende des couleurs |
| `A` | ajouter des tables |
| `Suppr` | retirer la sélection du diagramme |
| `Ctrl+Z`, `Ctrl+Y` | annuler, rétablir |
| `Ctrl+S` | enregistrer |

Un lien vers un diagramme ou une page web (`http` ou `https`) s'ouvre d'un clic en consultation, d'un double-clic dans
l'éditeur. Renommer un diagramme met à jour les liens vers lui. Après une suppression, les liens restent et affichent
« Diagramme introuvable ».

Retirer une table d'un diagramme ne la supprime pas du modèle.

## Suivre les versions

Il existe deux sortes de versions :

- **Versions d'un diagramme**, avec le bouton **Versions** de l'éditeur : une copie du dessin, que l'on peut reprendre.
- **Versions du modèle**, dans **Administration → Versions** : un état de toutes les tables et de tous les diagrammes.
  La page **Historique** montre ce qui a changé à chaque version et, en premier, les modifications non versionnées.
  Supprimer la dernière version remet ses changements parmi elles, sans toucher aux versions précédentes.

Sans numéro choisi, une version du modèle est numérotée `AA.SS.N` : année, semaine, rang dans la semaine.

## Modifier les tables

**Administration → Tables** permet de créer, modifier ou supprimer une table. Une table créée à la main porte la mention
« manuelle » : la synchro ne la supprime pas. Renommer une table met à jour les clés étrangères et les diagrammes.

## Sauvegarder

**Administration → Import / export** télécharge tout le modèle dans une archive zip, qui peut être réimportée.
Voir [Format d'échange](format-modele.md).
