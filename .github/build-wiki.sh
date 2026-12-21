#!/bin/sh
# Transforme docs/ en pages de wiki : sh .github/build-wiki.sh <dossier cible> <adresse du dépôt>
# Anglais par défaut ; les pages françaises (docs/fr) portent le suffixe -fr, car le wiki n'a qu'un seul niveau.
set -eu
out=$1
repo=$2
mkdir -p "$out/images"
cp -R docs/images/. "$out/images/"

# fichier -> nom de la page
en="installation:Installation usage:Usage configuration:Configuration integration:Integration oracle-sync:Oracle-sync exchange-format:Exchange-format troubleshooting:Troubleshooting"
fr="installation:Installation-fr utilisation:Utilisation-fr configuration:Configuration-fr integration:Integration-fr synchro-oracle:Synchro-Oracle-fr format-modele:Format-d-echange-fr depannage:Depannage-fr"

# links <préfixe> <pages> : règles sed qui changent les liens vers ces fichiers en liens vers les pages
links() {
  for p in $2; do
    printf '%s' "s#]($1${p%%:*}\.md#](${p##*:}#g;"
  done
}
to_repo="s#](\(\.\./\)\{1,2\}#](${repo}/blob/main/#g"
en_rules="$(links fr/ "$fr")$(links '' "$en")$to_repo"
fr_rules="$(links '\.\./' "$en")$(links '' "$fr")$to_repo"

for p in $en; do
  sed "$en_rules" "docs/${p%%:*}.md" > "$out/${p##*:}.md"
done
for p in $fr; do
  sed "$fr_rules" "docs/fr/${p%%:*}.md" > "$out/${p##*:}.md"
done
for f in Home _Sidebar _Footer; do
  sed "$en_rules" "docs/wiki/$f.md" > "$out/$f.md"
done
sed "$fr_rules" docs/wiki/Home-fr.md > "$out/Home-fr.md"
