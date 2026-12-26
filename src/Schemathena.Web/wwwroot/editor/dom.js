// Petites aides du panneau des propriétés de l'éditeur.
import { t as tx } from '../i18n.js';

export function h(tag, attrs, ...children) {
  const e = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (k.startsWith('on')) e[k] = v;
    else if (v !== null && v !== undefined && v !== false) e.setAttribute(k, v === true ? '' : v);
  }
  e.append(...children.flat().filter((c) => c !== null && c !== undefined && c !== false).map((c) => (c instanceof Node ? c : String(c))));
  return e;
}

/** Schéma du diagramme ouvert (même règle que SchemaPicker.razor). onchange reçoit null tant qu'il suit les tables (auto). */
export function schemaSelect({ current, auto, known = [], onchange }) {
  const OTHER = '*other*';
  const names = [...new Set([...known, current, auto])].filter(Boolean).sort();
  const select = h('select', {}, !current && !auto && h('option', { value: '' }, tx('manage.schemaAuto')), names.map((n) => h('option', { value: n }, n)), h('option', { value: OTHER }, tx('manage.other')));
  select.value = current || auto || '';
  const other = h('input', { autocomplete: 'off', placeholder: tx('manage.schemaName') });
  other.hidden = true;
  const set = (v) => onchange(!v || (!current && v === auto) ? null : v);
  select.onchange = () => {
    other.hidden = select.value !== OTHER;
    if (other.hidden) set(select.value); else other.focus();
  };
  other.onchange = () => set(other.value.trim());
  return [select, other];
}
