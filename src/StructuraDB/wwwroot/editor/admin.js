// Administration : tables, diagrammes, versions, import / export, tables ignorées, conventions.
import { h, api, ask, Popup, editTable, deleteTable, diagramForm, renameDiagram, deleteDiagram } from '../manage.js';

const $ = (id) => document.getElementById(id);
const SIZES = [50, 100, 200, 500], SIZE_KEY = 'structuradb.pageSize';   // partagée avec les pages du site
let tables = [], diagrams = [], versions = [];
let pageSize = +localStorage.getItem(SIZE_KEY);
if (!SIZES.includes(pageSize)) pageSize = SIZES[0];
const pages = { t: 1, d: 1, v: 1 };

function toast(message, error) {
  const t = $('toast');
  t.textContent = message; t.className = 'on' + (error ? ' err' : '');
  clearTimeout(t.timer); t.timer = setTimeout(() => (t.className = ''), error ? 6000 : 2500);
}
const run = (fn) => async (...a) => { try { await fn(...a); } catch (e) { toast(e.message, true); } };
// icônes des actions (traits, 20 × 20)
const ICONS = {
  edit: 'M13.5 3.5l3 3L7 16l-4 1 1-4z M11.5 5.5l3 3',
  info: 'M10 2.5a7.5 7.5 0 1 0 0 15a7.5 7.5 0 1 0 0-15z M10 9v5 M10 6v.5',
  rename: 'M3 6h8 M15 6h2 M3 14h2 M9 14h8 M13 4v12 M11 3.5h4 M11 16.5h4',
  copy: 'M7 7h10v10H7z M13 7V3H3v10h4',
  trash: 'M3.5 5.5h13 M8 5V3h4v2 M5 5.5l1 11.5h8l1-11.5 M8.5 8.5v5.5 M11.5 8.5v5.5',
};
function button(icon, title, onclick, cls = '') {
  const b = h('button', { type: 'button', title, 'aria-label': title, class: 'icon ' + cls, onclick: run(onclick) });
  b.innerHTML = `<svg viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${ICONS[icon]}"/></svg>`;
  return b;
}
const words = (q) => q.trim().toLowerCase().split(/\s+/).filter(Boolean);
const matches = (text, q) => words(q).every((w) => text.toLowerCase().includes(w));
const empty = (cols, text) => h('tr', {}, h('td', { colspan: cols, class: 'meta' }, text));

// ---------------------------------------------------------------- pagination

/** Lignes de la page courante de la grille « key », et dessin de son pied. */
function paged(key, rows, redraw) {
  const count = Math.max(1, Math.ceil(rows.length / pageSize));
  const page = (pages[key] = Math.min(Math.max(1, pages[key]), count));
  const go = (label, title, to) => h('button', { type: 'button', title, disabled: to === page || to < 1 || to > count, onclick: () => { pages[key] = to; redraw(); } }, label);
  const size = h('select', { onchange: (e) => { pageSize = +e.target.value; localStorage.setItem(SIZE_KEY, pageSize); Object.keys(pages).forEach((k) => (pages[k] = 1)); drawTables(); drawDiagrams(); drawVersions(); } },
    SIZES.map((n) => h('option', { value: n, selected: n === pageSize }, n)));
  $(key + 'pager').replaceChildren(...(rows.length <= SIZES[0] ? [] : [
    h('span', { class: 'count' }, `${(page - 1) * pageSize + 1}–${Math.min(page * pageSize, rows.length)} sur ${rows.length}`),
    h('label', {}, 'Par page ', size),
    go('«', 'Première page', 1), go('‹', 'Page précédente', page - 1), h('span', {}, `Page ${page} / ${count}`), go('›', 'Page suivante', page + 1), go('»', 'Dernière page', count),
  ]));
  return rows.slice((page - 1) * pageSize, page * pageSize);
}

// ---------------------------------------------------------------- tables

