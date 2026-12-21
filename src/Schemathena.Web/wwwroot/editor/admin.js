// Administration : tables, diagrammes, versions, import / export, synchro, tables ignorées, conventions.
import { t as tx, locale } from '../i18n.js';
import { h, api, ask, Popup, form, input, field, editTable, deleteTable, diagramForm, renameDiagram, deleteDiagram } from '../manage.js';

const $ = (id) => document.getElementById(id);
const SIZES = [50, 100, 200, 500], SIZE_KEY = 'schemathena.pageSize';   // partagée avec les pages du site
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
  run: 'M6 4l10 6-10 6z',
  use: 'M3 10h11 M10 6l4 4-4 4 M17 4v12',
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
    h('span', { class: 'count' }, tx('pager.range', (page - 1) * pageSize + 1, Math.min(page * pageSize, rows.length), rows.length)),
    h('label', {}, tx('pager.perPage') + ' ', size),
    go('«', tx('pager.first'), 1), go('‹', tx('pager.previous'), page - 1), h('span', {}, tx('pager.page', page, count)), go('›', tx('pager.next'), page + 1), go('»', tx('pager.last'), count),
  ]));
  return rows.slice((page - 1) * pageSize, page * pageSize);
}

// ---------------------------------------------------------------- tables

function drawTables() {
  const schema = $('tschema').value, q = $('tfilter').value;
  const found = tables.filter((t) => (!schema || t.schema === schema) && matches(t.id + ' ' + t.label, q));
  $('trows').replaceChildren(...paged('t', found, drawTables).map((t) => h('tr', {},
    h('td', {}, h('a', { href: 'tables/' + encodeURIComponent(t.schema) + '/' + encodeURIComponent(t.code) }, t.code), t.manual && h('span', { class: 'badge', title: tx('admin.manualTitle') }, tx('admin.manual'))),
    h('td', {}, t.schema), h('td', {}, t.label), h('td', { class: 'num' }, t.columns), h('td', { class: 'num' }, t.diagrams),
    h('td', { class: 'act' }, button('edit', tx('admin.editTable'), () => openTable(t.id)), button('trash', tx('admin.deleteTable'), async () => {
      if (await deleteTable(t.id)) { toast(tx('editor.tableDeleted', t.id)); await load(); }
    }, 'danger')))));
  if (!found.length) $('trows').append(empty(6, tx('admin.noTable')));
}

async function openTable(id) {
  const saved = await editTable(id, { schema: $('tschema').value });
  if (saved) { toast(tx('editor.tableSaved', saved)); await load(); }
}

// ---------------------------------------------------------------- diagrammes

const categories = () => diagrams.map((d) => d.category);
const url = (code) => 'editeur/api/diagrams/' + encodeURIComponent(code);

function drawDiagrams() {
  const only = $('dschema').value;
  const found = diagrams.filter((d) => (!only || d.category === only) && matches(d.code + ' ' + d.name + ' ' + d.category, $('dfilter').value));
  $('drows').replaceChildren(...paged('d', found, drawDiagrams).map((d) => h('tr', {},
    h('td', {}, h('a', { href: 'editeur#' + encodeURIComponent(d.code), title: tx('admin.openInEditor') }, d.code)),
    h('td', {}, d.name), h('td', {}, d.category), h('td', { class: 'num' }, d.tables),
    h('td', { class: 'act' },
      button('edit', tx('admin.editDiagram'), () => (location.href = 'editeur#' + encodeURIComponent(d.code))),
      button('info', tx('admin.properties'), () => properties(d.code)),
      button('rename', tx('admin.renameCode'), async () => { const to = await renameDiagram(d.code); if (to) { toast(tx('admin.renamed', to)); await load(); } }),
      button('copy', tx('editor.duplicateDiagram'), () => create(d.code)),
      button('trash', tx('admin.deleteDiagram'), async () => { if (await deleteDiagram(d.code)) { toast(tx('admin.diagramDeleted')); await load(); } }, 'danger')))));
  if (!found.length) $('drows').append(empty(5, tx('admin.noDiagram')));
}

