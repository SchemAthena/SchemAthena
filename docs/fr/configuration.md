# Configuration

[English](../configuration.md) · **Français**

SchemAthena a deux sortes de réglages : ceux de l'application (où est la base, qui peut modifier) et ceux du modèle
(conventions de nommage), enregistrés dans la base avec les tables.

## Réglages de l'application

Section `Schemathena` de `appsettings.json`, ou variables d'environnement (`Schemathena__Editing=None`).

| Clé | Défaut | Rôle |
|---|---|---|
| `Provider` | `sqlite` | moteur de base |
| `ConnectionString` | vide | vide = fichier `schemathena.db` dans `DataDirectory` |
| `DataDirectory` | `data` | relatif au dossier de l'application |
| `Editing` | `Local` | qui peut modifier, voir ci-dessous |
| `Sync` | `Local` | qui peut synchroniser depuis le site, voir [plus bas](#synchro-depuis-le-site) |
| `RequireHttps` | `true` | ne jamais servir en HTTP, voir [plus bas](#https) |
| `Path` | vide | chemin de montage, exécutable seul (par exemple `/schemathena`) |
| `Language` | `fr` | langue de l'interface par défaut : `fr` ou `en`, voir ci-dessous |
| `KeysDirectory` | vide | clés qui chiffrent les mots de passe des bases enregistrées ; vide = `keys` dans `DataDirectory` |
| `ConfigureHangfire` | `true` | `false` si l'application hôte configure déjà Hangfire |

L'adresse d'écoute est la clé `Urls`, hors de la section (`https://localhost:5443` par défaut), ou l'option `--urls`.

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

## HTTPS

Le site n'est servi qu'en HTTPS. Le certificat est, dans cet ordre :

1. le vôtre, donné dans la configuration (conseillé sur un réseau) :

   ```json
   {
     "Urls": "https://0.0.0.0:5443",
     "Kestrel": { "Certificates": { "Default": { "Path": "site.pfx", "Password": "" } } }
   }
   ```

2. le certificat de développement de .NET, si le SDK en a créé un (`dotnet dev-certs https --trust` le fait accepter par les
   navigateurs) ;
3. un certificat que SchemAthena crée dans `https`, sous `DataDirectory`, et renouvelle chaque année. La connexion est
   chiffrée, mais le navigateur demande de confirmer la première visite.

**Derrière un relais (reverse proxy) qui gère le HTTPS**, donnez à SchemAthena une adresse simple que seul le relais peut
atteindre (`"Urls": "http://127.0.0.1:5080"`), et faites envoyer l'en-tête `X-Forwarded-Proto` par le relais. Sans lui, la
redirection décrite ci-dessous tourne en boucle.

Une requête HTTP qui arrive sur le port HTTPS, par exemple depuis le lien de Docker Desktop, est redirigée vers `https://` à la
même adresse.

Avec `RequireHttps` (`true` par défaut), rien n'est servi en HTTP, même si vous ajoutez une adresse `http` : les requêtes
sont redirigées vers `ASPNETCORE_HTTPS_PORT`, sinon vers le port de la première adresse `https` de `Urls`, sinon 443. À la
racine d'un site, les navigateurs reçoivent aussi la consigne de n'utiliser que HTTPS pour ce nom d'hôte pendant 30 jours
(HSTS, jamais sur `localhost`). Elle vaut aussi pour les autres sites du même nom d'hôte : mettez `RequireHttps` à `false`
si l'un d'eux ne répond qu'en HTTP.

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
`127.0.0.1`. Sur un réseau, ne l'ouvrez que derrière une authentification : le mot de passe de la base
passe par le site. Si vous désactivez `RequireHttps`, un mot de passe ne peut pas être saisi sur une page
ouverte en HTTP depuis une autre machine.

### Bases enregistrées et synchro automatique

L'onglet **Synchro** garde une liste de bases (type, adresse, compte, schémas) : c'est le seul moyen de synchroniser
depuis le site. Le formulaire d'une base a un bouton **Tester la connexion**. Chacune peut être synchronisée à la
demande (▶ : aperçu, puis **Appliquer au modèle**) ou selon une planification cron (`0 3 * * *` : chaque nuit à 3 h), exécutée par
[Hangfire](https://www.hangfire.io/) dans le processus du site. La synchro automatique **applique** les changements au
modèle ; le résultat de la dernière exécution s'affiche dans la liste.

- Le mot de passe est chiffré avec la protection des données d'ASP.NET Core et n'est jamais renvoyé au navigateur. Les
  clés sont dans `data/keys` (sous Windows, chiffrées elles-mêmes par DPAPI). **Sauvegardez ce dossier avec la base et
  protégez-le** : sans lui, les mots de passe doivent être saisis à nouveau ; avec Docker, il est dans le volume `data`.
- Les bases enregistrées ne font pas partie des exports ni des imports.
- Le serveur utilise toujours le type, l'adresse et le compte enregistrés : le mot de passe ne peut pas être envoyé
  vers une autre base. Sans mot de passe enregistré, il est demandé à chaque synchro manuelle.
- Hangfire garde ses tâches en mémoire ; les planifications sont relues dans la base à chaque démarrage. Une application
  hôte qui a son propre Hangfire met `ConfigureHangfire` à `false` : les tâches sont ajoutées au sien.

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

Dans les motifs, `*` remplace une suite quelconque, `?` un caractère et `{TABLE}` le nom de la table.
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
