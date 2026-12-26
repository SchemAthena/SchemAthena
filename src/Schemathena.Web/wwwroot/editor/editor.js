// Éditeur de diagrammes : liste, outils, propriétés, annulation, versions. Le dessin vient de diagram-core.js (celui du site).
import { t as tx, locale } from '../i18n.js';
import { h, ask, Popup, editTable, deleteTable, diagramForm, renameDiagram, deleteDiagram, schemaSelect } from '../manage.js';
import { Canvas, el, bounds, linkPoints, moveSegment, spread, middle, COLORS, MARKERS, DEFAULT_VIEW, SQUARE } from '../diagram-core.js';

const $ = (id) => document.getElementById(id);
const svg = $('svg'), props = $('props');
const GRID = 10;
const SHAPE_DEFAULTS = { group: [360, 260, tx('shape.group')], rect: [180, 110, ''], ellipse: [180, 110, ''], note: [200, 90, tx('shape.note')], text: [180, 26, tx('shape.text')] };
const COLOR_NAMES = Object.fromEntries(['', 'blue', 'green', 'orange', 'red', 'purple', 'yellow', 'gray'].map((c) => [c, tx('color.' + (c || 'default'))]));
const LINE_STYLES = { solid: tx('line.solid'), dashed: tx('line.dashed'), dotted: tx('line.dotted') };
const ROUTES = { straight: tx('route.straight'), ortho: tx('route.ortho'), curve: tx('route.curve') };

let list = [], doc = null, saved = '', undo = [], redo = [], tool = 'select', linkFrom = '', clipboard = null;
const tables = new Map();   // identifiant en majuscules → détail d'une table (colonnes, clés étrangères)

const canvas = new Canvas(svg, { onDown: down, onRender: drawOverlay, onSelect: () => { drawProps(); drawOverlay(); updateBar(); } });

// ---------------------------------------------------------------- serveur

async function api(path, method = 'GET', body) {
  const r = await fetch('editeur/api/' + path, { method, headers: { 'X-Editor': '1', ...(body !== undefined && { 'Content-Type': 'application/json' }) }, body: body === undefined ? undefined : JSON.stringify(body) });
  if (!r.ok) { const t = await r.text(); throw new Error(t ? t.replace(/^"|"$/g, '') : `${r.status} ${r.statusText}`); }
  const text = await r.text();
  return text ? JSON.parse(text) : null;
}

async function loadTables(ids) {
  const missing = ids.filter((id) => !tables.has(id.toUpperCase()));
  if (missing.length) (await api('views', 'POST', missing)).forEach((t) => tables.set(t.id.toUpperCase(), t));
}

function toast(message, error) {
  const t = $('toast');
  t.textContent = message; t.className = 'on' + (error ? ' err' : '');
  clearTimeout(t.timer); t.timer = setTimeout(() => (t.className = ''), error ? 5000 : 2200);
}
const run = (fn) => async (...a) => { try { await fn(...a); } catch (e) { toast(e.message, true); } };

// ---------------------------------------------------------------- document, annulation

const snapshot = () => JSON.stringify(doc);
const dirty = () => doc !== null && snapshot() !== saved;
const view = () => doc.view || DEFAULT_VIEW;

/** Toute modification passe par ici : annulable. */
function change(fn) {
  if (!doc) return;
  const before = snapshot();
  fn();
  if (snapshot() !== before) { undo.push(before); if (undo.length > 200) undo.shift(); redo = []; }
  refresh();
}

function travel(from, to) {
  if (!from.length) return;
  to.push(snapshot()); doc = JSON.parse(from.pop());
  loadTables(doc.tables.map((t) => t.id)).then(() => { canvas.selection = new Set(); refresh(); });
}

function refresh() {
  if (doc) canvas.setData(doc, [...tables.values()], doc.view || DEFAULT_VIEW);
  else { canvas.setData({ tables: [] }); }
  drawProps(); updateBar();
}

function updateBar() {
  $('title').textContent = doc ? doc.code : tx('editor.noDiagram');
  $('title').classList.toggle('dirty', dirty());
  $('bshow').hidden = !doc;
  if (doc) $('bshow').href = 'diagrammes/' + encodeURIComponent(doc.code);
  for (const id of ['bsave', 'badd', 'bnewtable', 'bfit', 'bzin', 'bzout', 'bversions', 'bsvg', 'bpng']) $(id).disabled = !doc;
  $('bsave').disabled = !dirty();
  $('bundo').disabled = !undo.length; $('bredo').disabled = !redo.length;
  $('bdel').disabled = !canvas.selection.size;
  $('brelated').disabled = !selectedTables().length;
  document.querySelectorAll('#tools button').forEach((b) => { b.classList.toggle('on', b.dataset.tool === tool); b.disabled = !doc; });
  svg.classList.toggle('draw', tool !== 'select');
  const v = { ...DEFAULT_VIEW, ...doc?.view };
  $('vtypes').checked = v.types; $('vtypes').disabled = !doc; $('bspread').disabled = !doc;
  $('vkeys').checked = v.keys; $('vdata').checked = v.data; $('vlabels').checked = v.labels; $('vmax').value = v.max; $('vtext').value = v.text;
  for (const id of ['vkeys', 'vdata', 'vlabels', 'vmax', 'vtext']) $(id).disabled = !doc;
  $('hint').textContent = !doc ? '' : tool === 'link' ? (linkFrom ? tx('editor.hint.linkTo') : tx('editor.hint.linkFrom'))
    : tool !== 'select' ? tx('editor.hint.draw') : tx('editor.hint.select');
}

// ---------------------------------------------------------------- liste des diagrammes

