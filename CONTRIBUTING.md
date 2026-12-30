# Contributing

**English** · [Français](CONTRIBUTING.fr.md)

Reports, ideas and fixes are welcome, in English or French.
For a large change, open an issue first so it can be discussed.

## Develop

You need the .NET 10 SDK or later. No JavaScript tooling is required.

```powershell
dotnet test Schemathena.slnx
```
```powershell
dotnet run --project src/Schemathena.App -- import samples/demo-model --data ./data
```
```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data
```

| Folder | Content |
|---|---|
| `src/Schemathena.Core` | model, comparison, versions, merge, export, translations |
| `src/Schemathena.Data` | embedded database and database providers |
| `src/Schemathena.Oracle` | Oracle catalog and CSV reading |
| `src/Schemathena.Web` | embeddable library: pages, editor, administration |
| `src/Schemathena.App` | `schemathena` executable |

## Propose a change

1. Create a branch from `main`.
2. Add a test when the behavior changes.
3. Check that `dotnet test` passes with no compiler warning.
4. Update the documentation (English and French), including `CHANGELOG.md`, if users will see a difference.

## Publish a release

1. Update `Version` in `Directory.Build.props` and add the `## X.Y.Z` section to `CHANGELOG.md` (used for the release
   notes) and `CHANGELOG.fr.md`.
2. Push a `vX.Y.Z` tag: GitHub Actions runs the tests, builds the files and creates a draft release.
3. Review the draft and publish it. The Docker image is pushed at that point.

The wiki is copied from `docs` on every change to `main`.
The [website](https://schemathena.github.io/SchemAthena/) is published from `site` in the same way.

## Project rules

- The interface and messages are translated: no hard-coded visible text. Add the key to
  `src/Schemathena.Core/Resources/i18n/fr.json` **and** `en.json`, then use `Tr("key")` (C#, Razor)
  or `t('key')` (scripts, imported from `i18n.js`). To add a language, translate a copy of `en.json`, add its code to
  `Texts.Languages` and a `flag-<code>.svg` flag to `src/Schemathena.Web/wwwroot/icons`.
- C# first: rules go in `Schemathena.Core`, pages and dialogs are Razor components. JavaScript is kept for what only the
  browser can do (drawing and mouse in the diagrams, theme, reconnection).
- One class or interface per `.cs` file, named after it.
- Comments are in French; names in the code are in English.
- The documentation is in English by default (`docs/`, `README.md`…), with a French alternative (`docs/fr/`,
  `README.fr.md`…): update both.
- Nothing specific to one organization in the code: schema names and conventions go through the
  [model settings](docs/configuration.md).
- Use only fictitious data in examples, tests and screenshots.
- The sync stays read-only on the database side.

Contributions are published under the project's [MIT license](LICENSE).