async function properties(code) {
  const d = await api(url(code));
  const row = diagrams.find((x) => x.code === d.code);
  if (await diagramForm({ title: tx('admin.diagramTitle', code), value: d, auto: row?.category, tables: d.tables.map((t) => t.id), categories: categories(), save: (v) => api(url(code), 'PUT', { ...d, ...v }) })) { toast(tx('common.saved')); await load(); }
}

/** Nouveau diagramme, ou copie de celui désigné. Les tables s'ajoutent ensuite dans l'éditeur. */
async function create(from) {
  const source = from ? await api(url(from)) : null;
  const values = await diagramForm({
    title: source ? tx('editor.duplicateDiagram') : tx('common.newDiagram'), withCode: true, confirmButtonText: tx('common.create'), categories: categories(),
    value: source ? { ...source, code: source.code + tx('editor.copySuffix') } : {},
    save: (v) => api(url(v.code) + '?create=true', 'PUT', { ...(source || { tables: [] }), ...v }),
  });
  if (!values) return;
  await load();
  if (await ask(tx('admin.created'), tx('admin.openCreated', values.code), tx('common.open'))) location.href = 'editeur#' + encodeURIComponent(values.code);
}

// ---------------------------------------------------------------- versions

async function version(createIt) {
  const r = await api(createIt ? 'admin/api/versions' : 'admin/api/versions/preview', 'POST', { version: $('vnum').value, comment: $('vcom').value, force: $('vforce').checked });
  const lines = r.items.map((i) => `${i.op === 'added' ? '+' : i.op === 'removed' ? '-' : '~'} ${i.kind === 'diagram' ? tx('admin.diagramPrefix') + ' ' : ''}${i.id}${i.lines.length ? '\n    ' + i.lines.join('\n    ') : ''}`);
  $('vout').textContent = [tx(createIt ? 'admin.versionCreated' : 'admin.nextVersion', r.version), r.summary, ...lines].join('\n');
  if (createIt) { toast(tx('admin.versionCreatedToast', r.version)); await load(); }
}

async function loadVersions() {
  versions = (await api('admin/api/versions')).sort((a, b) => new Date(b.date) - new Date(a.date));
  drawVersions();
}

function drawVersions() {
  $('vrows').replaceChildren(...paged('v', versions, drawVersions).map((v) => h('tr', {},
    h('td', {}, h('b', {}, v.version)), h('td', {}, new Date(v.date).toLocaleDateString(locale())), h('td', {}, v.comment),
    h('td', { class: 'num' }, v.tables), h('td', { class: 'num' }, v.diagrams), h('td', { class: 'num' }, v.initial ? tx('admin.initial') : v.changes),
    h('td', { class: 'act' }, v.deletable && button('trash', tx('admin.versions.delete'), () => deleteVersion(v.version), 'danger')))));
  if (!versions.length) $('vrows').append(empty(7, tx('admin.noVersion')));
}

// seule la dernière version se supprime ; ses changements sont rattachés à la précédente (s'il y en a une)
async function deleteVersion(version) {
  if (!(await ask(tx('admin.versions.deleteTitle', version), tx('admin.versions.deleteText'), tx('admin.versions.delete'), true))) return;
  const r = await api('admin/api/versions/' + encodeURIComponent(version), 'DELETE');
  toast(r.heir ? tx('admin.versions.deleted', r.heir) : tx('admin.versions.deletedLast'));
  await load();
}

// ---------------------------------------------------------------- format des numéros