const closedCategories = new Set();
async function loadList() {
  list = await api('diagrams');
  drawList();
}
function drawList() {
  const q = $('filter').value.trim().toLowerCase();
  const groups = new Map();
  for (const d of list) if (!q || (d.code + ' ' + d.name + ' ' + d.category).toLowerCase().includes(q)) (groups.get(d.category) || groups.set(d.category, []).get(d.category)).push(d);
  $('list').replaceChildren(...[...groups.entries()].sort().flatMap(([cat, ds]) => {
    const open = q || !closedCategories.has(cat);
    const head = h('h5', { onclick: () => { closedCategories.has(cat) ? closedCategories.delete(cat) : closedCategories.add(cat); drawList(); } }, h('span', {}, (open ? '▾ ' : '▸ ') + cat), h('span', {}, ds.length));
    return [head, ...(open ? ds : []).map((d) => h('div', { class: 'd' + (doc?.code === d.code ? ' on' : ''), title: d.name, onclick: () => open_(d.code) }, h('span', {}, d.code), h('span', { class: 'meta' }, d.tables)))];
  }));
}

const leave = async () => !dirty() || ask(tx('editor.leaveTitle'), tx('editor.leaveText', doc.code), tx('editor.leave'), true);

const open_ = run(async (code) => {
  if (doc?.code === code || !(await leave())) return;
  const d = await api('diagrams/' + encodeURIComponent(code));
  await loadTables(d.tables.map((t) => t.id));
  doc = d; saved = snapshot(); undo = []; redo = []; linkFrom = ''; tool = 'select';
  canvas.selection = new Set(); canvas.scroll.clear();
  location.hash = encodeURIComponent(d.code);
  refresh(); canvas.fit(); drawList();
});

const save = run(async () => {
  if (!doc) return;
  await api('diagrams/' + encodeURIComponent(doc.code), 'PUT', doc);
  saved = snapshot(); updateBar(); await loadList();
  toast(tx('common.saved'));
});

// ---------------------------------------------------------------- sélection, déplacement, dessin (souris)

const shapes = () => doc.shapes || [];
const tableOf = (id) => doc.tables.find((t) => t.id === id);
const shapeOf = (id) => shapes().find((s) => s.id === id);
const itemOf = (id) => tableOf(id) || shapeOf(id);
const linkOf = (id) => canvas.links.find((l) => l.id === id);
const selectedTables = () => (doc ? [...canvas.selection].filter((id) => tableOf(id)) : []);
const snapValue = (v) => ($('snap').checked ? Math.round(v / GRID) * GRID : Math.round(v));
const newId = (prefix) => prefix + Date.now().toString(36) + Math.random().toString(36).slice(2, 5);

/** Réglage d'un lien : un lien de clé étrangère n'est écrit dans le fichier que si on le personnalise. */
function editLink(id) {
  doc.links ||= [];
  let l = doc.links.find((x) => x.id === id);
  if (!l) { const c = linkOf(id); l = { id, from: c.from, to: c.to, fk: true }; doc.links.push(l); }
  return l;
}

function select(ids) { canvas.select(ids); drawProps(); drawOverlay(); updateBar(); }

function setTool(t) { tool = t; linkFrom = ''; updateBar(); }

/** Suit la souris jusqu'au relâchement. */
function track(e, onMove, onUp) {
  const start = canvas.point(e), k = canvas.scale();
  let moved = false;
  canvas.busy = true;
  const move = (ev) => {
    if (!moved && Math.hypot(ev.clientX - e.clientX, ev.clientY - e.clientY) < 3) return;
    moved = true;
    onMove({ x: start.x + (ev.clientX - e.clientX) / k, y: start.y + (ev.clientY - e.clientY) / k, dx: (ev.clientX - e.clientX) / k, dy: (ev.clientY - e.clientY) / k }, ev);
  };
  const up = () => { removeEventListener('mousemove', move); removeEventListener('mouseup', up); canvas.busy = false; onUp?.(moved); };
  addEventListener('mousemove', move); addEventListener('mouseup', up);
}

/** Modification continue (glisser) : une seule entrée d'annulation. onClick : relâché sans avoir bougé. */
function dragEdit(e, apply, onClick) {
  const before = snapshot();
  track(e, (p) => { doc = JSON.parse(before); apply(p); canvas.diagram = doc; canvas.render(); }, (moved) => {
    if (moved && snapshot() !== before) { undo.push(before); redo = []; }
    if (!moved && onClick) return onClick();
    drawProps(); updateBar();
  });
}

const centerIn = (b, s) => {
  const cx = b.x + b.w / 2, cy = b.y + b.h / 2;
  return cx >= s.x && cx <= s.x + s.w && cy >= s.y && cy <= s.y + s.h;
};

/** Élément sous la souris. Une forme ne masque pas celles qu'elle contient : la plus petite l'emporte. */
function hitAt(e) {
  const hit = e.target.closest('[data-kind]');
  if (hit?.dataset.kind !== 'shape') return hit;
  const top = shapeOf(hit.dataset.id);
  let best = hit, area = top.w * top.h;
  for (const n of document.elementsFromPoint(e.clientX, e.clientY)) {
    const g = n.closest('.shape'), s = g?.parentNode === hit.parentNode && shapeOf(g.dataset.id);
    if (s && s.w * s.h < area && centerIn(s, top)) { best = g; area = s.w * s.h; }
  }
  return best;
}

