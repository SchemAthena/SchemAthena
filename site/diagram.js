// Diagramme de l'accueil : trace les liens entre les tables et permet de déplacer celles-ci.
// Un lien va d'une colonne data-fk="TABLE" vers la clé primaire de cette table.
(() => {
  const board = document.querySelector('.board'), svg = board.querySelector('.links');
  const tables = [...board.querySelectorAll('.tbl')];
  const NS = 'http://www.w3.org/2000/svg', GAP = 26, R = 8;

  const links = [...board.querySelectorAll('[data-fk]')].map(fk => {
    const pk = board.querySelector(`#t-${fk.dataset.fk} .pk`);
    const g = svg.appendChild(document.createElementNS(NS, 'g'));
    const [line, ends, hit] = [0, 1, 2].map(() => g.appendChild(document.createElementNS(NS, 'path')));
    hit.setAttribute('class', 'hit');
    const light = on => [g, fk, pk].forEach(e => e.classList.toggle('on', on));
    for (const e of [hit, fk]) {
      e.addEventListener('pointerenter', () => light(true));
      e.addEventListener('pointerleave', () => light(false));
    }
    return { fk, pk, line, ends, hit };
  });

  function draw() {
    const o = board.getBoundingClientRect();
    const box = e => {
      const r = e.getBoundingClientRect();
      return { l: r.left - o.left, r: r.right - o.left, y: r.top - o.top + r.height / 2 };
    };
    for (const k of links) {
      const a = box(k.pk), b = box(k.fk);
      let sa, sb, mid; // côté de sortie de chaque table : 1 à droite, -1 à gauche
      if (b.l - a.r >= 2 * GAP) { sa = 1; sb = -1; mid = (a.r + b.l) / 2; }
      else if (a.l - b.r >= 2 * GAP) { sa = -1; sb = 1; mid = (a.l + b.r) / 2; }
      else if (Math.max(a.r, b.r) + GAP <= o.width) { sa = sb = 1; mid = Math.max(a.r, b.r) + GAP; }
      else { sa = sb = -1; mid = Math.min(a.l, b.l) - GAP; }
      const x1 = sa > 0 ? a.r : a.l, x2 = sb > 0 ? b.r : b.l;
      const dy = Math.sign(b.y - a.y), r = Math.min(R, Math.abs(b.y - a.y) / 2);
      const d = `M${x1} ${a.y}H${mid - sa * r}Q${mid} ${a.y} ${mid} ${a.y + dy * r}` +
        `V${b.y - dy * r}Q${mid} ${b.y} ${mid - sb * r} ${b.y}H${x2}`;
      k.line.setAttribute('d', d);
      k.hit.setAttribute('d', d);
      // une barre côté clé primaire, une patte d'oie côté clé étrangère
      k.ends.setAttribute('d', `M${x1 + sa * 8} ${a.y - 6}v12M${x2} ${b.y - 6}L${x2 + sb * 11} ${b.y}L${x2} ${b.y + 6}`);
    }
  }

  function move(t, x, y) {
    t.style.left = Math.max(0, Math.min(x, board.clientWidth - t.offsetWidth)) + 'px';
    t.style.top = Math.max(0, Math.min(y, board.clientHeight - t.offsetHeight)) + 'px';
    draw();
  }

  for (const t of tables) {
    const head = t.querySelector('b');
    let from = null;
    head.addEventListener('pointerdown', e => {
      if (e.button) return;
      head.setPointerCapture(e.pointerId);
      from = { x: t.offsetLeft - e.clientX, y: t.offsetTop - e.clientY };
      t.classList.add('held');
    });
    head.addEventListener('pointermove', e => from && move(t, from.x + e.clientX, from.y + e.clientY));
    head.addEventListener('lostpointercapture', () => { from = null; t.classList.remove('held'); });
    t.tabIndex = 0;
    t.addEventListener('keydown', e => {
      const d = { ArrowLeft: [-22, 0], ArrowRight: [22, 0], ArrowUp: [0, -22], ArrowDown: [0, 22] }[e.key];
      if (!d) return;
      e.preventDefault();
      move(t, t.offsetLeft + d[0], t.offsetTop + d[1]);
    });
  }

  let width = 0;
  new ResizeObserver(() => {
    if (board.clientWidth !== width) {
      width = board.clientWidth;
      for (const t of tables) t.style.left = t.style.top = '';
    }
    draw();
  }).observe(board);
  document.querySelector('.hint').hidden = false;
})();
