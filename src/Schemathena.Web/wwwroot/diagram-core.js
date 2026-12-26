// Moteur de dessin des diagrammes, commun au site (lecture seule) et à l'éditeur local : même code = même rendu.
import { t as tx } from './i18n.js';
const NS = 'http://www.w3.org/2000/svg';
export const SQUARE = 76;
export const COLORS = ['', 'blue', 'green', 'orange', 'red', 'purple', 'yellow', 'gray'];
export const MARKERS = Object.fromEntries(['none', 'arrow', 'open', 'dot', 'diamond', 'crow', 'one', 'zeromany'].map((k) => [k, tx('marker.' + k)]));
export const DEFAULT_VIEW = { keys: true, data: true, labels: false, types: true, max: 20, text: 100 };

export function el(tag, attrs, ...children) {
  const e = document.createElementNS(NS, tag);
  for (const [k, v] of Object.entries(attrs || {})) if (v !== null && v !== undefined && v !== false) e.setAttribute(k, v);
  for (const c of children) if (c !== null && c !== undefined) e.append(c);
  return e;
}
/** Adresse d'un lien web, seulement si elle est en http(s) : un modèle importé peut contenir n'importe quoi. */
export const webUrl = (s) => (/^https?:\/\/\S+$/i.test(s || '') ? s : '');
const cut = (s, n) => (n < 4 ? '' : s.length > n ? s.slice(0, n - 1) + '…' : s);

// code de table coupé en lignes de 9 caractères au plus (aux « _ » ou « . »), 3 lignes maximum
function squareLines(code) {
  const lines = [];
  for (const p of code.match(/[^_.]+[_.]?/g) || [code])
    if (lines.length && lines[lines.length - 1].length + p.length <= 9) lines[lines.length - 1] += p; else lines.push(p);
  return lines.map((l) => (l.length > 10 ? l.slice(0, 9) + '…' : l)).slice(0, 3);
}

// ---------------------------------------------------------------- géométrie

function majorSchema(items) {
  const n = new Map();
  items.forEach((i) => n.set(i.t.schema, (n.get(i.t.schema) || 0) + 1));
  return [...n.entries()].sort((a, b) => b[1] - a[1])[0]?.[0] || '';
}

/** Boîtes de toutes les tables et formes visibles : identifiant → {x, y, w, h, …}. */
export function layout(diagram, tables, view, scroll = new Map()) {
  const fs = view.text / 100, row = Math.round(16 * fs), hdr = Math.round((view.labels ? 34 : 22) * fs);
  const items = diagram.tables.filter((d) => !d.hidden).map((d) => ({ d, t: tables.get(d.id.toUpperCase()) })).filter((i) => i.t);
  const major = majorSchema(items), boxes = new Map();
  for (const { d, t } of items) {
    const disp = t.schema === major ? t.code : t.schema + '.' + t.code;
    if (!view.keys && !view.data) { boxes.set(d.id, { id: d.id, kind: 'table', d, t, disp, x: d.x, y: d.y, w: SQUARE, h: SQUARE, square: true }); continue; }
    const cols = d.collapsed ? [] : t.columns.filter((c) => (c.kind === 'k' && view.keys) || (c.kind === 'd' && view.data));
    const fkCols = new Set((t.fks || []).flatMap((f) => f.columns || []));
    const wide = (c) => 6.4 * c.code.length + (c.pk || fkCols.has(c.code) ? 14 : 0) + (c.comment ? 12 : 0) + (view.types ? 5.5 * shortType(c).length + (c.mandatory && !c.pk ? 18 : 0) + 14 : 0);
    let w = Math.max((d.width || 0) * fs, Math.ceil(fs * Math.max(6.6 * disp.length + 34, ...cols.map((c) => wide(c) + 22))));
    if (view.labels) w = Math.max(w, Math.floor(Math.min(240 * fs, 5.4 * fs * t.label.length + 16)));
    const vis = view.max > 0 ? Math.min(cols.length, view.max) : cols.length;
    const off = cols.length > vis ? Math.max(0, Math.min(cols.length - vis, scroll.get(d.id) || 0)) : 0;
    boxes.set(d.id, { id: d.id, kind: 'table', d, t, disp, cols, fkCols, x: d.x, y: d.y, w: Math.floor(w), h: hdr + (d.collapsed ? 0 : vis * row) + 4, hdr, row, vis, off, total: cols.length, fs });
  }
  for (const s of diagram.shapes || []) boxes.set(s.id, { id: s.id, kind: 'shape', s, x: s.x, y: s.y, w: s.w, h: s.type === 'legend' ? Math.max(s.h, legendHeight(s)) : s.h });
  return boxes;
}

const shortType = (c) => { const t = (c.type || '').toLowerCase(); return t.length > 16 ? t.slice(0, 15) + '…' : t; };

/** Liens à dessiner : ceux des clés étrangères (réglables) puis les liens ajoutés à la main. */
export function links(diagram, boxes) {
  const custom = new Map((diagram.links || []).map((l) => [l.id, l]));
  const byUpper = new Map([...boxes.keys()].map((k) => [k.toUpperCase(), k]));
  const out = [], seen = new Map();
  for (const b of boxes.values()) {
    if (b.kind !== 'table') continue;
    const pk = b.t.columns.filter((c) => c.pk).map((c) => c.code);
    for (const f of b.t.fks) {
      const to = byUpper.get(f.parent.toUpperCase());
      if (!to || to === b.id) continue;
      // plusieurs clés vers la même table : une ligne par clé ; la première garde l'identifiant historique
      const base = `fk:${b.id}>${to}`, n = (seen.get(base) || 0) + 1;
      seen.set(base, n);
      const id = n === 1 ? base : `${base}#${n}`;
      const cols = f.columns || [], parentCols = f.parentColumns || [];
      const required = cols.length > 0 && cols.every((c) => b.t.columns.find((x) => x.code === c)?.mandatory);
      const unique = cols.length > 0 && cols.length === pk.length && cols.every((c) => pk.includes(c));
      const own = custom.get(id) || (n > 1 ? { ...custom.get(base), points: null } : null);
      out.push({ style: 'solid', start: unique ? 'none' : 'zeromany', end: 'one', route: 'ortho', ...own, id, from: b.id, to, fk: true, name: f.name,
        fromCols: cols, toCols: parentCols, cardFrom: unique ? '0..1' : '0..*', cardTo: required ? '1' : '0..1' });
    }
  }
  for (const l of diagram.links || [])
    if (!l.fk && boxes.has(l.from) && boxes.has(l.to)) out.push({ style: 'dashed', start: 'none', end: 'arrow', route: 'ortho', ...l });
  return out;
}

