// Met à jour les paramètres de l'adresse (?cle=valeur) sans navigation ni nouvelle entrée d'historique.
window.ss = {
    showModal(dialog) { dialog.showModal(); },

    setQuery(params) {
        const u = new URL(location.href);
        for (const [k, v] of Object.entries(params)) {
            if (v === null || v === undefined || v === '') u.searchParams.delete(k); else u.searchParams.set(k, v);
        }
        const qs = u.searchParams.toString().replace(/%2C/gi, ',');   // virgules lisibles dans les listes (afficher=cles,donnees)
        history.replaceState(history.state, '', u.pathname + (qs ? '?' + qs : '') + u.hash);
    }
};

// Éditeur et administration : leurs styles ne sont pas ceux du site, un lien vers une autre page la charge donc en entier.
if (document.body.hasAttribute('data-tool')) document.addEventListener('click', (e) => {
    const a = e.target.closest?.('a[href]');
    if (!a || e.defaultPrevented || e.button || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey || (a.target && a.target !== '_self') || a.hasAttribute('download')) return;
    if (a.origin === location.origin && a.pathname === location.pathname) return;
    e.preventDefault(); e.stopPropagation();
    location.href = a.href;
}, true);