function down(e) {
  if (!doc) return false;
  if (e.button !== 0) return false;                       // molette / clic droit : déplacement de la vue
  svg.focus();
  e.preventDefault();
  const handle = e.target.closest('[data-handle]');
  if (handle) return dragHandle(e, handle.dataset), true;
  if (tool !== 'select' && tool !== 'link') return draw(e), true;

  const hit = hitAt(e), id = hit?.dataset.id;
  if (tool === 'link') {
    if (!hit || hit.dataset.kind === 'link') { linkFrom = ''; updateBar(); return false; }
    if (!linkFrom) { linkFrom = id; select([id]); }
    else if (linkFrom !== id) {
      const link = { id: newId('l'), from: linkFrom, to: id };
      change(() => (doc.links ||= []).push(link));
      setTool('select'); select([link.id]);
    }
    return true;
  }
  if (!hit) {
    if (!e.shiftKey) return false;                        // glisser le fond : la vue se déplace (moteur commun)
    return band(e), true;
  }
  const kind = hit.dataset.kind;
  if (e.shiftKey || e.ctrlKey) {
    const s = new Set(canvas.selection);
    s.has(id) ? s.delete(id) : s.add(id);
    select([...s]); return true;
  }
  if (!canvas.selection.has(id)) select([id]);
  if (kind !== 'link') moveSelection(e, id);
  return true;
}

function moveSelection(e, id) {
  const moving = new Set([...canvas.selection].filter((id) => canvas.boxes.has(id)));
  // un groupe emporte ce dont le centre est à l'intérieur
  for (const id of [...moving]) {
    const g = shapeOf(id);
    if (g?.type !== 'group') continue;
    for (const b of canvas.boxes.values()) if (b.w * b.h < g.w * g.h && centerIn(b, g)) moving.add(b.id);
  }
  const inner = canvas.links.filter((l) => moving.has(l.from) && moving.has(l.to) && l.points?.length).map((l) => l.id);
  dragEdit(e, (p) => {
    const ref = itemOf([...moving][0]);
    const dx = snapValue(ref.x + p.dx) - ref.x, dy = snapValue(ref.y + p.dy) - ref.y;
    for (const id of moving) { const it = itemOf(id); if (it) { it.x += dx; it.y += dy; } }
    for (const id of inner) doc.links.find((l) => l.id === id)?.points?.forEach((q) => { q.x += dx; q.y += dy; });
  }, () => select([id]));                                 // simple clic dans une sélection multiple : ne garder que cet élément
}

function dragHandle(e, { handle, id, index }) {
  if (handle === 'resize') {
    const s = shapeOf(id), w = s.w, h0 = s.h;
    dragEdit(e, (p) => { const t = shapeOf(id); t.w = Math.max(30, snapValue(w + p.dx)); t.h = Math.max(20, snapValue(h0 + p.dy)); });
  } else if (handle === 'width') {
    const fs = view().text / 100, w = canvas.boxes.get(id).w / fs;
    dragEdit(e, (p) => (tableOf(id).width = Math.max(60, snapValue(w + p.dx / fs))));
  } else if (handle === 'segment') {
    const pts = linkPoints(linkOf(id), canvas.boxes);
    dragEdit(e, (p) => (editLink(id).points = moveSegment(pts, +index, { x: snapValue(p.x), y: snapValue(p.y) })));
  } else if (handle === 'reset') {
    change(() => (editLink(id).points = null));
  } else if (handle === 'point') {
    dragEdit(e, (p) => (editLink(id).points[+index] = { x: snapValue(p.x), y: snapValue(p.y) }));
  }
}

function draw(e) {
  const type = tool, start = canvas.point(e), [dw, dh, text] = SHAPE_DEFAULTS[type];
  let rect = null;
  const overlay = () => svg.querySelector('.l-overlay');
  track(e, (p) => {
    rect = { x: Math.min(start.x, p.x), y: Math.min(start.y, p.y), width: Math.abs(p.dx), height: Math.abs(p.dy) };
    overlay().replaceChildren(el('rect', { class: 'draft', ...rect }));
  }, (moved) => {
    const r = moved && rect.width > 20 && rect.height > 12 ? rect : { x: start.x, y: start.y, width: dw, height: dh };
    const s = { id: newId('s'), type, x: snapValue(r.x), y: snapValue(r.y), w: snapValue(r.width), h: snapValue(r.height) };
    if (text) s.text = text;
    tool = 'select';
    change(() => (doc.shapes ||= []).push(s));
    select([s.id]);
    const field = props.querySelector('textarea'); if (field && text) field.select();
  });
}

function band(e) {
  const start = canvas.point(e);
  let r = null;
  track(e, (p) => {
    r = { x: Math.min(start.x, p.x), y: Math.min(start.y, p.y), width: Math.abs(p.dx), height: Math.abs(p.dy) };
    svg.querySelector('.l-overlay').replaceChildren(el('rect', { class: 'band', ...r }));
  }, () => {
    if (!r) return;
    select([...canvas.boxes.values()].filter((b) => b.x >= r.x && b.y >= r.y && b.x + b.w <= r.x + r.width && b.y + b.h <= r.y + r.height).map((b) => b.id));
  });
}