const centre = (b) => ({ x: b.x + b.w / 2, y: b.y + b.h / 2 });
// point où le segment centre(a) → p sort du rectangle a
function border(a, p) {
  const c = centre(a), dx = p.x - c.x, dy = p.y - c.y;
  const s = Math.min(dx ? a.w / 2 / Math.abs(dx) : 1e9, dy ? a.h / 2 / Math.abs(dy) : 1e9, 1);
  return { x: c.x + dx * s, y: c.y + dy * s };
}

// hauteur d'accroche : la ligne de la colonne (bornée à la zone visible), sinon l'en-tête
function anchorY(b, col) {
  if (b.kind !== 'table' || b.square) return b.y + b.h / 2;
  const i = col ? b.cols.findIndex((c) => c.code === col) : -1;
  if (i < 0) return b.y + b.hdr / 2;
  const pos = i - b.off;
  if (pos < 0) return b.y + b.hdr;
  if (pos >= b.vis) return b.y + b.hdr + b.vis * b.row;
  return b.y + b.hdr + pos * b.row + b.row / 2;
}

/** Retire les points confondus ou alignés. */
export function simplify(pts) {
  const out = [];
  for (const p of pts) {
    const last = out[out.length - 1];
    if (last && Math.abs(last.x - p.x) < 0.5 && Math.abs(last.y - p.y) < 0.5) continue;
    const prev = out[out.length - 2];
    if (prev && ((Math.abs(prev.x - last.x) < 0.5 && Math.abs(last.x - p.x) < 0.5) || (Math.abs(prev.y - last.y) < 0.5 && Math.abs(last.y - p.y) < 0.5))) out.pop();
    out.push(p);
  }
  return out;
}

// tracé à angles droits : on part et on arrive à l'horizontale, à la hauteur des colonnes liées
function orthogonal(l, a, b) {
  const mid = l.points || [], ya = anchorY(a, l.fromCols?.[0]), yb = anchorY(b, l.toCols?.[0]);
  const ca = centre(a), cb = centre(b);
  if (mid.length) {
    const first = mid[0], last = mid[mid.length - 1];
    const A = { x: first.x >= ca.x ? a.x + a.w : a.x, y: ya }, B = { x: last.x >= cb.x ? b.x + b.w : b.x, y: yb };
    const out = [A];
    if (Math.abs(first.y - A.y) > 0.5 && Math.abs(first.x - A.x) > 0.5) out.push({ x: first.x, y: A.y });
    for (const q of mid) {
      const p = out[out.length - 1];
      if (out.length > 1 && Math.abs(p.x - q.x) > 0.5 && Math.abs(p.y - q.y) > 0.5) out.push({ x: q.x, y: p.y });
      out.push({ x: q.x, y: q.y });
    }
    const p = out[out.length - 1];
    if (Math.abs(p.y - B.y) > 0.5 && Math.abs(p.x - B.x) > 0.5) out.push({ x: p.x, y: B.y });
    out.push(B);
    return simplify(out);
  }
  const gap = 24;
  if (b.x >= a.x + a.w + gap || a.x >= b.x + b.w + gap) {        // côte à côte
    const right = b.x > a.x, x1 = right ? a.x + a.w : a.x, x2 = right ? b.x : b.x + b.w, mx = (x1 + x2) / 2;
    return simplify([{ x: x1, y: ya }, { x: mx, y: ya }, { x: mx, y: yb }, { x: x2, y: yb }]);
  }
  if (a.kind !== 'table' || b.kind !== 'table') {                // formes l'une au-dessus de l'autre
    const y1 = cb.y > ca.y ? a.y + a.h : a.y, y2 = cb.y > ca.y ? b.y : b.y + b.h, my = (y1 + y2) / 2;
    return simplify([{ x: ca.x, y: y1 }, { x: ca.x, y: my }, { x: cb.x, y: my }, { x: cb.x, y: y2 }]);
  }
  // tables l'une au-dessus de l'autre : on contourne par le côté le plus court
  const rx = Math.max(a.x + a.w, b.x + b.w) + gap, lx = Math.min(a.x, b.x) - gap;
  const right = (rx - (a.x + a.w)) + (rx - (b.x + b.w)) <= (a.x - lx) + (b.x - lx), x = right ? rx : lx;
  return simplify([{ x: right ? a.x + a.w : a.x, y: ya }, { x, y: ya }, { x, y: yb }, { x: right ? b.x + b.w : b.x, y: yb }]);
}

/** Points d'un lien : bord de départ, points de passage, bord d'arrivée. */
export function linkPoints(l, boxes) {
  const a = boxes.get(l.from), b = boxes.get(l.to), mid = l.points || [];
  if (l.route === 'ortho') return orthogonal(l, a, b);
  const first = mid[0] || centre(b), last = mid[mid.length - 1] || centre(a);
  return [border(a, first), ...mid, border(b, last)];
}

