// Popups (SweetAlert2) et saisie des tables et des diagrammes, communes à l'éditeur et à l'administration.
import { t as tx } from './i18n.js';

export function h(tag, attrs, ...children) {
  const e = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (k.startsWith('on')) e[k] = v;
    else if (v !== null && v !== undefined && v !== false) e.setAttribute(k, v === true ? '' : v);
  }
  e.append(...children.flat().filter((c) => c !== null && c !== undefined && c !== false).map((c) => (c instanceof Node ? c : String(c))));
  return e;
}

/** Appel d'une API protégée (« editeur/api/… », « manage/api/… », « admin/api/… »). */
export async function api(url, method = 'GET', body) {
  const r = await fetch(url, { method, headers: { 'X-Editor': '1', ...(body !== undefined && { 'Content-Type': 'application/json' }) }, body: body === undefined ? undefined : JSON.stringify(body) });
  if (!r.ok) { const t = await r.text(); throw new Error(t ? t.replace(/^"|"$/g, '') : `${r.status} ${r.statusText}`); }
  const text = await r.text();
  return text ? JSON.parse(text) : null;
}

const Base = window.Swal.mixin({ heightAuto: false, reverseButtons: true, cancelButtonText: tx('common.cancel'), confirmButtonColor: '#4f46e5' });
// la popup suit le thème choisi dans l'en-tête, lu à chaque ouverture
export const Popup = Object.assign(Object.create(Base), { fire: (options) => Base.fire({ theme: document.documentElement.dataset.theme || 'light', ...options }) });

export async function ask(title, text, confirmButtonText = tx('common.confirm'), danger = false) {
  const r = await Popup.fire({ title, text, icon: danger ? 'warning' : 'question', showCancelButton: true, confirmButtonText, ...(danger && { confirmButtonColor: '#dc2626', focusCancel: true }) });
  return r.isConfirmed;
}

/** Formulaire en popup : save() enregistre ; son erreur s'affiche dans la popup, qui reste ouverte. */
export async function form(title, content, save, options) {
  const r = await Popup.fire({
    title, html: content, showCancelButton: true, confirmButtonText: tx('common.save'), focusConfirm: false, allowOutsideClick: false, ...options,
    preConfirm: async () => {
      try { return (await save()) ?? true; } catch (e) { Popup.showValidationMessage(e.message); return false; }
    },
  });
  return r.isConfirmed ? r.value : null;
}

export const input = (value, attrs) => { const i = h('input', { autocomplete: 'off', spellcheck: 'false', ...attrs }); i.value = value ?? ''; return i; };
export const field = (label, control, cls) => h('label', { class: cls }, h('span', {}, label), control);
let listId = 0;
function datalist(values) {
  const id = 'dl' + ++listId;
  return [id, h('datalist', { id }, values.map((v) => h('option', { value: v })))];
}

// ---------------------------------------------------------------- diagrammes

/**
 * Liste des schémas d'un diagramme, celui qui s'applique étant sélectionné. value() rend le schéma à enregistrer :
 * null tant qu'il suit les tables (auto), pour ne pas modifier le fichier sans raison.
 */
export function schemaSelect({ current, auto, known = [], onchange }) {
  const OTHER = '*other*';
  const names = [...new Set([...known, current, auto])].filter(Boolean).sort();
  const select = h('select', {}, !current && !auto && h('option', { value: '' }, tx('manage.schemaAuto')), names.map((n) => h('option', { value: n }, n)), h('option', { value: OTHER }, tx('manage.other')));
  select.value = current || auto || '';
  const other = h('input', { autocomplete: 'off', placeholder: tx('manage.schemaName') });
  other.hidden = true;
  const value = () => {
    const v = select.value === OTHER ? other.value.trim() : select.value;
    return !v || (!current && v === auto) ? null : v;
  };
  select.onchange = () => {
    other.hidden = select.value !== OTHER;
    if (other.hidden) onchange?.(value()); else other.focus();
  };
  other.onchange = () => onchange?.(value());
  return { nodes: [select, other], value };
}

/**
 * Saisie d'un diagramme. withCode : nouveau code (création, copie) ; sinon nom, schéma et description.
 * save reçoit les valeurs saisies. auto : schéma affiché quand aucun n'est choisi ; tables : rappel du contenu.
 */
