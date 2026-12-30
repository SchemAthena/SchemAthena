# SchemAthena

[English](README.md) · **Français** · [Site web](https://schemathena.github.io/SchemAthena/fr/)

Dictionnaire de données et diagrammes de bases, en .NET 10, avec une base SQLite embarquée. L'interface est en français et
en anglais.

![Un diagramme dans SchemAthena](docs/images/diagramme.jpg)

- **Consulter** : recherche, fiches de tables, relations, export du dictionnaire.
- **Dessiner** : éditeur de diagrammes dans le navigateur, export SVG et PNG.
- **Suivre** : versions du modèle et des diagrammes, avec la liste des changements.
- **Synchroniser** : lecture du catalogue Oracle, sans jamais y écrire.
- **Intégrer** : exécutable autonome, conteneur Docker ou bibliothèque pour ASP.NET Core.

## Installer

Téléchargez l'exécutable pour Windows ou Linux sur la
[page des versions](https://github.com/SchemAthena/SchemAthena/releases), lancez-le et ouvrez <http://localhost:5080>.

Pour Docker, les sources ou la mise à jour, voir [Installation](docs/fr/installation.md).

> SchemAthena n'a pas de comptes utilisateurs : quiconque atteint le site peut le consulter. Par défaut, seule la machine
> hôte peut modifier. Avant de l'ouvrir à un réseau, lisez
> [Droits de modification](docs/fr/configuration.md#droits-de-modification).

## Documentation

- [Installation](docs/fr/installation.md) et mise à jour
- [Utilisation](docs/fr/utilisation.md) : tables, diagrammes, versions, ligne de commande
- [Configuration](docs/fr/configuration.md) : réglages, HTTPS, droits, conventions de nommage
- [Synchro Oracle](docs/fr/synchro-oracle.md)
- [Intégration](docs/fr/integration.md) dans une application ASP.NET Core
- [Format d'échange](docs/fr/format-modele.md)
- [Dépannage](docs/fr/depannage.md)

## Contribuer

Voir [CONTRIBUTING.fr.md](CONTRIBUTING.fr.md). Pour une faille de sécurité, suivez [SECURITY.fr.md](SECURITY.fr.md).

## Licence

[MIT](LICENSE). Les composants tiers, dont le pilote Oracle, ont leurs propres licences :
[THIRD-PARTY-NOTICES.fr.md](THIRD-PARTY-NOTICES.fr.md).