function drawTables() {
  const schema = $('tschema').value, q = $('tfilter').value;
  const found = tables.filter((t) => (!schema || t.schema === schema) && matches(t.id + ' ' + t.label, q));
  $('trows').replaceChildren(...paged('t', found, drawTables).map((t) => h('tr', {},
    h('td', {}, h('a', { href: 'tables/' + encodeURIComponent(t.schema) + '/' + encodeURIComponent(t.code) }, t.code), t.manual && h('span', { class: 'badge', title: 'Créée dans StructuraDB : la synchro ne la supprime pas' }, 'manuelle')),
    h('td', {}, t.schema), h('td', {}, t.label), h('td', { class: 'num' }, t.columns), h('td', { class: 'num' }, t.diagrams),
    h('td', { class: 'act' }, button('edit', 'Modifier la table', () => openTable(t.id)), button('trash', 'Supprimer la table', async () => {
      if (await deleteTable(t.id)) { toast('Table ' + t.id + ' supprimée'); await load(); }
    }, 'danger')))));
  if (!found.length) $('trows').append(empty(6, 'Aucune table.'));
}

async function openTable(id) {
  const saved = await editTable(id, { schema: $('tschema').value });
  if (saved) { toast('Table ' + saved + ' enregistrée'); await load(); }
}

// ---------------------------------------------------------------- diagrammes

const categories = () => diagrams.map((d) => d.category);
const url = (code) => 'editeur/api/diagrams/' + encodeURIComponent(code);

function drawDiagrams() {
  const only = $('dschema').value;
  const found = diagrams.filter((d) => (!only || d.category === only) && matches(d.code + ' ' + d.name + ' ' + d.category, $('dfilter').value));
  $('drows').replaceChildren(...paged('d', found, drawDiagrams).map((d) => h('tr', {},
    h('td', {}, h('a', { href: 'editeur#' + encodeURIComponent(d.code), title: 'Ouvrir dans l’éditeur' }, d.code)),
    h('td', {}, d.name), h('td', {}, d.category), h('td', { class: 'num' }, d.tables),
    h('td', { class: 'act' },
      button('edit', 'Modifier le diagramme dans l’éditeur', () => (location.href = 'editeur#' + encodeURIComponent(d.code))),
      button('info', 'Propriétés : nom, schéma, description', () => properties(d.code)),
      button('rename', 'Renommer le code', async () => { const to = await renameDiagram(d.code); if (to) { toast('Renommé en ' + to); await load(); } }),
      button('copy', 'Dupliquer le diagramme', () => create(d.code)),
      button('trash', 'Supprimer le diagramme', async () => { if (await deleteDiagram(d.code)) { toast('Diagramme supprimé'); await load(); } }, 'danger')))));
  if (!found.length) $('drows').append(empty(5, 'Aucun diagramme.'));
}

async function properties(code) {
  const d = await api(url(code));
  const row = diagrams.find((x) => x.code === d.code);
  if (await diagramForm({ title: 'Diagramme ' + code, value: d, auto: row?.category, tables: d.tables.map((t) => t.id), categories: categories(), save: (v) => api(url(code), 'PUT', { ...d, ...v }) })) { toast('Enregistré'); await load(); }
}

/** Nouveau diagramme, ou copie de celui désigné. Les tables s'ajoutent ensuite dans l'éditeur. */
async function create(from) {
  const source = from ? await api(url(from)) : null;
  const values = await diagramForm({
    title: source ? 'Dupliquer le diagramme' : 'Nouveau diagramme', withCode: true, confirmButtonText: 'Créer', categories: categories(),
    value: source ? { ...source, code: source.code + '_COPIE' } : {},
    save: (v) => api(url(v.code) + '?create=true', 'PUT', { ...(source || { tables: [] }), ...v }),
  });
  if (!values) return;
  await load();
  if (await ask('Diagramme créé', `Ouvrir « ${values.code} » dans l’éditeur pour y placer les tables ?`, 'Ouvrir')) location.href = 'editeur#' + encodeURIComponent(values.code);
}

