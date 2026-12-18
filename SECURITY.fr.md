# Sécurité

[English](SECURITY.md) · **Français**

## Signaler une faille

N'ouvrez pas d'issue publique. Utilisez **Security → Report a vulnerability** sur la page GitHub du dépôt, en
précisant la version, les étapes pour reproduire et l'effet constaté.

Seule la dernière version reçoit des corrections.

## À savoir avant d'exposer SchemAthena

- Il n'y a pas de comptes utilisateurs : la consultation est ouverte à quiconque atteint le site.
- Par défaut, seule la machine hôte peut modifier. Derrière un relais, lisez
  [Droits de modification](docs/fr/configuration.md#droits-de-modification).
- Un dictionnaire de données décrit la structure de vos bases : traitez-le comme un document interne.
- Le mot de passe Oracle n'est jamais enregistré. Utilisez un compte en lecture seule pour la synchro.
