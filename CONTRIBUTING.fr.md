# Contribuer

[English](CONTRIBUTING.md) · **Français**

Les signalements, idées et corrections sont bienvenus, en français ou en anglais.
Pour un changement important, ouvrez d'abord une issue afin d'en discuter.

## Développer

Il faut le SDK .NET 10 ou plus récent. Aucun outil JavaScript n'est nécessaire.

```powershell
dotnet test Schemathena.slnx
```
```powershell
dotnet run --project src/Schemathena.App -- import samples/demo-model --data ./data
```
```powershell
dotnet run --project src/Schemathena.App -- serve --data ./data
```

| Dossier | Contenu |
|---|---|
| `src/Schemathena.Core` | modèle, comparaison, versions, fusion, export, traductions |
| `src/Schemathena.Data` | base embarquée et fournisseurs de bases |
| `src/Schemathena.Oracle` | lecture du catalogue Oracle et des CSV |
| `src/Schemathena.Web` | bibliothèque intégrable : pages, éditeur, administration |
| `src/Schemathena.App` | exécutable `schemathena` |

## Proposer un changement

1. Créez une branche depuis `main`.
2. Ajoutez un test quand le comportement change.
3. Vérifiez que `dotnet test` passe sans avertissement de compilation.
4. Mettez à jour la documentation (anglais et français), dont `CHANGELOG.md`, si l'utilisateur voit une différence.

## Publier une version

1. Mettez `Version` à jour dans `Directory.Build.props` et ajoutez la section `## X.Y.Z` dans `CHANGELOG.md` (repris dans les
   notes de version) et `CHANGELOG.fr.md`.
2. Poussez un tag `vX.Y.Z` : GitHub Actions teste, construit les fichiers et crée une release en brouillon.
3. Relisez le brouillon et publiez-le. L'image Docker est envoyée à ce moment-là.

Le wiki est recopié depuis `docs` à chaque changement sur `main`.
Le [site vitrine](https://schemathena.github.io/SchemAthena/fr/) est publié depuis `site` de la même façon.

## Règles du projet

- L'interface et les messages sont traduits : aucun texte visible écrit en dur. Ajoutez la clé dans
  `src/Schemathena.Core/Resources/i18n/fr.json` **et** `en.json`, puis utilisez `Tr("clé")` (C#, Razor)
  ou `t('clé')` (scripts, importé de `i18n.js`). Pour ajouter une langue, traduisez une copie de `en.json`, ajoutez son code à
  `Texts.Languages` et un drapeau `flag-<code>.svg` dans `src/Schemathena.Web/wwwroot/icons`.
- Le C# d'abord : les règles vont dans `Schemathena.Core`, les pages et les popups sont des composants Razor. Le JavaScript
  est réservé à ce que seul le navigateur peut faire (dessin et souris dans les diagrammes, thème, reconnexion).
- Une classe ou une interface par fichier `.cs`, qui porte son nom.
- Les commentaires sont en français ; les noms dans le code sont en anglais.
- La documentation est en anglais par défaut (`docs/`, `README.md`…) et en français en alternative (`docs/fr/`,
  `README.fr.md`…) : mettez les deux à jour.
- Rien de propre à une organisation dans le code : noms de schéma et conventions passent par les
  [réglages du modèle](docs/fr/configuration.md).
- N'utilisez que des données fictives dans les exemples, les tests et les captures d'écran.
- La synchro reste en lecture seule côté base de données.

Les contributions sont publiées sous la [licence MIT](LICENSE) du projet.