/** Nouveaux points de passage quand on glisse le segment i d'un tracé à angles droits jusqu'à la position p. */
export function moveSegment(pts, i, p) {
  const out = pts.map((q) => ({ x: q.x, y: q.y })), vertical = Math.abs(out[i].x - out[i + 1].x) < 0.5;
  // un bout attaché à une table ne bouge pas : on y ajoute un petit coude
  const stub = (end, next) => ({ x: end.x + (next.x >= end.x ? 16 : -16), y: end.y });
  if (i === out.length - 2) { const s2 = stub(out[i + 1], out[i]); out.splice(i + 1, 0, { ...s2 }, { ...s2 }); }
  if (i === 0) { const s1 = stub(out[0], out[1]); out.splice(1, 0, { ...s1 }, { ...s1 }); i += 2; }
  if (vertical) out[i].x = out[i + 1].x = p.x; else out[i].y = out[i + 1].y = p.y;
  return out.slice(1, -1);
}

function pathData(pts, route) {
  const f = (p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`;
  if (route === 'ortho') {   // angles arrondis
    let d = 'M' + f(pts[0]);
    for (let i = 1; i < pts.length - 1; i++) {
      const p = pts[i], to = (q) => { const len = Math.hypot(q.x - p.x, q.y - p.y) || 1, r = Math.min(8, len / 2); return { x: p.x + ((q.x - p.x) / len) * r, y: p.y + ((q.y - p.y) / len) * r }; };
      d += `L${f(to(pts[i - 1]))}Q${f(p)} ${f(to(pts[i + 1]))}`;
    }
    return d + 'L' + f(pts[pts.length - 1]);
  }
  if (route !== 'curve') return 'M' + pts.map(f).join('L');
  if (pts.length === 2) {
    const [a, b] = pts, h = Math.abs(b.x - a.x) > Math.abs(b.y - a.y), m = h ? (a.x + b.x) / 2 : (a.y + b.y) / 2;
    return h ? `M${f(a)}C${m},${a.y} ${m},${b.y} ${f(b)}` : `M${f(a)}C${a.x},${m} ${b.x},${m} ${f(b)}`;
  }
  let d = 'M' + f(pts[0]);
  for (let i = 1; i < pts.length - 1; i++) {
    const p = pts[i], n = pts[i + 1], end = i === pts.length - 2 ? n : { x: (p.x + n.x) / 2, y: (p.y + n.y) / 2 };
    d += `Q${f(p)} ${f(end)}`;
  }
  return d;
}

// bout de lien : forme dessinée « vers la droite », pointe en (0,0), puis tournée dans le sens du lien
function marker(kind, tip, from) {
  if (!kind || kind === 'none') return null;
  const ang = Math.atan2(tip.y - from.y, tip.x - from.x) * 180 / Math.PI;
  const shape = {
    arrow: () => el('path', { d: 'M0,0L-10,-4.5L-10,4.5Z', class: 'mk' }),
    open: () => el('path', { d: 'M-10,-5L0,0L-10,5', class: 'mk line' }),
    dot: () => el('circle', { cx: -4, cy: 0, r: 4, class: 'mk' }),
    diamond: () => el('path', { d: 'M0,0L-7,-4.5L-14,0L-7,4.5Z', class: 'mk' }),
    crow: () => el('path', { d: 'M0,-6L-11,0L0,6M-11,0L0,0', class: 'mk line' }),
    one: () => el('path', { d: 'M-8,-5.5V5.5', class: 'mk line' }),
    zeromany: () => el('g', {}, el('path', { d: 'M0,-5.5L-9,0L0,5.5M-9,0L0,0', class: 'mk line' }), el('circle', { cx: -12.5, cy: 0, r: 3.2, class: 'mk ring' })),
  }[kind];
  return shape ? el('g', { transform: `translate(${tip.x.toFixed(1)},${tip.y.toFixed(1)}) rotate(${ang.toFixed(1)})` }, shape()) : null;
}

export function middle(pts) {
  const seg = pts.slice(1).map((p, i) => Math.hypot(p.x - pts[i].x, p.y - pts[i].y));
  let half = seg.reduce((a, b) => a + b, 0) / 2;
  for (let i = 0; i < seg.length; i++) {
    if (half <= seg[i]) { const k = seg[i] ? half / seg[i] : 0; return { x: pts[i].x + (pts[i + 1].x - pts[i].x) * k, y: pts[i].y + (pts[i + 1].y - pts[i].y) * k }; }
    half -= seg[i];
  }
  return pts[0];
}

// ---------------------------------------------------------------- dessin

const colorClass = (c) => (c ? ' c-' + c : '');

function textBlock(text, x, y, size, attrs) {
  const t = el('text', { ...attrs, x, y, style: `font-size:${size}px` });
  String(text).split('\n').forEach((line, i) => t.append(el('tspan', { x, dy: i ? size * 1.3 : 0 }, line || ' ')));
  return t;
}

// couleurs expliquées par une légende, dans l'ordre de la palette
const legendRows = (s) => COLORS.filter((c) => c && s.labels?.[c]);
const legendHeight = (s) => 12 + (legendRows(s).length + (s.text ? 1 : 0)) * (s.size || 12) * 1.7;

function drawLegend(g, b, size) {
  const s = b.s, step = size * 1.7, max = Math.floor((s.w - size - 26) / (size * 0.56));
  g.append(el('rect', { class: 'sx', width: s.w, height: b.h, rx: 6 }));
  let y = 6 + step / 2;
  if (s.text) { g.append(el('text', { class: 'st title', x: 10, y: y + size / 3, style: `font-size:${size}px` }, cut(s.text.replace(/\n/g, ' '), max + 2))); y += step; }
  for (const c of legendRows(s)) {
    g.append(el('rect', { class: 'sw c-' + c, x: 10, y: y - size / 2, width: size, height: size, rx: 3 }), el('text', { class: 'st', x: size + 17, y: y + size / 3, style: `font-size:${size}px` }, cut(s.labels[c], max)));
    y += step;
  }
}

function drawDatabase(g, s, size) {
  const r = Math.min(12, s.h / 5), arc = (to, sweep, y) => `A${s.w / 2},${r} 0 0 ${sweep} ${to},${y}`;
  g.append(el('path', { class: 'sx', d: `M0,${r}${arc(s.w, 1, r)}V${s.h - r}${arc(0, 1, s.h - r)}Z` }), el('path', { class: 'sx lid', d: `M0,${r}${arc(s.w, 0, r)}` }));
  if (s.text) g.append(centered(s.text, s.w / 2, (s.h + r) / 2, size));
}

function drawActor(g, s, size) {
  const text = s.text ? s.text.split('\n').length * size * 1.3 + 4 : 0, h = Math.max(12, s.h - text);
  const r = Math.min(h * 0.22, s.w * 0.2), half = Math.min(s.w / 2, r * 2), top = 2 * r + 4, x = s.w / 2;
  g.append(el('rect', { class: 'area', width: s.w, height: s.h }), el('circle', { class: 'sx', cx: x, cy: r + 1, r }),
    el('path', { class: 'sx', d: `M${x - half},${h}A${half},${Math.max(1, h - top)} 0 0 1 ${x + half},${h}Z` }));
  if (s.text) g.append(textBlock(s.text, x, h + size + 2, size, { class: 'st', 'text-anchor': 'middle' }));
}

// lien vers un diagramme ou une page : icône, titre, puis ce vers quoi il mène
function drawTarget(g, s, size, diagrams) {
  const toDiagram = s.type === 'diagram', target = s.target || '', found = toDiagram ? diagrams.get(target.toUpperCase()) : webUrl(target);
  const page = target.replace(/^https?:\/\/(www\.)?/i, '').replace(/\/$/, '');
  const title = s.text?.replace(/\n/g, ' ') || (toDiagram ? target : page) || tx('shape.' + s.type);
  const sub = !target ? tx('shape.noTarget') : !found ? tx(toDiagram ? 'shape.missing' : 'editor.badUrl') : s.text ? (toDiagram ? target : page) : toDiagram ? found.name : '';
  const two = sub && sub !== title && s.h >= size * 2.8, mid = s.h / 2, room = s.w - 58, small = size * 0.85;
  if (!found) g.classList.add('missing');
  g.append(el('title', {}, [title, target].filter((x, i, all) => x && all.indexOf(x) === i).join('\n')), el('rect', { class: 'sx', width: s.w, height: s.h, rx: 8 }),
    icon(toDiagram ? 'diagram' : 'web', 11, mid - 8, 1.6), el('text', { class: 'st title', x: 35, y: two ? mid - size * 0.2 : mid + size / 3, style: `font-size:${size}px` }, cut(title, Math.floor(room / (size * 0.6)))));
  if (two) g.append(el('text', { class: 'st sub', x: 35, y: mid + size * 1.05, style: `font-size:${small}px` }, cut(sub, Math.floor(room / (small * 0.54)))));
  if (found) g.append(icon('out', s.w - 19, 8, 1));
}

const centered = (text, x, y, size) => textBlock(text, x, y - ((text.split('\n').length - 1) * size * 1.3) / 2 + size / 3, size, { class: 'st', 'text-anchor': 'middle' });

function drawShape(b, diagrams) {
  const s = b.s, g = el('g', { class: `shape ${s.type}${colorClass(s.color)}`, 'data-id': s.id, 'data-kind': 'shape', transform: `translate(${s.x},${s.y})` });
  const size = s.size || (s.type === 'group' ? 13 : s.type === 'text' ? 16 : 12);
  if (s.type === 'ellipse') {
    g.append(el('ellipse', { class: 'sx', cx: s.w / 2, cy: s.h / 2, rx: s.w / 2, ry: s.h / 2 }));
    if (s.text) g.append(centered(s.text, s.w / 2, s.h / 2, size));
  } else if (s.type === 'diagram' || s.type === 'url') {
    drawTarget(g, s, size, diagrams);
  } else if (s.type === 'database') {
    drawDatabase(g, s, size);
  } else if (s.type === 'actor') {
    drawActor(g, s, size);
  } else if (s.type === 'legend') {
    drawLegend(g, b, size);
  } else if (s.type === 'note') {
    g.append(el('path', { class: 'sx', d: `M0,0H${s.w - 12}L${s.w},12V${s.h}H0Z` }), el('path', { class: 'fold', d: `M${s.w - 12},0V12H${s.w}` }));
    if (s.text) g.append(textBlock(s.text, 9, size + 8, size, { class: 'st' }));
  } else if (s.type === 'text') {
    g.append(el('rect', { class: 'sx', width: s.w, height: s.h }));
    g.append(textBlock(s.text || 'Texte', 2, size, size, { class: 'st' }));
  } else {
    g.append(el('rect', { class: 'sx', width: s.w, height: s.h, rx: s.type === 'group' ? 12 : 4 }));
    if (s.text) g.append(textBlock(s.text, 12, size + 7, size, { class: 'st' }));
  }
  return g;
}

const ICONS = {
  key: 'M7 5.5a2.5 2.5 0 1 0-2.4 1.8L4 8H3v1H2v1H0V8.6L3 5.6A2.5 2.5 0 0 0 7 5.5Z',
  link: 'M4.2 5.8 5.8 4.2M4.6 3 5.8 1.8a1.7 1.7 0 0 1 2.4 2.4L7 5.4M5.4 7 4.2 8.2A1.7 1.7 0 0 1 1.8 5.8L3 4.6',
  note: 'M1 1h8v5.5L6.5 9H1ZM9 6.5H6.5V9',
  table: 'M1 1.5h8v7H1ZM1 4h8',
  diagram: 'M.8 1h3.7v2.8H.8ZM5.5 6.2h3.7V9H5.5ZM2.6 3.8v3.8h2.9',
  web: 'M5 .8a4.2 4.2 0 1 0 0 8.4a4.2 4.2 0 1 0 0-8.4M.8 5h8.4M5 .8c-2.3 2.4-2.3 6 0 8.4M5 .8c2.3 2.4 2.3 6 0 8.4',
  out: 'M4 1.5h4.5V6M8.5 1.5L2 8',
};
const icon = (name, x, y, fs, cls = '') => el('path', { class: `ic ${name}${cls}`, d: ICONS[name], transform: `translate(${x},${y}) scale(${fs})` });
// rectangle aux seuls coins du haut arrondis
const topRounded = (w, h, r) => `M0,${h}V${r}Q0,0 ${r},0H${w - r}Q${w},0 ${w},${r}V${h}Z`;

function drawTable(b, view, uid) {
  const t = b.t, fs = view.text / 100, S = (v) => Math.round(v * fs);
  const g = el('g', { class: `node${t.reference ? ' isref' : ''}${colorClass(b.d.color)}`, 'data-id': b.id, 'data-kind': 'table', 'data-total': b.total || 0, 'data-vis': b.vis || 0, 'data-row': b.row || 16, transform: `translate(${b.x},${b.y})` });
  const tip = el('title', {}, t.label + (t.reference ? ' ' + tx('diagram.referenceTable') : ''));
  if (b.square) {
    const ls = squareLines(b.disp), y0 = SQUARE / 2 - (ls.length - 1) * 6 + (view.labels && t.label ? -4 : 4);
    g.append(tip, el('rect', { class: 'bx', width: SQUARE, height: SQUARE, rx: 7 }), el('rect', { class: 'bh', width: SQUARE, height: SQUARE, rx: 7 }));
    ls.forEach((l, i) => g.append(el('text', { class: 'bt', 'text-anchor': 'middle', x: SQUARE / 2, y: y0 + i * 12 }, l)));
    if (view.labels && t.label) g.append(el('text', { class: 'lb inhead', 'text-anchor': 'middle', x: SQUARE / 2, y: SQUARE - 9 }, cut(t.label, 15)));
    return g;
  }
  g.append(el('rect', { class: 'bx', width: b.w, height: b.h, rx: 4 }), el('path', { class: 'bh', d: topRounded(b.w, b.hdr, 4) }));
  g.append(icon('table', S(7), S(6.5), fs, ' head'), el('text', { class: 'bt', x: S(22), y: S(15) }, (b.d.collapsed && !b.d.plain ? '▸ ' : '') + b.disp, tip));
  if (view.labels && t.label) g.append(el('text', { class: 'lb inhead', x: S(7), y: S(28) }, cut(t.label, Math.floor((b.w - 12) / (5.4 * fs)))));
  const over = b.total > b.vis, max = b.total - b.vis, off = b.off || 0;
  const cin = el('g', { transform: `translate(0,${-off * b.row})` });
  const right = b.w - (over ? 12 : 7);
  b.cols.forEach((c, i) => {
    const y = b.hdr + i * b.row, base = y + S(11.5), fk = b.fkCols.has(c.code);
    const row = el('g', { class: 'row', 'data-col': c.code });
    row.append(el('rect', { class: 'rb', x: 1, y, width: b.w - 2, height: b.row }));
    row.append(el('title', {}, [c.code, c.type + (c.mandatory ? ' NOT NULL' : ''), c.label, c.comment].filter(Boolean).join('\n')));
    row.append(el('text', { class: c.pk ? 'cn cp' : 'cn', x: S(7), y: base }, c.code));
    let x = S(7) + 6.4 * fs * c.code.length + S(4);
    if (c.pk) { row.append(icon('key', x, y + S(3), fs)); x += S(13); }
    else if (fk) { row.append(icon('link', x, y + S(3), fs)); x += S(13); }
    if (c.comment) row.append(icon('note', x, y + S(3), fs));
    if (view.types) {
      let tx = right;
      if (c.mandatory && !c.pk) { row.append(el('rect', { class: 'nnbg', x: tx - S(15), y: y + S(2.5), width: S(15), height: S(11), rx: 2 }), el('text', { class: 'nn', x: tx - S(7.5), y: y + S(10.8), 'text-anchor': 'middle' }, 'NN')); tx -= S(19); }
      row.append(el('text', { class: c.pk ? 'ty cp' : 'ty', x: tx, y: base, 'text-anchor': 'end' }, shortType(c)));
    }
    cin.append(row);
  });
  if (!over) { g.append(cin); return g; }
  const clip = uid + 'c' + b.id.replace(/[^A-Za-z0-9]/g, '_'), track = b.vis * b.row + 1, handle = Math.max(14, (track * b.vis) / b.total);
  g.append(el('clipPath', { id: clip }, el('rect', { x: 0, y: b.hdr, width: b.w, height: b.vis * b.row })), el('g', { 'clip-path': `url(#${clip})` }, cin));
  g.append(el('rect', { class: 'sbt', x: b.w - 7, y: b.hdr + 1, width: 5, height: track, rx: 2.5 }, el('title', {}, tx('diagram.scroll', b.total))));
  g.append(el('rect', { class: 'sbh', x: b.w - 7, y: b.hdr + 1 + ((track - handle) * off) / max, width: 5, height: handle, rx: 2.5 }));
  return g;
}

// cardinalité écrite près d'un bout, du côté d'où vient le lien
function card(text, tip, from) {
  if (!text) return null;
  const dx = Math.sign(from.x - tip.x) || 1;
  return el('text', { class: 'card', x: tip.x + dx * 8, y: tip.y - 7, 'text-anchor': dx > 0 ? 'start' : 'end' }, text);
}

function drawLink(l, boxes) {
  const pts = linkPoints(l, boxes), d = pathData(pts, l.route);
  const g = el('g', { class: `link ${l.style}${l.fk ? ' fk' : ' virtual'}${colorClass(l.color)}`, 'data-id': l.id, 'data-kind': 'link', 'data-from': l.from, 'data-to': l.to,
    'data-fromcols': (l.fromCols || []).join(','), 'data-tocols': (l.toCols || []).join(',') });
  g.append(el('title', {}, l.fk ? `${l.from} (${(l.fromCols || []).join(', ')}) → ${l.to} (${(l.toCols || []).join(', ')})\n${l.name}` : `${l.from} → ${l.to} (lien virtuel)`));
  g.append(el('path', { class: 'hit', d }), el('path', { class: 'ln', d }));
  const n = pts.length;
  for (const m of [marker(l.start, pts[0], pts[1]), marker(l.end, pts[n - 1], pts[n - 2]), card(l.cardFrom, pts[0], pts[1]), card(l.cardTo, pts[n - 1], pts[n - 2])]) if (m) g.append(m);
  const text = l.label || (l.fk ? l.name : '');
  if (text) {
    const p = middle(pts), w = text.length * 6 + 10, cls = l.label ? '' : ' auto';   // le nom de la clé n'apparaît qu'au survol
    g.append(el('rect', { class: 'lbg' + cls, x: p.x - w / 2, y: p.y - 8, width: w, height: 16, rx: 4 }), el('text', { class: 'lt' + cls, x: p.x, y: p.y + 3.5, 'text-anchor': 'middle' }, text));
  }
  return g;
}

let serial = 0;
/** Redessine tout le diagramme dans le svg. Renvoie les boîtes et les liens (pour la souris).
    diagrams : diagrammes connus, CODE → {name, url}. follow : les éléments qui mènent ailleurs sont de vrais liens (consultation). */
export function render(svg, diagram, tables, view, scroll = new Map(), { diagrams = new Map(), follow = false } = {}) {
  const uid = svg.dataset.uid || (svg.dataset.uid = 'd' + ++serial);
  const boxes = layout(diagram, tables, view, scroll), ls = links(diagram, boxes);
  const layer = (cls, items) => el('g', { class: cls }, ...items);
  const shapes = [...boxes.values()].filter((b) => b.kind === 'shape');
  const of = (...types) => shapes.filter((b) => types.includes(b.s.type)).map((b) => {
    const g = drawShape(b, diagrams), s = b.s;
    if (!follow) return g;
    if (s.type === 'url' && webUrl(s.target)) return el('a', { href: s.target, target: '_blank', rel: 'noopener noreferrer' }, g);
    const url = s.type === 'diagram' && diagrams.get((s.target || '').toUpperCase())?.url;
    return url ? el('a', { href: url }, g) : g;
  });
  svg.classList.add('dgc');
  svg.style.setProperty('--fs', (10.5 * view.text) / 100 + 'px');
  svg.style.setProperty('--fs3', (9 * view.text) / 100 + 'px');
  svg.style.setProperty('--fs2', (9.5 * view.text) / 100 + 'px');
  svg.replaceChildren(
    layer('l-groups', of('group')), layer('l-shapes', of('rect', 'ellipse', 'database', 'actor')),
    layer('l-links', ls.filter((l) => !l.hidden).map((l) => drawLink(l, boxes))),
    layer('l-tables', [...boxes.values()].filter((b) => b.kind === 'table').map((b) => drawTable(b, view, uid))),
    layer('l-notes', of('note', 'text', 'legend', 'diagram', 'url')), el('g', { class: 'l-overlay' }));
  return { boxes, links: ls };
}

export function bounds(boxes, ls = []) {
  const all = [...boxes.values()];
  ls.forEach((l) => (l.points || []).forEach((p) => all.push({ x: p.x, y: p.y, w: 0, h: 0 })));
  if (!all.length) return { x: 0, y: 0, w: 800, h: 500 };
  const x = Math.min(...all.map((b) => b.x)), y = Math.min(...all.map((b) => b.y));
  return { x, y, w: Math.max(...all.map((b) => b.x + b.w)) - x, h: Math.max(...all.map((b) => b.y + b.h)) - y };
}

/** Écarte les tables qui se chevauchent : renvoie les nouvelles positions (identifiant → {x, y}). */
export function spread(diagram, tables, view, margin = 36) {
  const boxes = [...layout(diagram, tables, view).values()].filter((b) => b.kind === 'table').map((b) => ({ id: b.id, x: b.x, y: b.y, w: b.w, h: b.h }));
  for (let pass = 0; pass < 400; pass++) {
    let moved = false;
    for (let i = 0; i < boxes.length; i++) for (let j = i + 1; j < boxes.length; j++) {
      const a = boxes[i], b = boxes[j];
      const ox = Math.min(a.x + a.w, b.x + b.w) - Math.max(a.x, b.x) + margin, oy = Math.min(a.y + a.h, b.y + b.h) - Math.max(a.y, b.y) + margin;
      if (ox <= 0.5 || oy <= 0.5) continue;
      moved = true;
      // on écarte selon l'axe qui demande le moins de déplacement
      const axis = ox / (a.w + b.w) < oy / (a.h + b.h) ? 'x' : 'y', size = axis === 'x' ? 'w' : 'h', half = (axis === 'x' ? ox : oy) / 2;
      const dir = a[axis] + a[size] / 2 <= b[axis] + b[size] / 2 ? 1 : -1;
      a[axis] -= dir * half; b[axis] += dir * half;
    }
    if (!moved) break;
  }
  return new Map(boxes.map((b) => [b.id, { x: Math.round(b.x / 10) * 10, y: Math.round(b.y / 10) * 10 }]));
}

function download(name, blob) {
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob); a.download = name; document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(a.href), 2000);
}

