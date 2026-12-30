# Installation

**English** · [Français](fr/installation.md)

## Executable (Windows, Linux)

1. Download the archive for your system from the
   [releases page](https://github.com/SchemAthena/SchemAthena/releases). .NET is included.
2. Extract it into a folder you can write to.
3. Run `schemathena.exe` (Windows) or `./schemathena` (Linux). Add `--lang en` to start in English.
4. Open <http://localhost:5080>.

The database is created in the `data` subfolder. The executable is not signed: Windows may show a warning the first
time it runs. `SHA256SUMS.txt`, attached to each release, lets you check the download.

To change the port or the data folder:

```powershell
.\schemathena.exe serve --urls http://localhost:8090 --data D:\schemathena
```

## Docker

With the published image:

```powershell
docker run -d --name schemathena -p 127.0.0.1:8020:8080 -e Schemathena__Editing=Everyone -e Schemathena__Language=en -v schemathena-data:/data ghcr.io/schemathena/schemathena:latest
```

Or from a copy of the repository:

```powershell
docker compose up -d --build
```

The site is at <http://localhost:8020>. Seen from the container, no request is local: these commands therefore let
everyone edit, but only publish the port on your machine. Before exposing it to the network, read
[Editing rights](configuration.md#editing-rights).

## From source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) or later. This is also the way to go on macOS.

```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data --lang en
```

The site is at <https://localhost:5443>, with the [.NET development certificate](configuration.md#https).

## Load a first model

- Import the [demo model](../samples/demo-model): `schemathena import samples/demo-model`.
- [Read an Oracle database](oracle-sync.md).
- Create the tables by hand in **Administration → Tables**.

## Update

1. Back up the model: **Administration → Import / export → Export the database**.
2. Stop SchemAthena.
3. Replace the program files, keeping the `data` folder and your `appsettings.json` settings.
   With Docker, pull the new image and recreate the container: the data lives in the volume.
4. Read the [changelog](../CHANGELOG.md), then start again.