export function diagramForm({ title, value = {}, withCode, categories = [], auto, tables, save, confirmButtonText }) {
  const code = input(value.code, { placeholder: tx('manage.codeExample') });
  const name = input(value.name);
  const category = schemaSelect({ current: value.category, auto, known: categories });
  const description = h('textarea', {}); description.value = value.description ?? '';
  const content = h('div', { class: 'fm' }, withCode && field(tx('common.code'), code), field(tx('common.name'), name), h('label', {}, h('span', {}, tx('common.schema')), category.nodes), field(tx('common.description'), description),
    tables && h('h4', {}, tx('manage.tablesCount', tables.length)),
    tables && h('div', { class: 'chips' }, tables.length ? [...tables].sort().map((id) => h('span', {}, id)) : h('span', {}, tx('manage.none'))));
  return form(title, content, async () => {
    const c = code.value.trim();
    if (withCode && !c) throw new Error(tx('manage.codeRequired'));
    const v = { code: withCode ? c : value.code, name: name.value.trim() || (withCode ? c : value.code), category: category.value(), description: description.value.trim() || null };
    await save(v);
    return v;
  }, { width: 520, ...(confirmButtonText && { confirmButtonText }), didOpen: () => (withCode ? code : name).focus() });
}

export async function renameDiagram(code) {
  const r = await Popup.fire({
    title: tx('manage.renameTitle'), input: 'text', inputLabel: tx('manage.newCode'), inputValue: code, showCancelButton: true, confirmButtonText: tx('manage.rename'),
    preConfirm: async (to) => {
      to = to.trim();
      if (!to || to === code) return code;
      try { await api(`editeur/api/diagrams/${encodeURIComponent(code)}/rename?to=${encodeURIComponent(to)}`, 'POST'); return to; }
      catch (e) { Popup.showValidationMessage(e.message); return false; }
    },
  });
  return r.isConfirmed && r.value !== code ? r.value : null;
}

export async function deleteDiagram(code) {
  if (!(await ask(tx('manage.deleteDiagramTitle', code), tx('manage.deleteDiagramText'), tx('common.delete'), true))) return false;
  await api('editeur/api/diagrams/' + encodeURIComponent(code), 'DELETE');
  return true;
}

// ---------------------------------------------------------------- tables

// texte non retouché : on garde l'original (espaces, fins de ligne), pour ne pas créer de faux changements
const keep = (was = '', now = '') => (now.trim() === was.replace(/\r\n/g, '\n').trim() ? was : now.trim());