// ---------------------------------------------------------------- vue : zoom, déplacement, survol

/** Vue d'un diagramme dans un <svg>. handlers : onSelect(id), onOpen(id), onClick(id) (remplace la sélection), onDown(événement) → true si traité. */
export class Canvas {
  constructor(svg, handlers = {}) {
    this.svg = svg; this.h = handlers; this.view = { ...DEFAULT_VIEW }; this.tables = new Map(); this.diagram = { tables: [] };
    this.scroll = new Map(); this.selection = new Set(); this.hover = {}; this.boxes = new Map(); this.links = [];
    this.vb = [0, 0, 1000, 600];
    this.diagrams = new Map(); this.follow = false;   // voir render()
    this.maxScale = 0;   // grossissement maximum de « Ajuster », 0 = sans limite
    this.focusSelection = !handlers.onDown;   // en lecture, la table sélectionnée reste mise en évidence ; en édition, seulement au survol
    this.bind();
  }

  setData(diagram, tables, view) {
    this.diagram = diagram;
    if (tables) this.tables = new Map(tables.map((t) => [t.id.toUpperCase(), t]));
    if (view) this.view = { ...DEFAULT_VIEW, ...view };
    this.render();
  }

  render() {
    const r = render(this.svg, this.diagram, this.tables, this.view, this.scroll, { diagrams: this.diagrams, follow: this.follow });
    this.boxes = r.boxes; this.links = r.links;
    this.applyViewBox(); this.applyFocus(); this.h.onRender?.();
  }

