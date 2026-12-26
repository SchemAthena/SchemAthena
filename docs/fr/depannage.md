# Dépannage

[English](../troubleshooting.md) · **Français**

## « Modification non autorisée depuis ce poste »

Par défaut, seule la machine qui héberge SchemAthena peut modifier, et seulement par `localhost` ou `127.0.0.1`.
Ouvrez le site à cette adresse, ou changez les [droits de modification](configuration.md#droits-de-modification).

## Le site ne répond plus sur `http://localhost:5080`

Le site n'est servi qu'en HTTPS : ouvrez <https://localhost:5443>.

## Le navigateur dit que la connexion n'est pas privée

SchemAthena a créé son propre certificat. Confirmez la visite, ou [utilisez votre certificat](configuration.md#https).

## Le port est déjà utilisé

Choisissez-en un autre :

```powershell
.\schemathena.exe serve --urls https://localhost:8090
```

## Le site est vide alors que j'ai importé un modèle

L'import et le site n'utilisent sans doute pas la même base. Sans `--data`, la base est dans le dossier `data` à côté du
programme ; avec l'option, donnez le même dossier aux deux commandes. Si le site tournait pendant l'import en ligne de
commande, redémarrez-le, ou cliquez sur **⟳** dans l'éditeur.

## La synchro ne trouve aucune table

Le compte utilisé ne voit pas le schéma. Donnez-lui le droit de lecture sur ses tables, ou connectez-vous avec le compte
propriétaire. Le modèle n'est pas modifié dans ce cas.

## Une table attendue n'apparaît pas après la synchro

Vérifiez les [tables ignorées](configuration.md#tables-ignorées) du schéma, puis le rapport écrit dans le dossier `reports`.

## Mes colonnes techniques ne sont pas reconnues

Elles dépendent de vos [conventions de nommage](configuration.md#conventions-de-nommage).

## Le problème persiste

[Ouvrez une issue](https://github.com/SchemAthena/SchemAthena/issues) avec la version utilisée, les étapes et le message
d'erreur. Ne joignez pas de modèle réel : reproduisez si possible avec le modèle de démonstration.
