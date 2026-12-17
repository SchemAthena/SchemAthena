// Textes traduits, servis par « texts.js » (window.SCHEMATHENA_TEXTS) selon la langue choisie.
// t('clé', a, b) : {0}, {1}… sont remplacés par a, b. Clé absente : la clé elle-même.
export const lang = () => window.SCHEMATHENA_LANG || document.documentElement.lang || 'fr';
export const locale = () => (lang() === 'en' ? 'en-GB' : 'fr-FR');
export function t(key, ...args) {
  const s = window.SCHEMATHENA_TEXTS?.[key] ?? key;
  return args.length ? s.replace(/\{(\d+)\}/g, (m, i) => (args[i] ?? '')) : s;
}
