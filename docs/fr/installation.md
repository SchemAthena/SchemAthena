# Installation

[English](../installation.md) · **Français**

## Exécutable (Windows, Linux)

1. Téléchargez l'archive de votre système sur la
   [page des versions](https://github.com/SchemAthena/SchemAthena/releases). .NET est inclus.
2. Décompressez-la dans un dossier où vous avez le droit d'écrire.
3. Lancez `schemathena.exe` (Windows) ou `./schemathena` (Linux).
4. Ouvrez <http://localhost:5080>.

La base est créée dans le sous-dossier `data`. L'exécutable n'est pas signé : Windows peut afficher un avertissement au
premier lancement. `SHA256SUMS.txt`, joint à chaque version, permet de vérifier le téléchargement.

Pour changer de port ou de dossier de données :

```powershell
.\schemathena.exe serve --urls http://localhost:8090 --data D:\schemathena
```

## Docker

Avec l'image publiée :

```powershell
docker run -d --name schemathena -p 127.0.0.1:8020:8080 -e Schemathena__Editing=Everyone -v schemathena-data:/data ghcr.io/schemathena/schemathena:latest
```

Ou depuis une copie du dépôt :

```powershell
docker compose up -d --build
```

Le site est sur <http://localhost:8020>. Vu du conteneur, aucune requête n'est locale : ces commandes ouvrent donc la
modification à tous, mais ne publient le port que sur votre machine. Avant de l'exposer au réseau, lisez
[Droits de modification](configuration.md#droits-de-modification).

## Depuis les sources

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download) ou plus récent. C'est aussi la voie à suivre sur macOS.

```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data
```

Le site est sur <https://localhost:5443>, avec le [certificat de développement de .NET](configuration.md#https).

## Charger un premier modèle

- Importer le [modèle de démonstration](../../samples/demo-model) : `schemathena import samples/demo-model`.
- [Lire une base Oracle](synchro-oracle.md).
- Créer les tables à la main dans **Administration → Tables**.

## Mettre à jour

1. Sauvegardez le modèle : **Administration → Import / export → Exporter la base**.
2. Arrêtez SchemAthena.
3. Remplacez les fichiers du programme, en conservant le dossier `data` et vos réglages de `appsettings.json`.
   Avec Docker, récupérez la nouvelle image et recréez le conteneur : les données sont dans le volume.
4. Lisez le [journal des modifications](../../CHANGELOG.fr.md), puis relancez.
