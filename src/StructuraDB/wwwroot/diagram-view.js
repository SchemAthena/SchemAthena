// Diagramme en lecture seule dans le site : le composant Blazor envoie le contenu, le moteur commun le dessine.
import { Canvas, spread, DEFAULT_VIEW } from './diagram-core.js';

const canvases = new WeakMap();
const get = (svg) => canvases.get(svg);

export function init(svg, dotNet) {
  canvases.set(svg, new Canvas(svg, {
    onSelect: (id) => dotNet.invokeMethodAsync('OnSelect', id),
    onOpen: (id) => dotNet.invokeMethodAsync('OnOpen', id),
  }));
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
  c.setData(d.diagram, d.tables, d.view);
  if (fit) { c.scroll.clear(); c.fit(); }
}
export function setSelection(svg, id) { get(svg)?.select([id]); }
export function fit(svg) { get(svg)?.fit(); }
export function zoom(svg, f) { get(svg)?.zoom(f); }
export function centerOn(svg, id) { get(svg)?.centerOn(id); }
const css = () => new URL('_content/StructuraDB/diagram.css', document.baseURI).href;
export function exportSvg(svg, name) { return get(svg)?.exportSvg(name, css()); }
export function exportPng(svg, name) { return get(svg)?.exportPng(name, css()); }
