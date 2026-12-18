# Configuration

[English](../configuration.md) · **Français**

SchemAthena a deux sortes de réglages : ceux de l'application (où est la base, qui peut modifier) et ceux du modèle
(conventions de nommage), enregistrés dans la base avec les tables.

## Réglages de l'application

Section `Schemathena` de `appsettings.json`, ou variables d'environnement (`Schemathena__Editing=None`).

| Clé | Défaut | Rôle |
|---|---|---|
| `Provider` | `sqlite` | moteur de base |
| `ConnectionString` | vide | vide = fichier `schemathena.db` dans `DataDirectory` (ou `structuradb.db`, l'ancien nom, s'il y est seul) |
| `DataDirectory` | `data` | relatif au dossier de l'application |
| `Editing` | `Local` | qui peut modifier, voir ci-dessous |
| `Sync` | `Local` | qui peut synchroniser depuis le site, voir [plus bas](#synchro-depuis-le-site) |
| `Path` | vide | chemin de montage, exécutable seul (par exemple `/schemathena`) |
| `Language` | `fr` | langue de l'interface par défaut : `fr` ou `en`, voir ci-dessous |

L'adresse d'écoute est la clé `Urls`, hors de la section (`http://localhost:5080` par défaut), ou l'option `--urls`.

## Langue

L'interface existe en français et en anglais. `Language` fixe la langue par défaut du site et des messages de la ligne de
commande ; l'option `--lang en` fait de même pour une exécution. Chaque visiteur peut changer de langue avec le menu
de l'en-tête : son choix est gardé dans un cookie.

Les textes sont dans `src/Schemathena.Core/Resources/i18n` : un fichier JSON par langue (`fr.json`, `en.json`), lu par
`Texts.Tr("clé")` côté serveur et `t('clé')` dans les scripts. Pour ajouter une langue, copiez `en.json` sous le code de la
langue (`de.json`…), traduisez les valeurs, ajoutez le code à `Texts.Languages` et un drapeau `flag-de.svg` dans
`src/Schemathena.Web/wwwroot/icons`. Un test vérifie que chaque fichier a
les mêmes clés et les mêmes paramètres `{0}`, `{1}`… que `fr.json`.

Les changements d'une version s'affichent dans la langue du visiteur. Ceux qui ont été enregistrés en texte par une
ancienne version de SchemAthena restent dans leur langue d'origine.

## Droits de modification

SchemAthena n'a **pas de comptes utilisateurs**. La consultation est ouverte à quiconque atteint le site.
L'éditeur et l'administration dépendent de `Editing` :

| Valeur | Qui peut modifier |
|---|---|
| `Local` | les requêtes venant de la machine hôte, adressées à `localhost`, sans relais |
| `Everyone` | tous ceux qui atteignent le site |
| `None` | personne |

Dans une application hôte, la règle `CanEdit` remplace `Editing` : voir [Intégration](integration.md).

> **Derrière un relais (reverse proxy) sur la même machine**, n'utilisez pas `Local`. Le relais se connecte depuis
> la machine elle-même : s'il réécrit l'en-tête `Host` et n'ajoute aucun en-tête de relais (`X-Forwarded-For`,
> `Forwarded`, `Via`…), tous ses visiteurs paraissent locaux. Choisissez `None`, ou protégez l'accès par authentification.

## Synchro depuis le site

L'onglet **Synchro** fait ouvrir au serveur une connexion vers l'adresse saisie. Il a donc son propre réglage, `Sync`,
avec les mêmes valeurs que `Editing`. Il s'ajoute au droit de modifier (`Editing` ou `CanEdit`), sans le remplacer.

Avec la valeur par défaut, `Local`, l'onglet est masqué depuis les autres machines, et aussi **avec Docker** : vue du
conteneur, aucune requête n'est locale. Pour l'y activer, ajoutez `Schemathena__Sync: Everyone` et gardez le port lié à
`127.0.0.1`. Sur un réseau, ne l'ouvrez que derrière une authentification et en HTTPS : le mot de passe de la base
passe par le site.

## Conventions de nommage

À saisir dans **Administration → Conventions**, ou dans un fichier `conventions.json` importé avec le modèle.

```json
{
  "systemColumns": ["CREATED_AT", "{TABLE}_UPDATED_*"],
  "referenceColumns": ["IS_ACTIVE"]
}
```

- `systemColumns` : colonnes techniques, masquées par défaut dans la fiche d'une table et absentes des diagrammes.
  Sans réglage : `CREATED_AT`, `CREATED_BY`, `UPDATED_AT`, `UPDATED_BY`, `DELETED_AT`.
- `referenceColumns` : une table qui contient une de ces colonnes est une « table de référence » (en-tête vert).
  Sans réglage : aucune.

Dans les motifs, `*` remplace une suite quelconque, `?` un caractère et `{TABLE}` le code de la table.
La casse est indifférente.

## Noms de schéma

Quand les comptes de base ne portent pas le nom du schéma logique, par exemple un compte par environnement, une
correspondance les réunit. Même onglet, ou fichier `schema-names.json` :

```json
{
  "VENTES_TEST": "VENTES",
  "VENTES_DEV?": "VENTES"
}
```

Un nom exact passe avant un motif, puis le premier motif l'emporte. La correspondance s'applique aux synchros
suivantes ; pour l'appliquer aux tables déjà présentes :

```powershell
schemathena normalize-schemas
```

## Tables ignorées

Une liste de motifs par schéma, dans **Administration → Tables ignorées**. Ces tables ne sont pas lues par la
synchro, et elle les retire du modèle si elles y sont. Les tables techniques dont le nom commence par une à quatre
lettres suivies de `$` (`BIN$…`, `DR$…`, `C$_…`) sont toujours exclues.

## Autres bases de données

Dans une application hôte, une base gérée par EF Core s'ajoute en référençant son paquet puis, avant le démarrage :

```csharp
DatabaseProviders.Register("sqlserver", (options, cs) => options.UseSqlServer(cs));
```

avec `Provider=sqlserver` et `ConnectionString`. La table `SchemathenaDocuments` est créée au besoin. Seul SQLite est
fourni et testé. Pour un stockage non relationnel, implémentez `IDocumentStore` (cinq méthodes) et affectez `o.Store`.

Pour passer d'une base à l'autre : `export`, puis `import`.
