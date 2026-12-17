# Journal des modifications

Les numéros suivent le [versionnage sémantique](https://semver.org/lang/fr/).

## À venir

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
