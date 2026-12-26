# SchemAthena

[English](README.md) · **Français** · [Site web](https://schemathena.github.io/SchemAthena/fr/)

Dictionnaire de données et diagrammes de bases, en .NET 10, avec une base SQLite embarquée.

![Un diagramme dans SchemAthena](docs/images/diagramme.jpg)

- **Consulter** : recherche, fiches de tables, relations, export du dictionnaire.
- **Dessiner** : éditeur de diagrammes dans le navigateur, export SVG et PNG.
- **Suivre** : versions du modèle et des diagrammes, avec la liste des changements.
- **Synchroniser** : lecture du catalogue Oracle, sans jamais y écrire.
- **Intégrer** : exécutable autonome, conteneur Docker ou bibliothèque pour ASP.NET Core.

## Installer

Téléchargez l'exécutable pour Windows ou Linux sur la
[page des versions](https://github.com/SchemAthena/SchemAthena/releases), lancez-le et ouvrez <https://localhost:5443>.
Docker et les autres possibilités sont décrits dans [Installation](docs/fr/installation.md).

## Démarrer depuis les sources

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download) ou plus récent. Chargez le modèle de démonstration,
puis lancez le site :

```powershell
dotnet run --project src/Schemathena.App -- import samples/demo-model --data ./data
```
```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data
```

Le site est sur <https://localhost:5443>. Pour partir de zéro, sautez l'import et créez vos tables dans
**Administration**.

### Avec Docker

```powershell
docker compose up -d --build
```

Le site est sur <https://localhost:8020>, accessible depuis votre machine seulement. Le modèle se charge dans
**Administration → Import / export**.

### Exécutable autonome

```powershell
dotnet publish src/Schemathena.App -c Release -r win-x64 --self-contained -o publish
```

Rien à installer sur le poste cible : lancez `publish\schemathena.exe`. La base est créée dans `publish\data`.

## Avant d'exposer le site

SchemAthena n'a pas de comptes utilisateurs. La consultation est ouverte à quiconque atteint le site, et seule la
machine hôte peut modifier par défaut. Derrière un relais ou sur un réseau, lisez
[Droits de modification](docs/fr/configuration.md#droits-de-modification).

## Ligne de commande

| Commande | Effet |
|---|---|
| `schemathena [serve]` | lance le site |
| `schemathena import <dossier\|zip> [--replace]` | charge un modèle |
| `schemathena export <dossier\|fichier.zip>` | écrit le modèle (sauvegarde, git) |
| `schemathena version [--comment …] [--version …] [--dry-run] [--force]` | fige une version du modèle |
| `schemathena sync <utilisateur> <hote:port/service> <SCHEMAS> [--connector <type>] [--dry-run] [--prune]` | synchronise depuis une base (Oracle) |
| `schemathena sync-csv <dossier> <SCHEMAS> [--dry-run] [--prune]` | synchronise depuis des CSV |
| `schemathena normalize-schemas` | applique les noms de schéma aux tables présentes |

Options communes : `--data <dossier>`, `--db <connexion>`, `--provider <nom>`, `--lang <fr|en>`.
Depuis les sources, remplacez `schemathena` par `dotnet run --project src/Schemathena.App --`.

## Documentation

- [Installation](docs/fr/installation.md) et mise à jour
- [Utilisation](docs/fr/utilisation.md) : tables, diagrammes, versions, raccourcis
- [Configuration](docs/fr/configuration.md) : réglages, droits, conventions de nommage, autres bases
- [Intégration](docs/fr/integration.md) dans une application ASP.NET Core
- [Synchro Oracle](docs/fr/synchro-oracle.md)
- [Format d'échange](docs/fr/format-modele.md)
- [Dépannage](docs/fr/depannage.md)

L'interface est en français ou en anglais, au choix du visiteur (bouton dans l'en-tête) : voir [Langue](docs/fr/configuration.md#langue).

## Organisation du code

| Dossier | Contenu |
|---|---|
| `src/Schemathena.Core` | modèle, comparaison, versions, export |
| `src/Schemathena.Data` | base embarquée et fournisseurs de bases |
| `src/Schemathena.Oracle` | lecture du catalogue Oracle et fusion |
| `src/Schemathena.Web` | bibliothèque intégrable : pages, éditeur, administration |
| `src/Schemathena.App` | exécutable `schemathena` |
| `samples` | modèle de démonstration |
| `tests` | tests automatisés |

## Contribuer

Voir [CONTRIBUTING.fr.md](CONTRIBUTING.fr.md). Pour une faille de sécurité, suivez [SECURITY.fr.md](SECURITY.fr.md).

## Licence

[MIT](LICENSE). Les composants tiers, dont le pilote Oracle, ont leurs propres licences :
[THIRD-PARTY-NOTICES.fr.md](THIRD-PARTY-NOTICES.fr.md).