/** Poignées de la sélection (redimensionner, points de passage des liens). */
function drawOverlay() {
  const o = svg.querySelector('.l-overlay');
  if (!o || !doc) return;
  o.replaceChildren();
  if (canvas.selection.size !== 1) return;
  const id = [...canvas.selection][0], b = canvas.boxes.get(id);
  if (b?.kind === 'shape') o.append(el('rect', { class: 'handle resize', x: b.x + b.w - 5, y: b.y + b.h - 5, width: 10, height: 10, 'data-handle': 'resize', 'data-id': id }));
  else if (b && !b.square) o.append(el('rect', { class: 'handle width', x: b.x + b.w - 3, y: b.y + b.h / 2 - 9, width: 6, height: 18, rx: 2, 'data-handle': 'width', 'data-id': id }));
  const l = linkOf(id);
  if (!l || l.hidden) return;
  if (l.route !== 'ortho') {
    (l.points || []).forEach((p, i) => o.append(el('circle', { class: 'handle point', cx: p.x, cy: p.y, r: 5, 'data-handle': 'point', 'data-id': id, 'data-index': i })));
    return;
  }
  // tracé à angles droits : une poignée au milieu de chaque segment assez long
  const pts = linkPoints(l, canvas.boxes);
  for (let i = 0; i < pts.length - 1; i++) {
    const a = pts[i], b = pts[i + 1], vertical = Math.abs(a.x - b.x) < 0.5;
    if (Math.hypot(b.x - a.x, b.y - a.y) < 24) continue;
    o.append(el('circle', { class: 'handle seg ' + (vertical ? 'v' : 'h'), cx: (a.x + b.x) / 2, cy: (a.y + b.y) / 2, r: 4.5, 'data-handle': 'segment', 'data-id': id, 'data-index': i }));
  }
  if (l.points?.length) {
    const p = middle(pts);
    o.append(el('g', { class: 'reset', transform: `translate(${p.x + 16},${p.y - 16})`, 'data-handle': 'reset', 'data-id': id },
      el('title', {}, tx('editor.autoRoute')), el('circle', { r: 9 }), el('text', { y: 4.5, 'text-anchor': 'middle' }, '↻')));
  }
}

// double-clic : point de passage sur un lien (ou retrait), texte d'une forme
svg.addEventListener('dblclick', (e) => {
  if (!doc) return;
  const handle = e.target.closest('[data-handle="point"]');
  if (handle) { change(() => editLink(handle.dataset.id).points.splice(+handle.dataset.index, 1)); return; }
  const hit = e.target.closest('[data-kind]');
  if (hit?.dataset.kind === 'link') {
    const p = canvas.point(e), l = linkOf(hit.dataset.id), path = linkPoints({ ...l, route: 'straight' }, canvas.boxes);
    if (l.route === 'ortho') return;                      // angles droits : on glisse les segments
    let at = 0, best = 1e18;
    for (let i = 0; i < path.length - 1; i++) {
      const a = path[i], b = path[i + 1], len = (b.x - a.x) ** 2 + (b.y - a.y) ** 2 || 1;
      const t = Math.max(0, Math.min(1, ((p.x - a.x) * (b.x - a.x) + (p.y - a.y) * (b.y - a.y)) / len));
      const d = (a.x + t * (b.x - a.x) - p.x) ** 2 + (a.y + t * (b.y - a.y) - p.y) ** 2;
      if (d < best) { best = d; at = i; }
    }
    change(() => { const x = editLink(l.id); x.points ||= []; x.points.splice(at, 0, { x: snapValue(p.x), y: snapValue(p.y) }); });
    select([l.id]);
  } else if (hit?.dataset.kind === 'shape') props.querySelector('textarea')?.select();
});

// ---------------------------------------------------------------- actions

function removeSelection() {
  if (!doc || !canvas.selection.size) return;
  const ids = new Set(canvas.selection);
  change(() => {
    for (const id of ids) {
      const l = linkOf(id);
      if (l?.fk) editLink(id).hidden = true;              // la clé étrangère reste en base : le lien est seulement masqué ici
    }
    doc.tables = doc.tables.filter((t) => !ids.has(t.id));
    if (doc.shapes) doc.shapes = doc.shapes.filter((s) => !ids.has(s.id));
    if (doc.links) doc.links = doc.links.filter((l) => l.fk ? !ids.has(l.from) && !ids.has(l.to) : !ids.has(l.id) && !ids.has(l.from) && !ids.has(l.to));
    canvas.selection = new Set();
  });
}

function duplicate(source = null) {
  if (!doc) return;
  const src = source || shapes().filter((s) => canvas.selection.has(s.id));
  if (!src.length) return;
  const copies = src.map((s) => ({ ...JSON.parse(JSON.stringify(s)), id: newId('s'), x: s.x + 20, y: s.y + 20 }));
  change(() => (doc.shapes ||= []).push(...copies));
  select(copies.map((c) => c.id));
}

function align(how) {
  const ids = [...canvas.selection].filter((id) => canvas.boxes.has(id));
  if (ids.length < 2) return;
  const boxes = ids.map((id) => canvas.boxes.get(id));
  change(() => {
    if (how === 'left') { const x = Math.min(...boxes.map((b) => b.x)); ids.forEach((id) => (itemOf(id).x = x)); }
    if (how === 'top') { const y = Math.min(...boxes.map((b) => b.y)); ids.forEach((id) => (itemOf(id).y = y)); }
    if (how === 'hspace' || how === 'vspace') {
      const [p, s] = how === 'hspace' ? ['x', 'w'] : ['y', 'h'];
      const sorted = [...boxes].sort((a, b) => a[p] - b[p]), last = sorted[sorted.length - 1];
      const gap = (last[p] + last[s] - sorted[0][p] - sorted.reduce((n, b) => n + b[s], 0)) / (sorted.length - 1);
      let at = sorted[0][p];
      for (const b of sorted) { itemOf(b.id)[p] = Math.round(at); at += b[s] + gap; }
    }
  });
}