  applyViewBox() { this.svg.setAttribute('viewBox', this.vb.map((x) => x.toFixed(1)).join(' ')); }
  point(e) { return new DOMPoint(e.clientX, e.clientY).matrixTransform(this.svg.getScreenCTM().inverse()); }
  scale() { return this.svg.getScreenCTM()?.a || 1; }

  fit() {
    const b = bounds(this.boxes, this.links);
    let x = b.x - 20, y = b.y - 20, w = b.w + 40, h = b.h + 40;
    const r = this.svg.getBoundingClientRect();
    if (this.maxScale && r.width > 0) { const nw = Math.max(w, r.width / this.maxScale); x -= (nw - w) / 2; w = nw; }
    // le cadre prend la forme de la zone d'affichage et le diagramme y est centré
    if (r.width > 0 && r.height > 0) {
      const a = r.width / r.height;
      if (w / h < a) { const nw = h * a; x -= (nw - w) / 2; w = nw; } else { const nh = w / a; y -= (nh - h) / 2; h = nh; }
    }
    this.vb = [x, y, w, h]; this.applyViewBox();
  }

  zoom(f, at) {
    const [x, y, w, h] = this.vb, p = at || { x: x + w / 2, y: y + h / 2 };
    this.vb = [p.x - (p.x - x) * f, p.y - (p.y - y) * f, w * f, h * f]; this.applyViewBox();
  }

