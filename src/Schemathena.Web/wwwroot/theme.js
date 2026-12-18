// Thème clair, sombre ou automatique (réglage du système), mémorisé dans le navigateur.
// Chargé dans <head> avant les styles, sur toutes les pages : pas d'éclair de l'autre thème à l'ouverture.
(() => {
  const KEY = 'schemathena.theme', root = document.documentElement, system = matchMedia('(prefers-color-scheme: dark)');
  const valid = (v) => (v === 'light' || v === 'dark' ? v : 'auto');
  const read = () => { try { return valid(localStorage.getItem(KEY)); } catch { return 'auto'; } };   // stockage bloqué : automatique
  let choice = read();

  function apply() {
    root.dataset.themeChoice = choice;
    root.dataset.theme = choice === 'auto' ? (system.matches ? 'dark' : 'light') : choice;
    document.querySelectorAll('[data-set-theme]').forEach((b) => b.setAttribute('aria-pressed', b.dataset.setTheme === choice));
  }
  apply();
  document.addEventListener('DOMContentLoaded', apply);
  system.addEventListener('change', apply);
  window.addEventListener('storage', (e) => { if (e.key === KEY || e.key === null) { choice = read(); apply(); } });   // autre onglet

  // menus de l'en-tête (langue, thème) : un seul ouvert à la fois
  const close = (except) => document.querySelectorAll('header details[open]').forEach((d) => { if (d !== except) d.open = false; });
  document.addEventListener('click', (e) => {
    // changement de langue : revenir ensuite à la page en cours (adresse relative à <base>)
    const lang = e.target.closest?.('.lang a');
    if (lang && !lang.search) {
      const back = location.href.startsWith(document.baseURI) ? location.href.slice(document.baseURI.length) : '';
      lang.href = lang.getAttribute('href') + '?back=' + encodeURIComponent(back);
    }
    const b = e.target.closest?.('[data-set-theme]');
    if (b) {
      choice = valid(b.dataset.setTheme);
      try { localStorage.setItem(KEY, choice); } catch { /* le choix vaut pour cette page */ }
      apply();
    }
    close(b ? null : e.target.closest?.('header details'));
  });
  document.addEventListener('keydown', (e) => {
    const d = e.key === 'Escape' && document.querySelector('header details[open]');
    if (d) { d.open = false; d.querySelector('summary').focus(); }
  });
  // Blazor remplace l'en-tête au démarrage : l'état des boutons est remis à l'ouverture du menu
  document.addEventListener('toggle', (e) => { if (e.target.matches?.('details.theme')) apply(); }, true);
})();