/** Ajoute des tables en colonnes, à droite de ce qui existe (ou au centre de la vue si le diagramme est vide). */
async function addTables(ids) {
  await loadTables(ids);
  const fresh = ids.filter((id) => !doc.tables.some((t) => t.id.toUpperCase() === id.toUpperCase()));
  if (!fresh.length) return;
  const b = bounds(canvas.boxes), empty = !canvas.boxes.size;
  let x = empty ? snapValue(canvas.vb[0] + 40) : snapValue(b.x + b.w + 60), y = empty ? snapValue(canvas.vb[1] + 40) : snapValue(b.y), top = y, colW = 0;
  change(() => {
    for (const id of fresh) {
      const t = tables.get(id.toUpperCase()), cols = Math.min(t.columns.filter((c) => c.kind !== 's').length, view().max || 999);
      const w = Math.max(200, Math.ceil(t.columns.reduce((m, c) => Math.max(m, c.code.length), t.code.length) * 6.6 + 26)), height = 30 + cols * 13;
      if (y > top && y + height > top + 900) { x += colW + 50; y = top; colW = 0; }
      doc.tables.push({ id: t.id, x, y, width: snapValue(w) });
      y += snapValue(height + 40); colW = Math.max(colW, w);
    }
  });
  const added = fresh.map((id) => tables.get(id.toUpperCase()).id);
  select(added);
  const [vx, vy, vw, vh] = canvas.vb;
  if (empty || added.some((id) => { const n = canvas.boxes.get(id); return n && (n.x < vx || n.y < vy || n.x + n.w > vx + vw || n.y + n.h > vy + vh); })) canvas.fit();
}

// ---------------------------------------------------------------- boîtes de dialogue

/** Popup à boutons libres (liste de tables, versions). */
function dialog(title, body, options) {
  Popup.fire({ title, html: h('div', { class: 'fm' }, ...body), showCancelButton: true, showConfirmButton: false, cancelButtonText: tx('common.close'), width: 640, ...options });
}

/** Liste à cocher ; renvoie les identifiants cochés. */
function checklist() {
  const box = h('div', { class: 'items' }), checked = new Set();
  return {
    box, checked,
    show(rows) {
      box.replaceChildren(...rows.map((r) => {
        const inside = doc.tables.some((t) => t.id === r.id);
        return h('label', { class: 'item' },
          h('input', { type: 'checkbox', disabled: inside, checked: inside || checked.has(r.id), onchange: (e) => (e.target.checked ? checked.add(r.id) : checked.delete(r.id)) }),
          h('b', {}, r.code), h('span', { class: 'meta' }, r.schema), h('span', { class: 'grow meta' }, r.label),
          r.dir && h('span', { class: 'meta' }, r.dir === 'up' ? tx('editor.referenced') : tx('editor.references')), inside && h('span', { class: 'meta' }, tx('editor.already')));
      }));
    },
  };
}

const addChecked = (pick) => ({ showConfirmButton: true, confirmButtonText: tx('common.add'), preConfirm: () => [...pick.checked] });
async function pickTables(title, body, pick, options) {
  const r = await Popup.fire({ title, html: h('div', { class: 'fm' }, ...body), showCancelButton: true, width: 640, ...addChecked(pick), ...options });
  if (r.isConfirmed) await addTables(r.value);
  return r;
}

const openAddTables = run(async () => {
  if (!doc) return;
  const pick = checklist(), count = h('span', { class: 'meta' });
  const schema = h('select', {}, h('option', { value: '' }, tx('common.allSchemas')), ...(await api('schemas')).map((s) => h('option', {}, s)));
  const q = h('input', { placeholder: tx('header.search'), autocomplete: 'off' });
  let timer, last = 0;
  const search = run(async () => {
    const n = ++last, r = await api(`tables?q=${encodeURIComponent(q.value)}&schema=${encodeURIComponent(schema.value)}`);
    if (n !== last) return;
    pick.show(r.items); count.textContent = r.total > r.items.length ? tx('editor.shownOf', r.items.length, r.total) : tx('common.tablesCount', r.total);
  });
  q.oninput = () => { clearTimeout(timer); timer = setTimeout(search, 200); };
  schema.onchange = search;
  search();
  const r = await pickTables(tx('editor.addTables'), [q, schema, pick.box, count], pick, { showDenyButton: true, denyButtonText: tx('common.newTable') + '…', denyButtonColor: '#64748b', didOpen: () => q.focus() });
  if (r.isDenied) await createTable(schema.value);
});

const openRelated = run(async () => {
  const from = selectedTables();
  if (!from.length) return;
  const rows = await api('related', 'POST', from), pick = checklist();
  const missing = rows.filter((r) => !doc.tables.some((t) => t.id === r.id));
  pick.show(missing);
  const all = h('button', { type: 'button', class: 'add', onclick: () => { missing.forEach((r) => pick.checked.add(r.id)); pick.show(missing); } }, tx('editor.checkAll'));
  await pickTables(tx('editor.relatedTitle2', missing.length), [all, pick.box], pick);
});

// ---------------------------------------------------------------- tables (création, modification, suppression)

/** Table créée depuis le diagramme : elle y est ajoutée. */
async function createTable(schema) {
  const id = await editTable(null, { schema });
  if (!id) return;
  $('model').textContent = tx('common.tablesCount', (await api('info')).tables);
  await addTables([id]);
  toast(tx('editor.tableCreated', id));
}

// Modifier ou supprimer une table réécrit les diagrammes enregistrés : on enregistre d'abord.
async function savedFirst() {
  if (!dirty()) return true;
  if (!(await ask(tx('editor.saveFirstTitle'), tx('editor.saveFirstText'), tx('common.save')))) return false;
  await save();
  return !dirty();
}

async function reopen() {
  const code = doc.code;
  tables.clear(); doc = null;
  $('model').textContent = tx('common.tablesCount', (await api('info')).tables);
  await loadList(); await open_(code);
}

const changeTable = run(async (id) => {
  if (!(await savedFirst())) return;
  const saved_ = await editTable(id);
  if (saved_) { await reopen(); toast(tx('editor.tableSaved', saved_)); }
});

const dropTable = run(async (id) => {
  if (!(await savedFirst())) return;
  if (await deleteTable(id)) { await reopen(); toast(tx('editor.tableDeleted', id)); }
});

// ---------------------------------------------------------------- diagrammes

