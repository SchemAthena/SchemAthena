# Journal des modifications

[English](CHANGELOG.md) · **Français**

Les numéros suivent le [versionnage sémantique](https://semver.org/lang/fr/).

## À venir

- Administration : nouvel onglet **Synchro** pour lire les tables d'une base Oracle, avec un aperçu avant l'écriture.
  Réservé par défaut à la machine hôte (réglage `Schemathena:Sync`). D'autres types de base peuvent être ajoutés avec
  `ICatalogConnector`.
- Ligne de commande : `sync` utilise les mêmes connecteurs que le site, choisis avec `--connector` (`oracle` par défaut).
- Synchro : tous les schémas sont lus avant la moindre écriture ; si l'un échoue, le modèle reste intact.
- Bibliothèques : `Merger` et `SchemaReport` passent de `Schemathena.Oracle` à `Schemathena.Core`.
- En-tête : le bouton de langue devient un menu qui affiche la langue en cours.
- Documentation en anglais par défaut, version française dans `docs/fr`.

## 2.1.0

**Docker :** le volume `structuradb-data` devient `schemathena-data`. Avant la mise à jour, copiez vos données :
`docker run --rm -v structuradb-data:/from -v schemathena-data:/to alpine cp -a /from/. /to/`

- Interface en anglais ou en français : bouton **EN** / **FR** dans l'en-tête (choix gardé dans un cookie), langue par
  défaut avec le réglage `Schemathena:Language` ou l'option `--lang`. Les textes sont dans
  `src/Schemathena.Core/Resources/i18n/{fr,en}.json`.
- Ligne de commande, rapport de synchro, exports et historique dans la langue choisie.
- Documentation en anglais dans `docs/en`.
- En-tête : drapeau sur le bouton de langue, icônes soleil / lune / auto pour le thème.
- Historique : une ligne par table ajoutée, supprimée ou ignorée (`+`, `-`, `~`) et compteurs colorés dans le résumé.
- Modèle de démo : version 2 (table et colonne ajoutées, table et colonne supprimées).
- Historique : les écarts sont enregistrés sans langue et affichés dans la langue de la personne qui consulte.

## 2.0.0

**StructuraDB devient SchemAthena.** Sauvegardez votre modèle avant la mise à jour, puis suivez
[Depuis StructuraDB 1.0.0](https://github.com/mikuznewycz/SchemAthena/blob/main/docs/fr/installation.md#depuis-structuradb-100).

À changer à la main :

- Configuration : la section `StructuraDB` devient `Schemathena`. L'application refuse de démarrer avec l'ancienne.
- Commande : `structura` devient `schemathena`.
- Bibliothèque : le paquet `StructuraDB` devient `Schemathena.Web`, avec `AddSchemathena` et `MapSchemathena`.
- Image Docker : `ghcr.io/mikuznewycz/schemathena`. Gardez le nom de votre volume actuel.

La base existante est reprise au premier démarrage ; la version 1.0.0 ne peut plus la lire ensuite.

Nouveautés :

- Nouveau logo.
- Graphe des dépendances refait : niveaux successifs, choix du sens, zoom, déplacement, clés, export SVG et PNG.
- Choix du thème clair, sombre ou automatique dans l'en-tête.
- Modèle de démo : une version initiale vide et une version 1 avec ses tables.

## 1.0.0

Première version publique.

- Dictionnaire de données : tables, colonnes, index, références, recherche, export Excel et CSV.
- Diagrammes : consultation, éditeur dans le navigateur, versions, export SVG et PNG.
- Versions du modèle et historique des changements.
- Synchro depuis le catalogue Oracle, en lecture seule, ou depuis des fichiers CSV.
- Conventions de nommage, noms de schéma et tables ignorées réglables dans l'administration.
- Import et export du modèle en JSON, adaptés à git.
- Trois modes d'emploi : exécutable pour Windows et Linux, image Docker, bibliothèque pour ASP.NET Core.

Limites connues : l'interface est en français seulement, il n'y a pas de comptes utilisateurs et SQLite est la seule
base testée pour le stockage.
