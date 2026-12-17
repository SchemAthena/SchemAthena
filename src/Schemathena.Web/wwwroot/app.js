// Met à jour les paramètres de l'adresse (?cle=valeur) sans navigation ni nouvelle entrée d'historique.
window.ss = {
    setQuery(params) {
        const u = new URL(location.href);
        for (const [k, v] of Object.entries(params)) {
            if (v === null || v === undefined || v === '') u.searchParams.delete(k); else u.searchParams.set(k, v);
        }
        const qs = u.searchParams.toString().replace(/%2C/gi, ',');   // virgules lisibles dans les listes (afficher=cles,donnees)
        history.replaceState(history.state, '', u.pathname + (qs ? '?' + qs : '') + u.hash);
    }
};