const openNew = run(async (copyOf = null) => {
  if (!(await leave())) return;
  const values = await diagramForm({
    title: copyOf ? tx('editor.duplicateDiagram') : tx('common.newDiagram'), withCode: true, confirmButtonText: tx('common.create'), categories: list.map((d) => d.category),
    value: copyOf ? { ...copyOf, code: copyOf.code + tx('editor.copySuffix') } : { category: doc?.category },
    save: (v) => api(`diagrams/${encodeURIComponent(v.code)}?create=true`, 'PUT', { ...(copyOf ? JSON.parse(JSON.stringify(copyOf)) : { tables: [], view: { ...DEFAULT_VIEW } }), ...v }),
  });
  if (!values) return;
  doc = null; await loadList(); await open_(values.code);
});

const rename = run(async () => {
  if (dirty()) return toast(tx('editor.saveBeforeRename'), true);
  const to = await renameDiagram(doc.code);
  if (!to) return;
  doc = null; await loadList(); await open_(to);
});

const remove = run(async () => {
  if (!(await deleteDiagram(doc.code))) return;
  doc = null; saved = ''; undo = []; redo = []; canvas.selection = new Set(); location.hash = '';
  refresh(); await loadList();
});

const openVersions = run(async () => {
  if (!doc) return;
  const code = encodeURIComponent(doc.code), versions = await api(`diagrams/${code}/versions`);
  const comment = h('input', { placeholder: tx('editor.versionComment'), autocomplete: 'off' });
  const add = run(async () => {
    if (dirty()) await save();
    const v = await api(`diagrams/${code}/versions?comment=${encodeURIComponent(comment.value.trim())}`, 'POST');
    toast(tx('editor.versionSaved', v.version)); openVersions();
  });
  comment.onkeydown = (e) => { if (e.key === 'Enter') add(); };
  const rows = versions.map((v) => h('div', { class: 'item' },
    h('b', {}, v.version), h('span', { class: 'meta' }, new Date(v.date).toLocaleString(locale())), h('span', { class: 'grow' }, v.comment), h('span', { class: 'meta' }, tx('common.tablesCount', v.tables)),
    h('button', { type: 'button', title: tx('editor.restoreTitle'), onclick: run(async () => {
      const d = await api(`diagrams/${code}/versions/${encodeURIComponent(v.version)}`);
      await loadTables(d.tables.map((t) => t.id));
      Popup.close(); change(() => (doc = { ...d, code: doc.code })); canvas.fit(); toast(tx('editor.restored', v.version));
    }) }, tx('editor.restore')),
    h('button', { type: 'button', class: 'x', title: tx('editor.deleteVersion'), onclick: run(async () => {
      if (await ask(tx('editor.deleteVersionTitle', v.version), '', tx('common.delete'), true)) await api(`diagrams/${code}/versions/${encodeURIComponent(v.version)}`, 'DELETE');
      openVersions();
    }) }, '✕')));
  dialog(tx('editor.versionsOf', doc.code), [h('div', { class: 'row2' }, comment, h('button', { type: 'button', class: 'add', onclick: add }, tx('editor.saveVersion'))),
    h('div', { class: 'items' }, ...(rows.length ? rows : [h('div', { class: 'item meta' }, tx('editor.noVersion'))]))]);
});

// ---------------------------------------------------------------- panneau des propriétés

function field(label, ...inputs) { return [h('label', {}, label), ...inputs.flat()]; }
function choice(label, options, value, set) {
  return field(label, h('select', { onchange: (e) => change(() => set(e.target.value)) }, ...Object.entries(options).map(([v, t]) => h('option', { value: v, selected: v === value }, t))));
}
function textField(label, value, set, multi) {
  const i = h(multi ? 'textarea' : 'input', { autocomplete: 'off' });
  i.value = value || '';
  i.onchange = () => change(() => set(i.value));
  return field(label, i);
}
function swatches(value, set) {
  return [h('label', {}, tx('common.color')), h('div', { class: 'swatches' }, ...COLORS.map((c) => h('button', { type: 'button', class: (c ? 'c-' + c : '') + ((value || '') === c ? ' on' : ''), title: COLOR_NAMES[c], onclick: () => change(() => set(c || null)) })))];
}
const btn = (text, onclick, cls) => h('button', { type: 'button', class: cls, onclick }, text);

function drawProps() {
  if (!doc) return props.replaceChildren();
  const ids = [...canvas.selection];
  const out = ids.length > 1 ? manyProps(ids) : ids.length === 0 ? diagramProps() : linkOf(ids[0]) ? linkProps(linkOf(ids[0])) : shapeOf(ids[0]) ? shapeProps(shapeOf(ids[0])) : tableOf(ids[0]) ? tableProps(tableOf(ids[0])) : diagramProps();
  props.replaceChildren(...out.flat().filter(Boolean));
}

let tableQuery = '';
/** Tables du diagramme : recherche, clic pour centrer, œil pour masquer (la position est gardée). */
function tableList() {
  if (!doc.tables.length) return null;
  const rows = [...doc.tables].sort((a, b) => a.id.localeCompare(b.id)).map((t) => {
    const eye = btn(t.hidden ? '◌' : '👁', () => change(() => { if (t.hidden) delete t.hidden; else t.hidden = true; }));
    eye.title = t.hidden ? tx('common.show') : tx('common.hide');
    const row = h('div', { class: t.hidden ? 'off' : '' }, h('a', { title: t.id, onclick: () => { if (t.hidden) return; canvas.centerOn(t.id); select([t.id]); } }, t.id.split('.')[1]), eye);
    row.dataset.name = t.id.toLowerCase();
    return row;
  });
  const filter = () => rows.forEach((r) => (r.style.display = r.dataset.name.includes(tableQuery.toLowerCase()) ? '' : 'none'));
  const input = h('input', { placeholder: tx('common.filter'), value: tableQuery, oninput: (e) => { tableQuery = e.target.value; filter(); } });
  filter();
  return [h('h5', {}, tx('common.tables')), input, h('div', { class: 'tlist' }, ...rows)];
}