const CUSTOM = '*custom*';
async function loadFormat() {
  const f = await api('admin/api/versions/format');
  $('vformatpick').replaceChildren(...f.presets.map((p) => new Option(p, p)), new Option(tx('admin.versions.formatCustom'), CUSTOM));
  $('vformatpick').value = f.presets.includes(f.current) ? f.current : CUSTOM;
  $('vformat').value = f.current;
  $('vformat').hidden = $('vformatpick').value !== CUSTOM;
  $('vformatnext').textContent = tx('admin.versions.formatNext', f.next);
}
let formatTimer;
function formatChanged() {
  clearTimeout(formatTimer);
  formatTimer = setTimeout(async () => {
    try { $('vformatnext').textContent = tx('admin.versions.formatNext', (await api('admin/api/versions/format?format=' + encodeURIComponent($('vformat').value))).next); }
    catch (e) { $('vformatnext').textContent = e.message; }
  }, 250);
}
async function saveFormat() {
  await raw('settings/version-format', 'PUT', JSON.stringify({ format: $('vformat').value.trim() }));
  toast(tx('admin.settingSaved'));
  await loadFormat();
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
  toast(tx('admin.settingSaved'));
}
async function patterns() {
  $('newschema').hidden = !isNew();
  $('patterns').value = !isNew() && schema() ? await ignoreList() : '';
}

