// Diagramme en lecture seule dans le site : le composant Blazor envoie le contenu, le moteur commun le dessine.
import { Canvas, layout, spread, DEFAULT_VIEW } from './diagram-core.js';
import { t as tx } from './i18n.js';

const canvases = new WeakMap();
const get = (svg) => canvases.get(svg);

export function init(svg, dotNet) {
  const c = new Canvas(svg, {
    onSelect: (id) => dotNet.invokeMethodAsync('OnSelect', id),
    onOpen: (id) => dotNet.invokeMethodAsync('OnOpen', id),
  });
  c.follow = true;
  canvases.set(svg, c);
}
export function setData(svg, json, fit) {
  const c = get(svg), d = JSON.parse(json);
  if (!c) return;
  if (d.spread) {   // « Aérer » : positions recalculées pour l'affichage, rien n'est enregistré
    const tables = new Map(d.tables.map((t) => [t.id.toUpperCase(), t]));
    const pos = spread(d.diagram, tables, { ...DEFAULT_VIEW, ...d.view });
    for (const t of d.diagram.tables) Object.assign(t, pos.get(t.id));
    for (const l of d.diagram.links || []) l.points = null;
  }
  c.diagrams = new Map(d.diagrams.map((x) => [x.code.toUpperCase(), x]));
  c.setData(d.diagram, d.tables, d.view);
  if (fit) { c.scroll.clear(); c.fit(); }
}
// ---------------------------------------------------------------- graphe des dépendances d'une table

const GAP_X = 90, GAP_Y = 16, PER_COLUMN = 20;

export function initGraph(svg, dotNet) {
  const known = (id) => canvases.get(svg)?.known?.has(id);
  const open = (id) => { if (known(id)) dotNet.invokeMethodAsync('OnOpenTable', id); };
  const c = new Canvas(svg, {
    onClick: open,
    onRender: () => svg.querySelectorAll('.node').forEach((n) => {
      if (!known(n.dataset.id)) return;
      n.setAttribute('tabindex', '0'); n.setAttribute('role', 'link'); n.setAttribute('aria-label', n.dataset.id);
    }),
  });
  c.focusSelection = false;   // la table de départ est encadrée sans estomper les niveaux plus lointains
  c.maxScale = 1.3;
  canvases.set(svg, c);
  svg.addEventListener('keydown', (e) => { const n = e.target.closest?.('.node'); if (n && e.key === 'Enter') open(n.dataset.id); });
}

export function setGraph(svg, json) {
  const c = get(svg), g = JSON.parse(json);
  if (!c) return;
  const view = { ...DEFAULT_VIEW, keys: true, data: false, labels: true, types: false };
  const tables = new Map(g.tables.map((t) => [t.id.toUpperCase(), t]));
  const diagram = { tables: g.nodes.map((n) => ({ id: n.id, x: 0, y: 0, collapsed: !g.keys, plain: true, color: n.known ? null : 'gray' })), shapes: [] };
  c.known = new Set(g.nodes.filter((n) => n.known && n.id !== g.root).map((n) => n.id));
  placeLevels(g, diagram, layout(diagram, tables, view));
  c.hover = {}; c.scroll.clear();
  c.setData(diagram, g.tables, view);
  c.select([g.root]);
  c.fit();
}

// une colonne par niveau : à gauche ce que la table référence, à droite ce qui la référence
function placeLevels(g, diagram, boxes) {
  const place = new Map(diagram.tables.map((t) => [t.id, t])), centre = (id) => place.get(id).y + boxes.get(id).h / 2;
  const near = new Map(g.nodes.map((n) => [n.id, []])), byUpper = new Map(g.nodes.map((n) => [n.id.toUpperCase(), n.id]));
  for (const t of g.tables) for (const f of t.fks) {
    const a = byUpper.get(t.id.toUpperCase()), b = byUpper.get(f.parent.toUpperCase());
    if (a && b) { near.get(a).push(b); near.get(b).push(a); }
  }
  const level = new Map(g.nodes.map((n) => [n.id, n.level])), root = boxes.get(g.root);
  Object.assign(place.get(g.root), { x: -root.w / 2, y: -root.h / 2 });
  for (const side of [-1, 1]) {
    let edge = root.w / 2;
    for (let l = 1; ; l++) {
      const ids = g.nodes.filter((n) => n.level === side * l).map((n) => n.id);
      if (!ids.length) break;
      // même ordre que les tables voisines du niveau précédent : moins de liens qui se croisent
      const rank = new Map(ids.map((id) => { const p = near.get(id).filter((x) => level.get(x) === side * (l - 1)); return [id, p.reduce((s, x) => s + centre(x), 0) / (p.length || 1)]; }));
      ids.sort((a, b) => rank.get(a) - rank.get(b));
      const columns = Math.ceil(ids.length / PER_COLUMN), size = Math.ceil(ids.length / columns);
      let top = 0;
      for (let k = 0; k < columns; k++) {
        const part = ids.slice(k * size, (k + 1) * size), w = Math.max(...part.map((id) => boxes.get(id).w));
        let y = -(part.reduce((s, id) => s + boxes.get(id).h + GAP_Y, 0) - GAP_Y) / 2;
        top = Math.min(top, y);
        const x = side > 0 ? edge + GAP_X : -edge - GAP_X - w;
        for (const id of part) { const b = boxes.get(id); Object.assign(place.get(id), { x: side > 0 ? x : x + w - b.w, y }); y += b.h + GAP_Y; }
        if (l === 1 && k === 0) {
          const text = side > 0 ? tx('graph.down') + ' →' : '← ' + tx('graph.up'), tw = text.length * 7.2;
          diagram.shapes.push({ id: 'titre' + side, type: 'text', text, size: 12, x: side > 0 ? x : x + w - tw, y: top - 30, w: tw, h: 18 });
        }
        edge += GAP_X + w;
      }
    }
  }
}

export function setSelection(svg, id) { get(svg)?.select([id]); }
export function fit(svg) { get(svg)?.fit(); }
export function zoom(svg, f) { get(svg)?.zoom(f); }
export function centerOn(svg, id) { get(svg)?.centerOn(id); }
const css = () => new URL('_content/Schemathena.Web/diagram.css', document.baseURI).href;
export function exportSvg(svg, name) { return get(svg)?.exportSvg(name, css()); }
export function exportPng(svg, name) { return get(svg)?.exportPng(name, css()); }
