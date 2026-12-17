#!/bin/sh
# Transforme docs/ en pages de wiki : sh .github/build-wiki.sh <dossier cible> <adresse du dépôt>
set -eu
out=$1
repo=$2
mkdir -p "$out/images"
cp docs/images/* "$out/images/"

# fichier de docs/ -> nom de la page
pages="installation:Installation utilisation:Utilisation configuration:Configuration integration:Integration synchro-oracle:Synchro-Oracle format-modele:Format-d-echange depannage:Depannage"

rules="s#](\.\./#](${repo}/blob/main/#g"
for p in $pages; do
  rules="$rules;s#](${p%%:*}\.md#](${p##*:}#g"
done
for p in $pages; do
  sed "$rules" "docs/${p%%:*}.md" > "$out/${p##*:}.md"
done
for f in Home _Sidebar _Footer; do
  sed "$rules" "docs/wiki/$f.md" | sed 's#](\.\./#](#g' > "$out/$f.md"
done