// ---------------------------------------------------------------- versions

async function version(createIt) {
  const r = await api(createIt ? 'admin/api/versions' : 'admin/api/versions/preview', 'POST', { version: $('vnum').value, comment: $('vcom').value, force: $('vforce').checked });
  const lines = r.items.map((i) => `${i.op === 'added' ? '+' : i.op === 'removed' ? '-' : '~'} ${i.kind === 'diagram' ? 'diagramme ' : ''}${i.id}${i.lines.length ? '\n    ' + i.lines.join('\n    ') : ''}`);
  $('vout').textContent = [`${createIt ? 'Version créée' : 'Prochaine version'} : ${r.version}`, r.summary, ...lines].join('\n');
  if (createIt) { toast('Version ' + r.version + ' créée'); await load(); }
}

async function loadVersions() {
  versions = (await api('admin/api/versions')).sort((a, b) => new Date(b.date) - new Date(a.date));
  drawVersions();
}

function drawVersions() {
  $('vrows').replaceChildren(...paged('v', versions, drawVersions).map((v) => h('tr', {},
    h('td', {}, h('b', {}, v.version)), h('td', {}, new Date(v.date).toLocaleDateString('fr-FR')), h('td', {}, v.comment),
    h('td', { class: 'num' }, v.tables), h('td', { class: 'num' }, v.diagrams), h('td', { class: 'num' }, v.initial ? 'initiale' : v.changes))));
  if (!versions.length) $('vrows').append(empty(6, 'Aucune version.'));
}

// ---------------------------------------------------------------- import, tables ignorées

const NEW = '*new*';
const isNew = () => $('schema').value === NEW;
const schema = () => (isNew() ? $('newschema').value.trim().toUpperCase() : $('schema').value);
// texte brut : listes d'exclusion et réglages sont échangés tels que saisis
async function raw(path, method = 'GET', body) {
  const r = await fetch('admin/api/' + path, { method, headers: { 'X-Editor': '1' }, body });
  if (!r.ok) throw new Error((await r.text()) || r.statusText);
  return r.text();
}
const ignoreList = (method, body) => raw('ignore/' + encodeURIComponent(schema()), method, body);

const SETTINGS = ['conventions', 'schema-names'];
const loadSettings = () => Promise.all(SETTINGS.map(async (n) => { $('set-' + n).value = await raw('settings/' + n); }));
async function saveSetting(name) {
  await raw('settings/' + name, 'PUT', $('set-' + name).value);
  toast('Réglage enregistré');
}
async function patterns() {
  $('newschema').hidden = !isNew();
  $('patterns').value = !isNew() && schema() ? await ignoreList() : '';
}

