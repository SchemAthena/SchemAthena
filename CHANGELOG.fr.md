# Journal des modifications

[English](CHANGELOG.md) · **Français**

Les numéros suivent le [versionnage sémantique](https://semver.org/lang/fr/).

## Non publié

- Retrait des reprises de StructuraDB, l'ancien nom de SchemAthena (1.0.0) : le fichier `structuradb.db`, la table
  `StructuraDocuments` et la section de configuration `StructuraDB` ne sont plus reconnus. **À vérifier en mettant à jour** : si
  votre dossier `data` contient `structuradb.db` et pas `schemathena.db`, ouvrez-le une fois avec la 4.2.0, arrêtez le site,
  puis renommez-le en `schemathena.db`. Renommez aussi la section `StructuraDB` en `Schemathena` : sinon ses réglages, dont
  `Editing`, sont ignorés.
- Retrait des anciennes adresses `/t/…`, `/d` et `/d/…`, remplacées par `/tables/…` et `/diagrammes/…`, et des anciens onglets
  `admin#ignorees` et `admin#conventions`, remplacés par `admin#regles`.
- Documentation simplifiée ; la liste des commandes est dans [Utilisation](docs/fr/utilisation.md#ligne-de-commande).

## 4.2.0

- Supprimer une version du modèle ne modifie plus la version précédente : ses changements redeviennent « non versionnés »,
  et la prochaine version les reprend.
- Page **Historique** et onglet historique d'une table : les **modifications non versionnées** s'affichent en premier.
- Une version créée avant la 4.2.0 peut aussi être supprimée ainsi. Mais si vous annulez ensuite un de ses changements dans le
  modèle, le changement et son annulation apparaissent tous les deux.

## 4.1.0

- Éditeur de diagrammes : nouveaux éléments : lien vers un autre diagramme, lien vers une page web, base de données, acteur
  et légende des couleurs. Les liens s'ouvrent d'un clic en consultation ; renommer un diagramme met à jour les liens vers lui.

## 4.0.0

- Administration : un onglet **Règles** remplace **Tables ignorées** et **Conventions** (noms de schéma compris). Ses grilles
  permettent d'ajouter, modifier et retirer chaque ligne, au lieu de zones de texte et de JSON. Le format enregistré ne change pas.
- Administration : le titre de la page n'est plus entouré d'un cadre à l'ouverture.
- Paquet `Schemathena.Core` : `IgnoreList.Read` et `IgnoreList.Save` sont remplacés par `IgnoreEditing`.
- Le HTTPS est géré par ASP.NET Core seul (`UseHttpsRedirection`, `UseHsts`, certificat de Kestrel). SchemAthena ne crée plus de
  certificat, et le réglage `RequireHttps` est retiré.
- **À vérifier en mettant à jour depuis la 3.0.0** : l'adresse par défaut est de nouveau `http://localhost:5080`, et le port du
  conteneur 8080. Si vous gardez `https://localhost:5443` dans `Urls`, donnez un certificat, sinon le site ne démarre pas.
  Derrière un relais, définissez `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Dans une application hôte, retirez
  `o.RequireHttps` et appelez `UseHttpsRedirection`. Voir [HTTPS](docs/fr/configuration.md#https).

## 3.0.0

- Éditeur de diagrammes : une forme ou un groupe recouvert par un plus grand qui le contient peut être sélectionné et
  déplacé seul.
- Éditeur de diagrammes : un simple clic sur un élément d'une sélection multiple ne garde que lui.
- Administration et popups de l'éditeur réécrites en C# (Blazor) ; SweetAlert2 n'est plus utilisé. L'erreur d'un formulaire
  s'affiche dedans, et il reste ouvert.
- Les adresses internes sous `/admin/api` et `/editeur/api` dont les pages n'ont plus besoin sont retirées ; l'export zip
  (`/admin/api/export`) reste.
- **À vérifier en mettant à jour** : le site n'est servi qu'en HTTPS, sur <https://localhost:5443> au lieu de
  `http://localhost:5080`. Sans certificat dans la configuration, il en crée un. Si vous conservez votre
  `appsettings.json`, remplacez-y l'adresse `Urls`. Avec Docker, le port du conteneur est 8443 au lieu de 8080. Derrière un relais ou dans une application hôte, lisez [HTTPS](docs/fr/configuration.md#https).
- Réglage `RequireHttps` (actif par défaut) : les requêtes HTTP sont redirigées, jamais servies. S'il est désactivé, un mot
  de passe de synchro ne peut pas être saisi en HTTP depuis une autre machine.

## 2.3.0

- Versions : suppression de la dernière version depuis l'administration. Le modèle n'est pas touché et aucun changement n'est
  perdu : ce que décrivait la version est rattaché à la précédente.
- Versions : format des numéros automatiques au choix (réglage `version-format.json`, par défaut `{yy}.{ww}.{n}`),
  appliqué aussi aux versions des diagrammes.
- Synchro : bases enregistrées, avec mot de passe chiffré, synchronisées à la demande ou selon une planification cron
  (Hangfire). La liste des bases devient le seul moyen de synchroniser depuis le site ; son formulaire a un bouton
  **Tester la connexion**.

## 2.2.0

- Administration : nouvel onglet **Synchro** pour lire les tables d'une base Oracle, avec un aperçu avant l'écriture.
  Réservé par défaut à la machine hôte (réglage `Schemathena:Sync`). D'autres types de base peuvent être ajoutés avec
  `ICatalogConnector`.
- Ligne de commande : `sync` utilise les mêmes connecteurs que le site, choisis avec `--connector` (`oracle` par défaut).
- Synchro : tous les schémas sont lus avant la moindre écriture ; si l'un échoue, le modèle reste intact.
- Bibliothèques : `Merger` et `SchemaReport` passent de `Schemathena.Oracle` à `Schemathena.Core`.
- En-tête : le bouton de langue devient un menu qui affiche la langue en cours.
- Documentation en anglais par défaut, version française dans `docs/fr`.

## 2.1.0

- Interface en anglais ou en français : bouton **EN** / **FR** dans l'en-tête (choix gardé dans un cookie), langue par
  défaut avec le réglage `Schemathena:Language` ou l'option `--lang`. Les textes sont dans
  `src/Schemathena.Core/Resources/i18n/{fr,en}.json`.
- Ligne de commande, rapport de synchro, exports et historique dans la langue choisie.
- Documentation en anglais dans `docs/en`.
- En-tête : drapeau sur le bouton de langue, icônes soleil / lune / auto pour le thème.
- Historique : une ligne par table ajoutée, supprimée ou ignorée (`+`, `-`, `~`) et compteurs colorés dans le résumé.
- Modèle de démo : version 2 (table et colonne ajoutées, table et colonne supprimées).
- Historique : les écarts sont enregistrés sans langue et affichés dans la langue de la personne qui consulte.

## 2.0.0

- Nouveau logo.
- Graphe des dépendances refait : niveaux successifs, choix du sens, zoom, déplacement, clés, export SVG et PNG.
- Choix du thème clair, sombre ou automatique dans l'en-tête.
- Modèle de démo : une version initiale vide et une version 1 avec ses tables.

## 1.0.0

Première version publique.

- Dictionnaire de données : tables, colonnes, index, références, recherche, export Excel et CSV.
- Diagrammes : consultation, éditeur dans le navigateur, versions, export SVG et PNG.
- Versions du modèle et historique des changements.
- Synchro depuis le catalogue Oracle, en lecture seule, ou depuis des fichiers CSV.
- Conventions de nommage, noms de schéma et tables ignorées réglables dans l'administration.
- Import et export du modèle en JSON, adaptés à git.
- Trois modes d'emploi : exécutable pour Windows et Linux, image Docker, bibliothèque pour ASP.NET Core.

Limites connues : l'interface est en français seulement, il n'y a pas de comptes utilisateurs et SQLite est la seule
base testée pour le stockage.
