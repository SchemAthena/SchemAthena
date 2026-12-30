# SchemAthena

**English** · [Français](README.fr.md) · [Website](https://schemathena.github.io/SchemAthena/)

A data dictionary and database diagram tool, built with .NET 10 and an embedded SQLite database. The interface is in
English and French.

![A SchemAthena diagram](docs/images/diagramme.jpg)

- **Browse**: search, table pages, relations, data dictionary export.
- **Draw**: diagram editor in the browser, SVG and PNG export.
- **Track**: model and diagram versions, with the list of changes.
- **Sync**: reads the Oracle catalog, never writes to it.
- **Embed**: standalone executable, Docker container or library for ASP.NET Core.

## Install

Download the Windows or Linux executable from the [releases page](https://github.com/SchemAthena/SchemAthena/releases),
run it and open <http://localhost:5080>. Add `--lang en` to start in English.

For Docker, the sources or updates, see [Installation](docs/installation.md).

> SchemAthena has no user accounts: anyone who reaches the site can browse it. By default, only the host machine can edit.
> Before opening it to a network, read [Editing rights](docs/configuration.md#editing-rights).

## Documentation

- [Installation](docs/installation.md) and updates
- [Usage](docs/usage.md): tables, diagrams, versions, command line
- [Configuration](docs/configuration.md): settings, HTTPS, rights, naming conventions
- [Oracle sync](docs/oracle-sync.md)
- [Integration](docs/integration.md) in an ASP.NET Core application
- [Exchange format](docs/exchange-format.md)
- [Troubleshooting](docs/troubleshooting.md)

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). For a security issue, follow [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE). Third-party components, including the Oracle driver, have their own licenses:
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