async function saveList() {
  const name = schema();
  if (!name) return Popup.fire({ icon: 'info', title: 'Indiquez le nom du schéma', confirmButtonText: 'OK' });
  if (!/^[\p{L}\p{N}_$#]+$/u.test(name)) return Popup.fire({ icon: 'warning', title: `« ${name} » n’est pas un nom de schéma`, text: 'Les motifs comme TMP_* s’écrivent dans la zone « Tables à ignorer ».', confirmButtonText: 'OK' });
  const text = $('patterns').value;
  if (isNew() && !text.trim()) return Popup.fire({ icon: 'info', title: 'Liste vide', text: 'Écrivez au moins un motif dans « Tables à ignorer ».', confirmButtonText: 'OK' });
  await ignoreList('PUT', text);
  toast(text.trim() ? `Liste du schéma ${name} enregistrée` : `Liste du schéma ${name} supprimée`);
  await load();
  if ([...$('schema').options].some((o) => o.value === name)) $('schema').value = name;
  $('newschema').value = '';
  await patterns();
}

async function importFile() {
  const file = $('file').files[0];
  if (!file) return toast('Choisissez une archive zip.', true);
  if ($('replace').checked && !(await ask('Remplacer tout le contenu ?', 'Ce qui ne figure pas dans l’archive sera supprimé de la base.', 'Remplacer', true))) return;
  Popup.fire({ title: 'Import en cours…', showConfirmButton: false, allowOutsideClick: false, allowEscapeKey: false, didOpen: () => window.Swal.showLoading() });
  const r = await fetch('admin/api/import?replace=' + $('replace').checked, { method: 'POST', headers: { 'X-Editor': '1', 'Content-Type': 'application/zip' }, body: file });
  if (!r.ok) return Popup.fire({ icon: 'error', title: 'Import impossible', text: await r.text(), confirmButtonText: 'Fermer' });
  const x = await r.json();
  await load();
  await Popup.fire({ icon: 'success', title: 'Import terminé', text: `${x.documents} documents : la base contient ${x.tables} tables et ${x.diagrams} diagrammes.` });
}

// ---------------------------------------------------------------- page

async function load() {
  const [info, t, d] = await Promise.all([api('admin/api/info'), api('manage/api/tables'), api('editeur/api/diagrams')]);
  tables = t.items; diagrams = d;
  $('info').textContent = `Base ${info.database} · ${info.schemas.length} schéma(s)`;
  $('ntables').textContent = info.tables; $('ndiagrams').textContent = info.diagrams; $('nversions').textContent = info.versions;
  const keep = (select, first, values) => {
    const current = select.value === '*new*' ? null : select.value;
    select.replaceChildren(...(first ? [new Option(first, '')] : []), ...values.map((s) => new Option(s, s, false, s === current)));
  };
  keep($('tschema'), 'Tous les schémas', t.schemas);
  keep($('dschema'), 'Tous les schémas', [...new Set(d.map((x) => x.category))].sort());
  keep($('schema'), null, info.schemas);
  $('schema').add(new Option('+ Nouveau schéma…', NEW));
  drawTables(); drawDiagrams();
  await Promise.all([loadVersions(), patterns(), loadSettings()]);
}

function show(tab) {
  if (!document.querySelector(`[data-panel="${tab}"]`)) tab = 'tables';
  document.querySelectorAll('[data-panel]').forEach((p) => p.classList.toggle('on', p.dataset.panel === tab));
  document.querySelectorAll('#tabs button').forEach((b) => b.classList.toggle('on', b.dataset.tab === tab));
}
document.querySelectorAll('#tabs button').forEach((b) => (b.onclick = () => { history.replaceState(null, '', 'admin#' + b.dataset.tab); show(b.dataset.tab); }));

$('tschema').onchange = $('tfilter').oninput = () => { pages.t = 1; drawTables(); };
$('tnew').onclick = run(() => openTable(null));
$('dschema').onchange = $('dfilter').oninput = () => { pages.d = 1; drawDiagrams(); };
$('dnew').onclick = run(() => create(null));
$('vpreview').onclick = run(() => version(false));
$('vcreate').onclick = run(() => version(true));
$('import').onclick = run(importFile);
$('schema').onchange = run(async () => { await patterns(); if (isNew()) $('newschema').focus(); });
$('isave').onclick = run(saveList);
$('csave').onclick = run(() => saveSetting('conventions'));
$('nsave').onclick = run(() => saveSetting('schema-names'));

// « admin#table=SCHEMA.TABLE » (lien depuis la fiche d'une table) ouvre directement son formulaire
run(async () => {
  const hash = decodeURIComponent(location.hash.slice(1)), id = hash.startsWith('table=') ? hash.slice(6) : null;
  show(id || hash === 'newtable' ? 'tables' : hash === 'newdiagram' ? 'diagrammes' : hash);
  await load();
  // « + » des listes du site
  if (hash === 'newtable' || hash === 'newdiagram') { history.replaceState(null, '', 'admin#' + (hash === 'newtable' ? 'tables' : 'diagrammes')); await (hash === 'newtable' ? openTable(null) : create(null)); }
  if (id) { history.replaceState(null, '', 'admin#tables'); await openTable(id); }
})();