async function saveList() {
  const name = schema();
  if (!name) return Popup.fire({ icon: 'info', title: tx('admin.schemaRequired'), confirmButtonText: 'OK' });
  if (!/^[\p{L}\p{N}_$#]+$/u.test(name)) return Popup.fire({ icon: 'warning', title: tx('admin.notSchema', name), text: tx('admin.notSchemaText'), confirmButtonText: 'OK' });
  const text = $('patterns').value;
  if (isNew() && !text.trim()) return Popup.fire({ icon: 'info', title: tx('admin.emptyList'), text: tx('admin.emptyListText'), confirmButtonText: 'OK' });
  await ignoreList('PUT', text);
  toast(tx(text.trim() ? 'admin.listSaved' : 'admin.listDeleted', name));
  await load();
  if ([...$('schema').options].some((o) => o.value === name)) $('schema').value = name;
  $('newschema').value = '';
  await patterns();
}

async function importFile() {
  const file = $('file').files[0];
  if (!file) return toast(tx('admin.chooseZip'), true);
  if ($('replace').checked && !(await ask(tx('admin.replaceTitle'), tx('admin.replaceText'), tx('admin.replace'), true))) return;
  Popup.fire({ title: tx('admin.importing'), showConfirmButton: false, allowOutsideClick: false, allowEscapeKey: false, didOpen: () => window.Swal.showLoading() });
  const r = await fetch('admin/api/import?replace=' + $('replace').checked, { method: 'POST', headers: { 'X-Editor': '1', 'Content-Type': 'application/zip' }, body: file });
  if (!r.ok) return Popup.fire({ icon: 'error', title: tx('admin.importFailed'), text: await r.text(), confirmButtonText: tx('common.close') });
  const x = await r.json();
  await load();
  await Popup.fire({ icon: 'success', title: tx('admin.importDone'), text: tx('admin.importResult', x.documents, x.tables, x.diagrams) });
}

// ---------------------------------------------------------------- synchro : bases enregistrées (planifiables par Hangfire)

let connectors = [], sources = [], current = null, previewed = 0;   // current : base en cours de synchro ; previewed : suppressions annoncées par l'aperçu
const connectorName = (id) => connectors.find((c) => c.id === id)?.name ?? id;
const example = (id) => connectors.find((c) => c.id === id)?.addressExample ?? '';

async function loadConnectors() {
  connectors = await api('admin/api/connectors');
  $('synctab').hidden = !connectors.length;
  $('sinsecure').hidden = window.isSecureContext;
  if (connectors.length) await loadSources();
}

async function loadSources() {
  sources = await api('admin/api/sync/sources');
  drawSources();
  // la base en cours a pu changer (mot de passe) ou disparaître
  if (current) { const s = sources.find((x) => x.id === current.id); if (s) current = s; else closeSync(); }
  if (current) $('spasswordrow').hidden = current.hasPassword;
}

function drawSources() {
  $('srcrows').replaceChildren(...sources.map((s) => h('tr', { class: s.id === current?.id ? 'sel' : '' },
    h('td', {}, h('b', {}, s.name)), h('td', {}, connectorName(s.connector)), h('td', {}, s.user ? `${s.user}@${s.address}` : s.address), h('td', {}, s.schemas),
    h('td', {}, s.cron ? (s.enabled ? h('code', {}, s.cron) : [h('code', {}, s.cron), ' ', h('span', { class: 'badge' }, tx('admin.sources.paused'))]) : h('span', { class: 'meta' }, tx('admin.sources.manual'))),
    h('td', { title: s.lastMessage ?? '' }, s.lastRun
      ? [h('span', { class: s.lastOk ? 'ok' : 'err' }, s.lastOk ? '✓ ' : '✗ '), new Date(s.lastRun).toLocaleString(locale()), h('div', { class: 'meta' }, s.lastMessage ?? '')]
      : h('span', { class: 'meta' }, tx('admin.sources.never'))),
    h('td', { class: 'act' },
      button('run', tx('admin.sources.sync'), () => openSync(s)),
      button('edit', tx('admin.sources.edit'), () => editSource(s)),
      button('trash', tx('admin.sources.delete'), async () => {
        if (!(await ask(tx('admin.sources.deleteConfirm', s.name), '', tx('admin.sources.delete'), true))) return;
        await api('admin/api/sync/sources/' + encodeURIComponent(s.id), 'DELETE');
        toast(tx('admin.sources.deleted')); await loadSources();
      }, 'danger')))));
  if (!sources.length) $('srcrows').append(empty(7, tx('admin.sources.none')));
}

/** Création (s absent) ou modification d'une base. Le mot de passe saisi part une fois vers le serveur, qui le chiffre. */
async function editSource(s) {
  const v = s ?? { connector: connectors[0]?.id, enabled: true };
  const connector = h('select', {}, connectors.map((c) => h('option', { value: c.id }, c.name)));
  connector.value = v.connector;
  const address = input(v.address, { placeholder: example(v.connector) });
  const name = input(v.name), user = input(v.user), schemas = input(v.schemas), cron = input(v.cron, { placeholder: '0 3 * * *' });
  const password = input('', { type: 'password', autocomplete: 'new-password', placeholder: v.hasPassword ? tx('admin.sources.passwordKeep') : '' });
  const check = (label, checked) => { const c = h('input', { type: 'checkbox' }); c.checked = !!checked; return [c, h('label', { class: 'chk' }, c, ' ', label)]; };
  const [prune, pruneRow] = check(tx('admin.sync.prune'), v.prune);
  const [enabled, enabledRow] = check(tx('admin.sources.enabled'), v.enabled);
  const [clear, clearRow] = check(tx('admin.sources.passwordClear'), false);

  // test de connexion : avec les champs saisis ; mot de passe vide = celui enregistré (si type, adresse et compte sont inchangés)
  const result = h('div', { class: 'test', 'aria-live': 'polite' });
  const test = h('button', { type: 'button', class: 'test-btn' }, tx('admin.sources.test'));
  test.onclick = async () => {
    test.disabled = true; result.className = 'test'; result.textContent = tx('admin.sources.testing');
    try {
      const r = await api('admin/api/sync/test', 'POST', { connector: connector.value, address: address.value, user: user.value, password: clear.checked ? '' : password.value, source: s && !clear.checked ? s.id : null });
      result.className = 'test ok'; result.textContent = '✓ ' + tx('admin.sources.testOk', r.server || connectorName(connector.value), r.ms);
    } catch (e) { result.className = 'test err'; result.textContent = '✗ ' + e.message; }
    finally { test.disabled = false; }
  };
  connector.onchange = () => { address.placeholder = example(connector.value); result.textContent = ''; };
  address.oninput = user.oninput = password.oninput = () => (result.textContent = '');

  const content = h('div', { class: 'fm' },
    field(tx('admin.sources.name'), name), field(tx('admin.sync.connector'), connector), field(tx('admin.sync.address'), address),
    field(tx('admin.sync.user'), user), field(tx('admin.sync.password'), password), v.hasPassword && clearRow,
    h('div', { class: 'line' }, test, result),
    field(tx('admin.sync.schemas'), schemas), pruneRow,
    field(tx('admin.sources.cron'), cron), h('div', { class: 'meta' }, tx('admin.sources.cronHelp')), enabledRow,
    !window.isSecureContext && h('div', { class: 'warn' }, tx('admin.sync.insecure')));
  const saved = await form(s ? s.name : tx('admin.sources.new'), content, () => api('admin/api/sync/sources' + (s ? '/' + encodeURIComponent(s.id) : ''), s ? 'PUT' : 'POST', {
    name: name.value, connector: connector.value, address: address.value, user: user.value, password: password.value, clearPassword: clear.checked,
    schemas: schemas.value, prune: prune.checked, cron: cron.value, enabled: enabled.checked,
  }), { width: 560, didOpen: () => name.focus() });
  if (saved) { toast(tx('admin.sources.saved')); await loadSources(); }
  return saved;
}

/** Ouvre la synchro d'une base : schémas et suppression repris de la base (modifiables pour cette fois), puis aperçu. */
function openSync(s) {
  current = s;
  $('stitle').textContent = tx('admin.sources.syncTitle', s.name);
  $('sschemas').value = s.schemas; $('sprune').checked = s.prune; $('spassword').value = '';
  $('spasswordrow').hidden = s.hasPassword;   // sans mot de passe enregistré : demandé pour cette synchro seulement
  $('syncform').hidden = false;
  drawSources();
  resetSync();
  $('syncform').scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  if (s.hasPassword || !s.user) $('syncform').requestSubmit(); else $('spassword').focus();
}
function closeSync() { current = null; $('syncform').hidden = true; resetSync(); drawSources(); }

// l'aperçu ne vaut que pour les champs qui l'ont produit
function resetSync() { previewed = 0; $('sapply').disabled = true; $('sout').textContent = ''; }

function syncLines(s, prune, applied) {
  if (s.unreadable) return [`== ${s.source} ==`, '! ' + tx('admin.sync.unreadable')];
  const section = (title, items, sign) => (items.length ? [title, ...items.map((i) => `  ${sign} ${i}`)] : []);
  const lines = [
    ...section(tx('sync.added', s.added.length), s.added, '+'),
    ...section(tx('sync.changed', s.changed.length), s.changed.map((c) => [c.table, ...c.lines].join('\n      ')), '~'),
    ...section(tx(prune ? 'sync.removedPruned' : 'sync.removedKept', s.removed.length), s.removed, prune ? '-' : '·'),
    ...section(tx('sync.excluded', s.excluded.length), s.excluded, '-'),
    ...section(tx('sync.ignored', s.ignored.length) + (s.ignoredRemoved ? tx(applied ? 'sync.ignoredRemoved' : 'sync.ignoredToRemove', s.ignoredRemoved) : ''), s.ignored, '·'),
    ...(s.otherUpdates ? [tx('admin.sync.other', s.otherUpdates)] : []),
  ];
  return [`== ${s.source}${s.owner !== s.source.toUpperCase() ? ' → ' + s.owner : ''} ==`, tx('admin.sync.counts', s.inDb, s.inModel), ...(lines.length ? lines : [tx('admin.sync.same')])];
}

async function sync(apply) {
  if (!current) return;
  const prune = $('sprune').checked;
  if (apply && !(await ask(tx('admin.sync.confirmTitle'), tx('admin.sync.confirmText') + (previewed ? ' ' + tx('admin.sync.confirmDelete', previewed) : ''), tx('admin.sync.apply'), previewed > 0))) return;
  resetSync();
  const fields = [...$('syncform').elements].filter((e) => e !== $('sapply') && !e.disabled);
  fields.forEach((e) => (e.disabled = true));
  $('sout').textContent = tx('admin.sync.running');
  try {
    // le serveur prend le type, l'adresse et le compte de la base enregistrée
    const r = await api('admin/api/sync', 'POST', { source: current.id, password: $('spassword').value, schemas: $('sschemas').value, prune, apply });
    $('sout').textContent = [tx(apply ? 'admin.sync.applied' : 'admin.sync.previewDone'), ...r.map((s) => '\n' + syncLines(s, prune, apply).join('\n'))].join('\n');
    if (apply) { $('spassword').value = ''; toast(tx('admin.sync.applied')); await load(); return; }
    previewed = r.reduce((n, s) => n + (prune ? s.removed.length : 0) + s.excluded.length + s.ignoredRemoved, 0);
    $('sapply').disabled = !previewed && !r.some((s) => s.added.length || s.changed.length || s.otherUpdates);
  } catch (e) {
    $('sout').textContent = e.message;
    throw e;
  } finally { fields.forEach((e) => (e.disabled = false)); }
}

// ---------------------------------------------------------------- page

async function load() {
  const [info, t, d] = await Promise.all([api('admin/api/info'), api('manage/api/tables'), api('editeur/api/diagrams')]);
  tables = t.items; diagrams = d;
  $('info').textContent = tx('admin.info', info.database, info.schemas.length);
  $('ntables').textContent = info.tables; $('ndiagrams').textContent = info.diagrams; $('nversions').textContent = info.versions;
  const keep = (select, first, values) => {
    const current = select.value === '*new*' ? null : select.value;
    select.replaceChildren(...(first ? [new Option(first, '')] : []), ...values.map((s) => new Option(s, s, false, s === current)));
  };
  keep($('tschema'), tx('common.allSchemas'), t.schemas);
  keep($('dschema'), tx('common.allSchemas'), [...new Set(d.map((x) => x.category))].sort());
  keep($('schema'), null, info.schemas);
  $('schema').add(new Option(tx('admin.newSchema'), NEW));
  drawTables(); drawDiagrams();
  await Promise.all([loadVersions(), loadFormat(), patterns(), loadSettings()]);
}

function show(tab) {
  if (!document.querySelector(`[data-panel="${tab}"]`) || (tab === 'synchro' && !connectors.length)) tab = 'tables';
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
$('syncform').oninput = resetSync;
$('sclose').onclick = closeSync;
$('srcnew').onclick = run(() => editSource(null));
$('vformatpick').onchange = () => {
  const custom = $('vformatpick').value === CUSTOM;
  $('vformat').hidden = !custom;
  if (custom) $('vformat').focus(); else $('vformat').value = $('vformatpick').value;
  formatChanged();
};
$('vformat').oninput = formatChanged;
$('vformatsave').onclick = run(saveFormat);
$('syncform').onsubmit = (e) => { e.preventDefault(); run(() => sync(false))(); };
$('sapply').onclick = run(() => sync(true));
$('schema').onchange = run(async () => { await patterns(); if (isNew()) $('newschema').focus(); });
$('isave').onclick = run(saveList);
$('csave').onclick = run(() => saveSetting('conventions'));
$('nsave').onclick = run(() => saveSetting('schema-names'));

// « admin#table=SCHEMA.TABLE » (lien depuis la fiche d'une table) ouvre directement son formulaire
run(async () => {
  const hash = decodeURIComponent(location.hash.slice(1)), id = hash.startsWith('table=') ? hash.slice(6) : null;
  await loadConnectors();
  show(id || hash === 'newtable' ? 'tables' : hash === 'newdiagram' ? 'diagrammes' : hash);
  await load();
  // « + » des listes du site
  if (hash === 'newtable' || hash === 'newdiagram') { history.replaceState(null, '', 'admin#' + (hash === 'newtable' ? 'tables' : 'diagrammes')); await (hash === 'newtable' ? openTable(null) : create(null)); }
  if (id) { history.replaceState(null, '', 'admin#tables'); await openTable(id); }
})();
