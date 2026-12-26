# Installation

[English](../installation.md) · **Français**

## Exécutable (Windows, Linux)

1. Téléchargez l'archive de votre système sur la
   [page des versions](https://github.com/SchemAthena/SchemAthena/releases). .NET est inclus.
2. Décompressez-la dans un dossier où vous avez le droit d'écrire.
3. Lancez `schemathena.exe` (Windows) ou `./schemathena` (Linux).
4. Ouvrez <https://localhost:5443>. Le navigateur signale le certificat la première fois : voir [HTTPS](configuration.md#https).

La base est créée dans le sous-dossier `data`. L'exécutable n'est pas signé : Windows peut afficher un avertissement au
premier lancement. `SHA256SUMS.txt`, joint à chaque version, permet de vérifier le téléchargement.

Pour changer de port ou de dossier de données :

```powershell
.\schemathena.exe serve --urls https://localhost:8090 --data D:\schemathena
```

## Docker

Depuis une copie du dépôt, le plus simple est :

```powershell
docker compose up -d --build
```

Le site est sur <https://localhost:8020>. Vu du conteneur, aucune requête n'est locale : `docker-compose.yml` ouvre donc la
modification à tous (`Editing: Everyone`), mais ne publie le port que sur votre machine. Pour l'exposer au réseau, lisez
d'abord [Droits de modification](configuration.md#droits-de-modification).

Sans les sources, avec l'image publiée à chaque version :

```powershell
docker run -d --name schemathena -p 127.0.0.1:8020:8443 -e Schemathena__Editing=Everyone -v schemathena-data:/data ghcr.io/schemathena/schemathena:latest
```

## Depuis les sources

Il faut le SDK .NET 10 ou plus récent. C'est aussi la voie à suivre sur macOS.

```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data
```

## Charger un premier modèle

Trois possibilités :

- importer le [modèle de démonstration](../../samples/demo-model) : `schemathena import samples/demo-model` ;
- [lire une base Oracle](synchro-oracle.md) ;
- créer les tables à la main dans **Administration → Tables**.

## Mettre à jour

1. Sauvegardez le modèle : **Administration → Import / export → Exporter la base**.
2. Arrêtez SchemAthena.
3. Remplacez les fichiers du programme, en conservant le dossier `data` et vos réglages de `appsettings.json`.
   Depuis la 2.3 ou plus ancienne, remplacez l'adresse `http` de `Urls` par `https://localhost:5443`.
   Avec Docker, récupérez la nouvelle image et recréez le conteneur : les données sont dans le volume.
   Le port du conteneur est désormais 8443 (`-p 127.0.0.1:8020:8443`), au lieu de 8080.
4. Relancez, puis consultez le [journal des modifications](../../CHANGELOG.fr.md).