  centerOn(id) {
    const b = this.boxes.get(id); if (!b) return;
    this.vb = [b.x + b.w / 2 - this.vb[2] / 2, b.y + b.h / 2 - this.vb[3] / 2, this.vb[2], this.vb[3]]; this.applyViewBox();
  }

  select(ids) { this.selection = new Set(ids.filter(Boolean)); this.applyFocus(); }

  // survol d'un lien ou d'une colonne liée, sinon table survolée (ou sélectionnée) et ses liens ; le reste est estompé.
  // up = ce qu'elle référence, down = ce qui la référence
  applyFocus() {
    const svg = this.svg, h = this.hover;
    const id = h.node || (!h.link && this.focusSelection && this.selection.size === 1 ? [...this.selection][0] : '');
    svg.querySelectorAll('[data-id]').forEach((e) => { e.classList.toggle('sel', this.selection.has(e.dataset.id)); e.removeAttribute('data-hot'); });
    svg.querySelectorAll('.row.hl').forEach((e) => e.classList.remove('hl'));
    const all = [...svg.querySelectorAll('.link')], nodes = new Map([...svg.querySelectorAll('.node')].map((n) => [n.dataset.id, n]));
    const mark = (l, way) => {
      l.setAttribute('data-hot', way);
      for (const [node, cols] of [[l.dataset.from, l.dataset.fromcols], [l.dataset.to, l.dataset.tocols]])
        for (const c of (cols || '').split(',')) if (c) nodes.get(node)?.querySelector(`.row[data-col="${CSS.escape(c)}"]`)?.classList.add('hl');
    };
    const role = new Map();
    let picked = h.link ? all.filter((l) => l.dataset.id === h.link) : [];
    if (!picked.length && h.col && h.node) picked = all.filter((l) => (l.dataset.from === h.node && l.dataset.fromcols.split(',').includes(h.col)) || (l.dataset.to === h.node && l.dataset.tocols.split(',').includes(h.col)));
    if (picked.length) {
      for (const l of picked) { mark(l, 'one'); role.set(l.dataset.from, 'self'); role.set(l.dataset.to, 'self'); }
    } else {
      if (!id || !this.boxes.has(id)) { svg.removeAttribute('data-focus'); return; }
      role.set(id, 'self');
      for (const l of all) {
        const up = l.dataset.from === id, down = l.dataset.to === id;
        if (!up && !down) continue;
        mark(l, up ? 'up' : 'down');
        const other = up ? l.dataset.to : l.dataset.from;
        if (!role.has(other)) role.set(other, up ? 'up' : 'down');
      }
    }
    svg.setAttribute('data-focus', '1');
    for (const [n, r] of role) nodes.get(n)?.setAttribute('data-hot', r);
    // un lien sélectionné garde ses colonnes en évidence
    for (const l of all) if (this.selection.has(l.dataset.id)) mark(l, l.getAttribute('data-hot') || 'one');
  }