function diagramProps() {
  const hidden = (doc.links || []).filter((l) => l.fk && l.hidden);
  return [h('h4', {}, tx('common.diagram')),
    textField(tx('common.name'), doc.name, (v) => (doc.name = v)),
    field(tx('common.schema'), schemaSelect({ current: doc.category, auto: list.find((d) => d.code === doc.code)?.category, known: list.map((d) => d.category), onchange: (v) => change(() => (doc.category = v)) }).nodes),
    textField(tx('common.description'), doc.description, (v) => (doc.description = v.trim() || null), true),
    h('div', { class: 'meta' }, tx('editor.summary', doc.tables.length, canvas.links.filter((l) => !l.hidden).length, shapes().length)),
    h('div', { class: 'btns' }, btn(tx('editor.renameCode'), rename), btn(tx('common.duplicate') + '…', () => openNew(doc)), btn(tx('common.delete') + '…', remove, 'danger')),
    tableList(),
    hidden.length > 0 && [h('h5', {}, tx('editor.hiddenLinks', hidden.length)), ...hidden.map((l) => h('div', { class: 'btns' }, btn(tx('common.show'), () => change(() => delete l.hidden)), h('span', { class: 'meta' }, `${l.from.split('.')[1]} → ${l.to.split('.')[1]}`)))],
  ];
}

function tableProps(t) {
  const info = tables.get(t.id.toUpperCase());
  return [h('h4', {}, t.id), info?.label && h('div', { class: 'meta' }, info.label),
    h('label', { class: 'chk' }, h('input', { type: 'checkbox', checked: t.collapsed, onchange: (e) => change(() => (t.collapsed = e.target.checked)) }), tx('editor.collapse')),
    swatches(t.color, (v) => (t.color = v)),
    textField(tx('editor.width'), Math.round(t.width), (v) => (t.width = Math.max(60, +v || t.width))),
    h('div', { class: 'btns' }, btn(tx('editor.editTable'), () => changeTable(t.id)), btn(tx('editor.deleteTable'), () => dropTable(t.id), 'danger')),
    h('div', { class: 'btns' }, btn(tx('editor.addRelated'), openRelated), btn(tx('editor.linkFrom'), () => { tool = 'link'; linkFrom = t.id; updateBar(); }), btn(tx('common.remove'), removeSelection, 'danger')),
    info && [h('h5', {}, tx('editor.refs', info.fks.length)), ...info.fks.map((f) => h('div', { class: 'meta' }, '→ ' + f.parent))],
  ];
}

function shapeProps(s) {
  const names = Object.fromEntries(['group', 'rect', 'ellipse', 'note', 'text'].map((k) => [k, tx('shape.' + k)]));
  return [h('h4', {}, names[s.type] || s.type),
    textField(s.type === 'group' ? tx('editor.titleField') : tx('shape.text'), s.text, (v) => (s.text = v || null), true),
    choice(tx('editor.shape'), names, s.type, (v) => (s.type = v)),
    textField(tx('editor.textSize'), s.size || 0, (v) => (s.size = Math.max(0, +v || 0))),
    swatches(s.color, (v) => (s.color = v)),
    h('div', { class: 'btns' },
      btn(tx('common.duplicate'), () => duplicate()), btn(tx('editor.front'), () => change(() => doc.shapes.push(...doc.shapes.splice(doc.shapes.indexOf(s), 1)))),
      btn(tx('editor.back'), () => change(() => doc.shapes.unshift(...doc.shapes.splice(doc.shapes.indexOf(s), 1)))), btn(tx('common.delete'), removeSelection, 'danger')),
  ];
}

function linkProps(l) {
  const set = (key) => (v) => (editLink(l.id)[key] = v);
  const short = (id) => (shapeOf(id) ? shapeOf(id).text || shapeOf(id).type : id);
  return [h('h4', {}, l.fk ? tx('editor.fk') : tx('editor.virtualLink')), h('div', { class: 'meta' }, `${short(l.from)} → ${short(l.to)}`), l.fk && h('div', { class: 'meta' }, l.name),
    textField(tx('common.label'), l.label, (v) => (editLink(l.id).label = v || null)),
    choice(tx('editor.lineStyle'), LINE_STYLES, l.style, set('style')),
    choice(tx('editor.route'), ROUTES, l.route, set('route')),
    choice(tx('editor.startMarker'), MARKERS, l.start, set('start')),
    choice(tx('editor.endMarker'), MARKERS, l.end, set('end')),
    swatches(l.color, set('color')),
    h('div', { class: 'meta' }, l.route === 'ortho' ? tx('editor.orthoHelp') : tx('editor.pointsHelp')),
    h('div', { class: 'btns' },
      !l.fk && btn(tx('editor.reverse'), () => change(() => { const x = editLink(l.id); [x.from, x.to] = [x.to, x.from]; x.points?.reverse(); })),
      l.points?.length > 0 && btn(tx('editor.straighten'), () => change(() => (editLink(l.id).points = null))),
      l.fk && (doc.links || []).some((x) => x.id === l.id) && btn(tx('editor.reset'), () => change(() => doc.links.splice(doc.links.findIndex((x) => x.id === l.id), 1))),
      btn(l.fk ? tx('common.hide') : tx('common.delete'), removeSelection, 'danger')),
  ];
}

