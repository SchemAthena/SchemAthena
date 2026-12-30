# Configuration

[English](../configuration.md) · **Français**

Les réglages de l'application (base, droits, langue) sont dans `appsettings.json`. Ceux du modèle (conventions, noms de
schéma, tables ignorées) sont enregistrés dans la base et se modifient dans **Administration → Règles**.

## Réglages de l'application

Section `Schemathena` de `appsettings.json`, ou variables d'environnement (`Schemathena__Editing=None`).

| Clé | Défaut | Rôle |
|---|---|---|
| `Editing` | `Local` | qui peut modifier, voir [Droits de modification](#droits-de-modification) |
| `Sync` | `Local` | qui peut synchroniser depuis le site, voir [Synchro depuis le site](#synchro-depuis-le-site) |
| `Language` | `fr` | langue par défaut : `fr` ou `en` |
| `DataDirectory` | `data` | dossier des données, relatif à celui de l'application |
| `Provider` | `sqlite` | moteur de base |
| `ConnectionString` | vide | vide = fichier `schemathena.db` dans `DataDirectory` |
| `KeysDirectory` | vide | clés qui chiffrent les mots de passe enregistrés ; vide = `keys` dans `DataDirectory` |
| `Path` | vide | chemin de montage, exécutable seul (par exemple `/schemathena`) |
| `ConfigureHangfire` | `true` | `false` si l'application hôte configure déjà Hangfire |

L'adresse d'écoute est la clé `Urls`, hors de la section (`http://localhost:5080` par défaut), ou l'option `--urls`.

## Langue

`Language`, ou l'option `--lang` pour une exécution, fixe la langue par défaut du site et de la ligne de commande. Chaque
visiteur peut en changer dans l'en-tête ; son choix est gardé dans un cookie.

## HTTPS

Par défaut, le site écoute en HTTP sur votre machine seulement. Pour l'ouvrir à un réseau, donnez un certificat et une
adresse `https` dans `appsettings.json` :

```json
{
  "Urls": "https://0.0.0.0:5443;http://0.0.0.0:5080",
  "Kestrel": { "Certificates": { "Default": { "Path": "site.pfx", "Password": "" } } }
}
```

Les requêtes HTTP sont alors redirigées vers HTTPS.

- **Avec Docker**, décommentez les lignes marquées `[https]` de [docker-compose.yml](../../docker-compose.yml).
- **Derrière un relais (reverse proxy) qui gère le HTTPS**, gardez une adresse `http` que seul le relais peut atteindre,
  faites-lui envoyer `X-Forwarded-For` et `X-Forwarded-Proto`, et définissez la variable d'environnement
  `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.
- **Depuis les sources**, `dotnet dev-certs https --trust` crée le certificat de développement et le fait accepter par les
  navigateurs.

## Droits de modification

SchemAthena n'a **pas de comptes utilisateurs**. La consultation est ouverte à quiconque atteint le site.
L'éditeur et l'administration dépendent de `Editing` :

| Valeur | Qui peut modifier |
|---|---|
| `Local` | les requêtes venant de la machine hôte, adressées à `localhost`, sans relais |
| `Everyone` | tous ceux qui atteignent le site |
| `None` | personne |

Dans une application hôte, la règle `CanEdit` remplace `Editing` : voir [Intégration](integration.md).

> **Derrière un relais sur la même machine**, n'utilisez pas `Local` : selon les en-têtes que le relais transmet, tous ses
> visiteurs peuvent paraître locaux. Choisissez `None`, ou protégez l'accès par authentification.

## Synchro depuis le site

L'onglet **Synchro** fait ouvrir au serveur une connexion vers l'adresse saisie. Il demande donc, en plus du droit de
modifier, celui du réglage `Sync`, qui prend les mêmes valeurs que `Editing`.

Avec `Local`, l'onglet est masqué depuis les autres machines et dans un conteneur, où aucune requête n'est locale.
`docker-compose.yml` l'ouvre avec `Schemathena__Sync: Everyone`, sur un port lié à `127.0.0.1`. Sur un réseau, ne l'ouvrez
que derrière une authentification et en [HTTPS](#https) : le mot de passe de la base passe par le site, et ne peut pas être
saisi en HTTP depuis une autre machine.

### Bases enregistrées et synchro automatique

Chaque base enregistrée peut être synchronisée à la demande, avec un aperçu, ou selon une planification cron
(`0 3 * * *` : chaque nuit à 3 h). La synchro automatique **applique** les changements sans aperçu ; son dernier résultat
s'affiche dans la liste.

- Les mots de passe sont chiffrés, avec des clés gardées dans `data/keys`. **Sauvegardez ce dossier avec la base et
  protégez-le** : sans lui, les mots de passe doivent être saisis à nouveau.
- Sans mot de passe enregistré, il est demandé à chaque synchro manuelle.
- Les bases enregistrées ne font pas partie des exports ni des imports.
- Les planifications sont exécutées par [Hangfire](https://www.hangfire.io/) dans le processus du site. Une application hôte
  qui a son propre Hangfire met `ConfigureHangfire` à `false` : les tâches sont ajoutées au sien.

## Conventions de nommage

Dans **Administration → Règles**, ou dans un fichier `conventions.json` importé avec le modèle :

```json
{
  "systemColumns": ["CREATED_AT", "{TABLE}_UPDATED_*"],
  "referenceColumns": ["IS_ACTIVE"]
}
```

- `systemColumns` : colonnes techniques, masquées par défaut dans la fiche d'une table et absentes des diagrammes.
  Par défaut : `CREATED_AT`, `CREATED_BY`, `UPDATED_AT`, `UPDATED_BY`, `DELETED_AT`.
- `referenceColumns` : une table qui contient une de ces colonnes est une « table de référence » (en-tête vert).
  Par défaut : aucune.

Dans les motifs, `*` remplace une suite quelconque, `?` un caractère et `{TABLE}` le nom de la table.
La casse est indifférente.

## Noms de schéma

Une correspondance réunit sous un même schéma des comptes de base différents, par exemple un par environnement. Même
onglet, ou fichier `schema-names.json` :

```json
{
  "VENTES_TEST": "VENTES",
  "VENTES_DEV?": "VENTES"
}
```

Un nom exact passe avant un motif, puis le premier motif l'emporte. La correspondance s'applique aux synchros suivantes ;
`schemathena normalize-schemas` l'applique aux tables déjà présentes.

## Tables ignorées

Même onglet : une liste de motifs par schéma. La synchro ne lit pas ces tables, et les retire du modèle si elles y sont.
Les tables techniques dont le nom commence par une à quatre lettres suivies de `$` (`BIN$…`, `DR$…`, `C$_…`) sont toujours
exclues.

## Autres bases de données

Seul SQLite est fourni et testé. Dans une application hôte, une autre base gérée par EF Core s'ajoute en référençant son
paquet puis, avant le démarrage :

```csharp
DatabaseProviders.Register("sqlserver", (options, cs) => options.UseSqlServer(cs));
```

avec `Provider=sqlserver` et `ConnectionString`. Pour un stockage non relationnel, implémentez `IDocumentStore` et affectez
`o.Store`. Pour passer d'une base à l'autre : `export`, puis `import`.