/** Création (id null) ou modification d'une table. Renvoie l'identifiant enregistré, ou null si annulé. */
export async function editTable(id, { schema = '' } = {}) {
  const [all, detail] = await Promise.all([api('manage/api/tables'), id ? api('manage/api/table?id=' + encodeURIComponent(id)) : null]);
  const t = detail?.table || { schema: schema || all.schemas[0] || '', code: '', label: '', comment: '', columns: [{ code: 'ID', type: 'number', mandatory: true }], pk: ['ID'], foreignKeys: [] };
  const [schemas, schemaOptions] = datalist(all.schemas);
  const [ids, idOptions] = datalist(all.items.map((x) => x.id));

  const tSchema = input(t.schema, { list: schemas }), tCode = input(t.code), tLabel = input(t.label);
  const tComment = h('textarea', {}); tComment.value = t.comment ?? '';

  const columns = h('tbody'), keys = h('tbody');
  const remove = (tr) => h('button', { type: 'button', class: 'x', title: tx('common.remove'), onclick: () => tr.remove() }, '✕');

  function addColumn(c = {}, pk = false) {
    const code = input(c.code, { placeholder: 'CODE' }), type = input(c.type, { placeholder: 'varchar2(50)' }), label = input(c.label), comment = h('textarea', { rows: 1 });
    comment.value = c.comment ?? '';
    const mandatory = h('input', { type: 'checkbox', title: tx('manage.mandatory'), checked: c.mandatory });
    const key = h('input', { type: 'checkbox', title: tx('manage.primaryKey'), checked: pk });
    const tr = h('tr');
    tr.append(...[key, code, type, mandatory, label, comment, remove(tr)].map((x) => h('td', {}, x)));
    tr.read = () => ({ column: { code: code.value.trim(), type: type.value.trim(), label: keep(c.label, label.value), comment: keep(c.comment, comment.value), mandatory: mandatory.checked, default: c.default || '' }, pk: key.checked, was: c.code });
    columns.append(tr);
    return code;
  }

  function addKey(f = { columns: [] }) {
    const parent = input(f.parentTable ? `${f.parentSchema}.${f.parentTable}` : '', { list: ids, placeholder: 'SCHEMA.TABLE' });
    const local = input(f.columns.map((c) => c.child).join(', '), { placeholder: tx('manage.localColumns') });
    const target = input(f.columns.map((c) => c.parent).join(', '), { placeholder: tx('manage.targetColumns') });
    const name = input(f.name, { placeholder: tx('manage.automatic') });
    // table choisie : sa clé primaire est proposée
    parent.onchange = async () => {
      const known = all.items.find((x) => x.id.toLowerCase() === parent.value.trim().toLowerCase());
      if (!known) return;
      const pk = (await api('manage/api/table?id=' + encodeURIComponent(known.id))).table.pk.join(', ');
      target.value = pk; if (!local.value) local.value = pk;
    };
    const tr = h('tr');
    tr.append(...[parent, local, target, name, remove(tr)].map((x) => h('td', {}, x)));
    tr.read = () => {
      const split = (s) => s.split(',').map((x) => x.trim()).filter(Boolean);
      const [from, to] = [split(local.value), split(target.value)], p = parent.value.trim(), dot = p.indexOf('.');
      if (!p) return null;
      if (dot < 1) throw new Error(tx('manage.errParent', p));
      if (from.length !== to.length) throw new Error(tx('manage.errColumns', p));
      return { name: name.value.trim(), parentSchema: p.slice(0, dot), parentTable: p.slice(dot + 1), columns: from.map((c, i) => ({ child: c, parent: to[i] })), onDelete: f.onDelete || '' };
    };
    keys.append(tr);
    return parent;
  }

  t.columns.forEach((c) => addColumn(c, t.pk.includes(c.code)));
  (t.foreignKeys || []).forEach(addKey);

  const grid = (heads, body) => h('div', { class: 'grid' }, h('table', {}, h('thead', {}, h('tr', {}, heads.map((x) => h('th', {}, x)))), body));
  const content = h('div', { class: 'fm' },
    h('div', { class: 'cols3' }, field(tx('common.schema'), tSchema), field(tx('manage.tableCode'), tCode), field(tx('common.label'), tLabel)),
    field(tx('common.comment'), tComment),
    h('h4', {}, tx('common.columns')), grid(['PK', tx('common.code'), tx('common.type'), 'NN', tx('common.label'), tx('common.comment'), ''], columns),
    h('button', { type: 'button', class: 'add', onclick: () => addColumn().focus() }, '+ ' + tx('manage.column')),
    h('h4', {}, tx('manage.foreignKeys')), grid([tx('manage.parentTable'), tx('common.columns'), tx('manage.to'), tx('common.name'), ''], keys),
    h('button', { type: 'button', class: 'add', onclick: () => addKey().focus() }, '+ ' + tx('manage.foreignKey')),
    id && h('p', { class: 'note' }, tx('manage.syncNote')),
    schemaOptions, idOptions);

  return form(id ? tx('manage.editTable', id) : tx('common.newTable'), content, async () => {
    const rows = [...columns.children].map((tr) => tr.read()).filter((r) => r.column.code || r.column.type);
    const renamed = Object.fromEntries(rows.filter((r) => r.was && r.column.code && r.was !== r.column.code).map((r) => [r.was, r.column.code]));
    const table = {
      schema: tSchema.value.trim(), code: tCode.value.trim(), label: keep(t.label, tLabel.value), comment: keep(t.comment, tComment.value),
      columns: rows.map((r) => r.column), pk: rows.filter((r) => r.pk).map((r) => r.column.code),
      foreignKeys: [...keys.children].map((tr) => tr.read()).filter(Boolean),
    };
    return (await api('manage/api/table', 'PUT', { original: id, table, renamed })).id;
  }, { width: 'min(1100px, 96vw)', didOpen: () => (id ? tLabel : tCode).focus() });
}

export async function deleteTable(id) {
  const d = await api('manage/api/table?id=' + encodeURIComponent(id));
  const list = (a) => a.slice(0, 8).join(', ') + (a.length > 8 ? ` … (${a.length})` : '');
  const text = [
    d.diagrams.length ? tx('manage.deleteFromDiagrams', list(d.diagrams)) : '',
    d.referencedBy.length ? tx('manage.deleteFks', list(d.referencedBy)) : '',
    tx('manage.deleteFinal'),
  ].filter(Boolean).join(' ');
  if (!(await ask(tx('manage.deleteTableTitle', id), text, tx('common.delete'), true))) return false;
  await api('manage/api/table?id=' + encodeURIComponent(id), 'DELETE');
  return true;
}