function manyProps(ids) {
  const items = ids.map(itemOf).filter(Boolean);
  return [h('h4', {}, tx('editor.items', ids.length)),
    swatches(null, (v) => items.forEach((i) => (i.color = v))),
    h('h5', {}, tx('editor.align')), h('div', { class: 'btns' }, btn(tx('editor.alignLeft'), () => align('left')), btn(tx('editor.alignTop'), () => align('top')), btn(tx('editor.distribute') + ' ↔', () => align('hspace')), btn(tx('editor.distribute') + ' ↕', () => align('vspace'))),
    h('div', { class: 'btns' }, selectedTables().length > 0 && btn(tx('editor.addRelated'), openRelated), btn(tx('common.remove'), removeSelection, 'danger')),
  ];
}

// ---------------------------------------------------------------- barre d'outils et clavier

$('filter').oninput = drawList;
$('bnew').onclick = () => openNew();
$('bnewtable').onclick = run(() => createTable(''));
$('breload').onclick = run(async () => {
  if (!(await leave())) return;
  await api('reload', 'POST'); tables.clear();
  const code = doc?.code; doc = null; await loadList();
  if (code && list.some((d) => d.code === code)) await open_(code); else refresh();
  toast(tx('editor.reloaded'));
});
$('bsave').onclick = save;
$('bundo').onclick = () => travel(undo, redo);
$('bredo').onclick = () => travel(redo, undo);
document.querySelectorAll('#tools button').forEach((b) => (b.onclick = () => setTool(b.dataset.tool)));
$('badd').onclick = openAddTables;
$('brelated').onclick = openRelated;
$('bdel').onclick = removeSelection;
$('bfit').onclick = () => canvas.fit();
$('bzin').onclick = () => canvas.zoom(0.8);
$('bzout').onclick = () => canvas.zoom(1.25);
$('bversions').onclick = openVersions;
$('bsvg').onclick = run(() => canvas.exportSvg(doc.code, '_content/Schemathena.Web/diagram.css'));
$('bpng').onclick = run(() => canvas.exportPng(doc.code, '_content/Schemathena.Web/diagram.css'));
$('bspread').onclick = () => {
  if (!doc) return;
  const pos = spread(doc, tables, { ...DEFAULT_VIEW, ...view() });
  change(() => {
    for (const t of doc.tables) Object.assign(t, pos.get(t.id));
    for (const l of doc.links || []) l.points = null;
  });
  canvas.fit();
};
for (const [id, key, read] of [['vtypes', 'types', (e) => e.checked], ['vkeys', 'keys', (e) => e.checked], ['vdata', 'data', (e) => e.checked], ['vlabels', 'labels', (e) => e.checked], ['vmax', 'max', (e) => +e.value], ['vtext', 'text', (e) => +e.value]])
  $(id).onchange = (e) => change(() => (doc.view = { ...view(), [key]: read(e.target) }));

addEventListener('keydown', (e) => {
  const ctrl = e.ctrlKey || e.metaKey, key = e.key.toLowerCase();
  if (ctrl && key === 's') { e.preventDefault(); document.activeElement?.blur(); return save(); }
  if (Popup.isVisible() || /^(input|textarea|select)$/i.test(document.activeElement?.tagName) && document.activeElement.type !== 'checkbox') return;
  if (!doc) return;
  if (ctrl && key === 'z') { e.preventDefault(); return e.shiftKey ? travel(redo, undo) : travel(undo, redo); }
  if (ctrl && key === 'y') { e.preventDefault(); return travel(redo, undo); }
  if (ctrl && key === 'a') { e.preventDefault(); return select([...canvas.boxes.keys()]); }
  if (ctrl && key === 'c') { clipboard = shapes().filter((s) => canvas.selection.has(s.id)); return; }
  if (ctrl && key === 'v') return clipboard?.length && duplicate(clipboard);
  if (ctrl && key === 'd') { e.preventDefault(); return duplicate(); }
  if (ctrl) return;
  if (key === 'delete' || key === 'backspace') { e.preventDefault(); return removeSelection(); }
  if (key === 'escape') { setTool('select'); return select([]); }
  const arrows = { arrowleft: [-1, 0], arrowright: [1, 0], arrowup: [0, -1], arrowdown: [0, 1] };
  if (arrows[key] && canvas.selection.size) {
    e.preventDefault();
    const step = e.shiftKey ? 1 : GRID;
    return change(() => [...canvas.selection].map(itemOf).filter(Boolean).forEach((i) => { i.x += arrows[key][0] * step; i.y += arrows[key][1] * step; }));
  }
  if (key === 'a') return openAddTables();
  const shortcut = { v: 'select', l: 'link', g: 'group', r: 'rect', e: 'ellipse', n: 'note', t: 'text' }[key];
  if (shortcut) setTool(shortcut);
});

// Liens et recherche de l'en-tête : popup de l'application. Fermeture de l'onglet : seul le navigateur peut avertir.
let quitting = false;
async function quit(go) {
  if (!(await leave())) return;
  quitting = true; go();
}
document.addEventListener('click', (e) => {
  const a = e.target.closest('a[href]');
  if (!a || !dirty() || a.target === '_blank' || a.hasAttribute('download') || e.ctrlKey || e.metaKey || e.shiftKey) return;
  e.preventDefault(); quit(() => (location.href = a.href));
});
document.addEventListener('submit', (e) => {
  if (!dirty() || !e.target.matches('header form')) return;
  e.preventDefault(); quit(() => e.target.submit());
});
addEventListener('beforeunload', (e) => { if (dirty() && !quitting) e.preventDefault(); });

// ---------------------------------------------------------------- démarrage

run(async () => {
  const info = await api('info');
  $('model').textContent = tx('common.tablesCount', info.tables);
  await loadList(); refresh();
  const code = decodeURIComponent(location.hash.slice(1));
  if (code && list.some((d) => d.code === code)) await open_(code);
})();