  bind() {
    const svg = this.svg;
    let drag = null, bar = null;
    svg.addEventListener('wheel', (e) => {
      e.preventDefault();
      // molette sur une table qui a plus de colonnes que le maximum affiché : elle défile (Ctrl + molette = zoom)
      const n = e.target.closest?.('.node');
      if (n && !e.ctrlKey && +n.dataset.total > +n.dataset.vis) {
        this.scrollTo(n.dataset.id, (this.scroll.get(n.dataset.id) || 0) + Math.sign(e.deltaY) * Math.max(1, Math.round(Math.min(4, Math.abs(e.deltaY) / 40))));
        return;
      }
      this.zoom(e.deltaY < 0 ? 0.85 : 1 / 0.85, this.point(e));
    }, { passive: false });

    // glisser la vue en partant d'un lien ne l'ouvre pas (detail = 0 : touche Entrée)
    let dragged = false;
    svg.addEventListener('click', (e) => { if (dragged && e.detail && e.target.closest('a')) { e.preventDefault(); e.stopPropagation(); } }, true);

    svg.addEventListener('mousedown', (e) => {
      dragged = false;
      if (e.button === 0 && e.target.classList?.contains('sbh')) {
        const n = e.target.closest('.node'), id = n.dataset.id, total = +n.dataset.total, vis = +n.dataset.vis;
        const track = +n.querySelector('.sbt').getAttribute('height') - +e.target.getAttribute('height');
        bar = { id, y: e.clientY, off: this.scroll.get(id) || 0, track, max: total - vis };
        e.preventDefault(); return;
      }
      if (this.h.onDown?.(e)) return;
      if (e.button !== 0 && e.button !== 1) return;
      e.preventDefault();
      const id = e.target.closest('.node')?.dataset.id || '';
      drag = { id, x: e.clientX, y: e.clientY, moved: false };
      if (id && !this.h.onDown && !this.h.onClick) { this.select([id]); this.h.onSelect?.(id); }
    });

    svg.addEventListener('dblclick', (e) => { const n = e.target.closest('.node'); if (n) this.h.onOpen?.(n.dataset.id); });
    svg.addEventListener('mouseover', (e) => {
      if (drag || this.busy || e.target.closest?.('[data-handle]')) return;
      const node = e.target.closest?.('.node')?.dataset.id || '';
      const h = { node, col: node ? e.target.closest('.row')?.dataset.col || '' : '', link: e.target.closest?.('.link')?.dataset.id || '' };
      if (h.node !== (this.hover.node || '') || h.col !== (this.hover.col || '') || h.link !== (this.hover.link || '')) { this.hover = h; this.applyFocus(); }
    });
    svg.addEventListener('mouseleave', () => { if (this.busy) return; this.hover = {}; this.applyFocus(); });

    window.addEventListener('mousemove', (e) => {
      if (!svg.isConnected) return;
      if (bar) { const dy = (e.clientY - bar.y) / this.scale(); this.scrollTo(bar.id, bar.off + (bar.track > 0 ? (dy / bar.track) * bar.max : 0)); return; }
      if (!drag) return;
      const k = this.scale();
      if (Math.abs(e.clientX - drag.x) + Math.abs(e.clientY - drag.y) > 2) drag.moved = true;
      this.vb[0] -= (e.clientX - drag.x) / k; this.vb[1] -= (e.clientY - drag.y) / k; drag.x = e.clientX; drag.y = e.clientY;
      this.applyViewBox();
    });
    window.addEventListener('mouseup', () => {
      if (bar) { bar = null; return; }
      const d = drag; drag = null;
      if (d) dragged = d.moved;
      if (d && !d.moved && this.h.onClick) { if (d.id && svg.isConnected) this.h.onClick(d.id); return; }
      if (d && !d.id && !d.moved && svg.isConnected) { this.select([]); this.h.onSelect?.(''); }   // clic dans le vide : désélection
    });
  }

