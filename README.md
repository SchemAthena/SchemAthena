# StructuraDB

**Français** · [English](README.en.md)

Dictionnaire de données et diagrammes de bases : consultez les tables, dessinez les diagrammes, suivez les versions
du modèle et synchronisez-le depuis Oracle. Le tout en .NET 10, avec une base SQLite embarquée.

![Un diagramme dans StructuraDB](docs/images/diagramme.jpg)

- **Consulter** : recherche, fiches de tables, relations, export du dictionnaire.
- **Dessiner** : éditeur de diagrammes dans le navigateur, export SVG et PNG.
- **Suivre** : versions du modèle et des diagrammes, avec la liste des changements.
- **Synchroniser** : lecture du catalogue Oracle, sans jamais y écrire.
- **Intégrer** : exécutable autonome, conteneur Docker ou bibliothèque pour ASP.NET Core.

## Installer

Téléchargez l'exécutable pour Windows ou Linux sur la
[page des versions](https://github.com/mikuznewycz/StructuraDB/releases), lancez-le et ouvrez <http://localhost:5080>.
Docker et les autres possibilités sont décrits dans [Installation](docs/installation.md).

## Démarrer depuis les sources

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download) ou plus récent. Chargez le modèle de démonstration,
puis lancez le site :

```powershell
dotnet run --project src/StructuraDB.App -- import samples/demo-model --data ./data
```
```powershell
dotnet run --project src/StructuraDB.App -- serve --data ./data
```

Le site est sur <http://localhost:5080>. Pour partir de zéro, sautez l'import et créez vos tables dans
**Administration**.

### Avec Docker

```powershell
docker compose up -d --build
```

Le site est sur <http://localhost:8020>, accessible depuis votre machine seulement. Le modèle se charge dans
**Administration → Import / export**.

### Exécutable autonome

```powershell
dotnet publish src/StructuraDB.App -c Release -r win-x64 --self-contained -o publish
```

Rien à installer sur le poste cible : lancez `publish\structura.exe`. La base est créée dans `publish\data`.

## Avant d'exposer le site

StructuraDB n'a pas de comptes utilisateurs. La consultation est ouverte à quiconque atteint le site, et seule la
machine hôte peut modifier par défaut. Derrière un relais ou sur un réseau, lisez
[Droits de modification](docs/configuration.md#droits-de-modification).

## Ligne de commande

| Commande | Effet |
|---|---|
| `structura [serve]` | lance le site |
| `structura import <dossier\|zip> [--replace]` | charge un modèle |
| `structura export <dossier\|fichier.zip>` | écrit le modèle (sauvegarde, git) |
| `structura version [--comment …] [--version …] [--dry-run] [--force]` | fige une version du modèle |
| `structura sync <utilisateur> <hote:port/service> <SCHEMAS> [--dry-run] [--prune]` | synchronise depuis Oracle |
| `structura sync-csv <dossier> <SCHEMAS> [--dry-run] [--prune]` | synchronise depuis des CSV |
| `structura normalize-schemas` | applique les noms de schéma aux tables présentes |

Options communes : `--data <dossier>`, `--db <connexion>`, `--provider <nom>`.
Depuis les sources, remplacez `structura` par `dotnet run --project src/StructuraDB.App --`.

## Documentation

- [Installation](docs/installation.md) et mise à jour
- [Utilisation](docs/utilisation.md) : tables, diagrammes, versions, raccourcis
- [Configuration](docs/configuration.md) : réglages, droits, conventions de nommage, autres bases
- [Intégration](docs/integration.md) dans une application ASP.NET Core
- [Synchro Oracle](docs/synchro-oracle.md)
- [Format d'échange](docs/format-modele.md)
- [Dépannage](docs/depannage.md)

## Organisation du code

| Dossier | Contenu |
|---|---|
| `src/StructuraDB.Core` | modèle, comparaison, versions, export |
| `src/StructuraDB.Data` | base embarquée et fournisseurs de bases |
| `src/StructuraDB.Oracle` | lecture du catalogue Oracle et fusion |
| `src/StructuraDB` | bibliothèque intégrable : pages, éditeur, administration |
| `src/StructuraDB.App` | exécutable `structura` |
| `samples` | modèle de démonstration |
| `tests` | tests automatisés |

## Contribuer

Voir [CONTRIBUTING.md](CONTRIBUTING.md). Pour une faille de sécurité, suivez [SECURITY.md](SECURITY.md).

## Licence

[MIT](LICENSE). Les composants tiers, dont le pilote Oracle, ont leurs propres licences :
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
