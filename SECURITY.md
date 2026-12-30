# Security

**English** · [Français](SECURITY.fr.md)

## Report a vulnerability

Do not open a public issue. Use **Security → Report a vulnerability** on the repository's GitHub page, and give the
version, the steps to reproduce and the effect you observed.

Only the latest version receives fixes.

## Before you expose SchemAthena

- There are no user accounts: anyone who reaches the site can browse it.
- By default, only the host machine can edit. Behind a reverse proxy, read
  [Editing rights](docs/configuration.md#editing-rights).
- A data dictionary describes the structure of your databases: treat it as an internal document.
- Passwords of the databases saved for the sync are encrypted with the keys in `data/keys`: protect this folder, and use a
  read-only Oracle account.