  scrollTo(id, off) {
    const b = this.boxes.get(id); if (!b) return;
    this.scroll.set(id, Math.max(0, Math.min(b.total - b.vis, Math.round(off))));
    this.render();
  }

  /** Le diagramme entier en SVG autonome (styles inclus), indépendant du zoom et de la sélection. */
  async toSvg(cssUrl) {
    const b = bounds(this.boxes, this.links), c = this.svg.cloneNode(true), width = Math.ceil(b.w + 40), height = Math.ceil(b.h + 40);
    c.removeAttribute('data-focus'); c.removeAttribute('tabindex'); c.removeAttribute('id'); c.setAttribute('class', 'dgc');
    c.querySelector('.l-overlay')?.remove();
    c.querySelectorAll('a:not([target])').forEach((a) => a.removeAttribute('href'));   // un lien vers le site ne mène nulle part hors de lui
    c.querySelectorAll('[data-hot]').forEach((e) => e.removeAttribute('data-hot'));
    c.querySelectorAll('.sel').forEach((e) => e.classList.remove('sel'));
    c.querySelectorAll('.hl').forEach((e) => e.classList.remove('hl'));
    c.setAttribute('viewBox', `${b.x - 20} ${b.y - 20} ${width} ${height}`);
    c.setAttribute('width', width); c.setAttribute('height', height);
    c.prepend(el('style', {}, await (await fetch(cssUrl)).text()));
    return { text: new XMLSerializer().serializeToString(c), width, height };
  }

  async exportSvg(name, cssUrl) {
    download(name + '.svg', new Blob([(await this.toSvg(cssUrl)).text], { type: 'image/svg+xml' }));
  }

  /** Image PNG à 2× (réduite pour les très grands diagrammes, les navigateurs limitant la taille des images). */
  async exportPng(name, cssUrl) {
    const { text, width, height } = await this.toSvg(cssUrl);
    const img = new Image();
    img.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(text);
    await img.decode();
    const k = Math.min(2, 16000 / width, 16000 / height, Math.sqrt(1.2e8 / (width * height)));
    const canvas = Object.assign(document.createElement('canvas'), { width: Math.round(width * k), height: Math.round(height * k) });
    const g = canvas.getContext('2d');
    g.fillStyle = '#fff'; g.fillRect(0, 0, canvas.width, canvas.height);
    g.drawImage(img, 0, 0, canvas.width, canvas.height);
    const blob = await new Promise((r) => canvas.toBlob(r, 'image/png'));
    if (!blob) throw new Error('Image trop grande : utilisez l’export SVG.');
    download(name + '.png', blob);
  }
}
