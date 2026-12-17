# Journal des modifications

## Non publié

### Ajouté

- Réglages « Conventions » et « Noms de schéma » dans l'administration et dans le format d'échange.
- Modèle de démonstration, tests automatisés et intégration continue.
- Licence MIT et documentation.

### Modifié

- Aucun nom de schéma ni convention de colonne n'est plus fixé dans le code. Les modèles qui en dépendaient doivent
  définir `schema-names.json` et `conventions.json`.
- Un import qui contient un fichier illisible est refusé en entier, au lieu de laisser une base inutilisable.
- Le mode `Local` refuse les requêtes qui portent un en-tête de relais, quel qu'il soit parmi les plus courants.
- `normalize-schemas` met aussi à jour les liens des diagrammes et n'écrase plus une table existante.

### Supprimé

- Commande `import-legacy`.
