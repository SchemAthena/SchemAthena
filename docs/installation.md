# Installation

**English** · [Français](fr/installation.md)

## Executable (Windows, Linux)

1. Download the archive for your system from the
   [releases page](https://github.com/SchemAthena/SchemAthena/releases). .NET is included.
2. Extract it into a folder you can write to.
3. Run `schemathena.exe` (Windows) or `./schemathena` (Linux).
4. Open <http://localhost:5080>. To use HTTPS, give a certificate: see [HTTPS](configuration.md#https).

The database is created in the `data` subfolder. The executable is not signed: Windows may show a warning the first
time it runs. `SHA256SUMS.txt`, attached to each release, lets you check the download.

To change the port or the data folder:

```powershell
.\schemathena.exe serve --urls http://localhost:8090 --data D:\schemathena
```

To start in English: add `--lang en`, or set `Schemathena:Language` (see [Language](configuration.md#language)).

## Docker

From a copy of the repository, the simplest way is:

```powershell
docker compose up -d --build
```

The site is at <http://localhost:8020>. Seen from the container, no request is local: `docker-compose.yml` therefore
lets everyone edit (`Editing: Everyone`), but only publishes the port on your machine. Before exposing it to the network,
read [Editing rights](configuration.md#editing-rights).

Without the sources, with the image published for each release:

```powershell
docker run -d --name schemathena -p 127.0.0.1:8020:8080 -e Schemathena__Editing=Everyone -e Schemathena__Language=en -v schemathena-data:/data ghcr.io/schemathena/schemathena:latest
```

## From source

You need the .NET 10 SDK or later. This is also the way to go on macOS.

```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data
```

## Load a first model

Three options:

- import the [demo model](../samples/demo-model): `schemathena import samples/demo-model`;
- [read an Oracle database](oracle-sync.md);
- create the tables by hand in **Administration → Tables**.

## Update

1. Back up the model: **Administration → Import / export → Export the database**.
2. Stop SchemAthena.
3. Replace the program files, keeping the `data` folder and your `appsettings.json` settings.
   Coming from 3.0.0 without a certificate of your own, replace the `https` address in `Urls` with `http://localhost:5080`.
   With Docker, pull the new image and recreate the container: the data lives in the volume.
   The container port is 8080 (`-p 127.0.0.1:8020:8080`); it was 8443 in 3.0.0 only.
4. Start again, then read the [changelog](../CHANGELOG.md).
