// liga a tela do preview ao programa (window.ZL vem do programa)
(() => {
  const host = window.chrome.webview, send = (type, more) => host.postMessage({ type, ...more });
  Object.assign(D, {
    'Procurando…': ['Checking…', 'Buscando…'],
    'Versão nova disponível:': ['New version available:', 'Nueva versión disponible:'],
    'Atualizar agora': ['Update now', 'Actualizar ahora'],
    'Você está na versão mais recente.': ['You are on the latest version.', 'Tienes la versión más reciente.'],
    'Não foi possível procurar agora. Verifique a internet e tente de novo.': ['Could not check right now. Check your internet and try again.', 'No se pudo buscar ahora. Revisa internet e inténtalo de nuevo.'],
    'Fechar': ['Close', 'Cerrar'],
    'Aperte o atalho…': ['Press the keys…', 'Pulsa las teclas…'],
    'Use Ctrl ou Alt junto com essa tecla.': ['Combine this key with Ctrl or Alt.', 'Combina esta tecla con Ctrl o Alt.']
  });

  // a tela começa com o que está salvo
  data.splice(0, data.length, ...ZL.shortcuts);
  let saved = JSON.stringify(data);
  const base = draw;
  draw = function () {
    base();
    const now = JSON.stringify(data);
    if (now !== saved) { saved = now; send('save', { shortcuts: data }); }
  };
  $('#q').oninput = draw;

  // pausa: quem manda é o programa (botão ou Ctrl+Alt+K)
  function showPaused(v) {
    paused = v;
    $('#win').classList.toggle('paused', v);
    $('#st').textContent = tr(v ? 'Pausado' : 'Ativo');
    $('#pause').textContent = tr(v ? 'Retomar' : 'Pausar');
  }
  $('#pause').onclick = () => send('pause');

  // o campo de teste usa o motor de verdade
  $('#tst').onkeydown = null;

  document.querySelectorAll('.lang button').forEach(b => b.onclick = () => { setLang(b.dataset.l); send('lang', { value: b.dataset.l }); });

  bMin.onclick = () => send('min');
  bMax.onclick = () => send('max');
  bX.onclick = () => send('close');
  $('.tb').ondblclick = null;

  // configurações (o X sempre vai para a bandeja, então essa chave não existe no programa)
  const [auto, toTray] = document.querySelectorAll('#config input[type=checkbox]');
  toTray.closest('.row').remove();
  auto.checked = ZL.autostart;
  auto.onchange = () => send('autostart', { value: auto.checked });
  const [imp, exp] = document.querySelectorAll('#config .bar button');
  imp.onclick = () => send('import');
  exp.onclick = () => send('export');

  // tecla de pausa: clica, aperta a tecla ou a combinação (Esc cancela)
  const old = document.querySelector('#config .k'), keyBtn = el('button', 'k', ZL.pauseLabel);
  keyBtn.style.cssText = 'width:auto;min-width:130px;padding:6px 14px;cursor:pointer';
  old.replaceWith(keyBtn);
  let label = ZL.pauseLabel, capturing = false;
  function stop() {
    if (!capturing) return;
    capturing = false; keyBtn.textContent = label; send('capture', { value: false });
  }
  keyBtn.onclick = () => { capturing = true; keyBtn.textContent = tr('Aperte o atalho…'); send('capture', { value: true }); };
  keyBtn.onblur = stop;
  const mods = e => [e.ctrlKey && 'Ctrl', e.altKey && 'Alt', e.shiftKey && 'Shift'].filter(Boolean);
  keyBtn.onkeydown = e => {
    if (!capturing) return;
    e.preventDefault(); e.stopPropagation();
    if (e.key === 'Escape') return stop();
    // segurando Ctrl, Alt ou Shift: espera a próxima tecla
    if (['Control', 'Alt', 'AltGraph', 'Shift', 'Meta'].includes(e.key)) { keyBtn.textContent = mods(e).join('+') + '+…'; return; }
    const typing = /^(Key|Digit|Numpad\d|Space|Enter|Backspace|Tab|Minus|Equal|Bracket|Semicolon|Quote|Backquote|Backslash|IntlBackslash|IntlRo|Comma|Period|Slash)/.test(e.code);
    if (typing && !e.ctrlKey && !e.altKey) { keyBtn.textContent = tr('Use Ctrl ou Alt junto com essa tecla.'); return; }
    const name = e.code.startsWith('Key') ? e.code.slice(3) : e.code.startsWith('Digit') ? e.code.slice(5) : e.key === ' ' ? 'Space' : e.key.length === 1 ? e.key.toUpperCase() : e.key;
    label = [...mods(e), name].join('+');
    send('pauseKey', { value: e.keyCode | ((e.ctrlKey ? 1 : 0) | (e.altKey ? 2 : 0) | (e.shiftKey ? 4 : 0)) << 8, label });
    stop();
  };
  keyBtn.onkeyup = e => { e.preventDefault(); if (capturing && !mods(e).length) keyBtn.textContent = tr('Aperte o atalho…'); };

  // botão do topo: "window.open" aqui é a função que edita atalho, por isso o link vai pelo programa
  document.querySelector('header .ap').onclick = () => send('open', { value: 'https://livepix.gg/1bytelabs' });

  // sobre
  const info = document.createElement('dialog');
  document.body.append(info);
  function message(title, rows) {
    const ok = el('button', 'p', tr('Fechar'));
    ok.onclick = () => info.close();
    info.replaceChildren(el('b', '', title), ...rows.map(([name, detail]) => {
      const r = el('div', 'lic');
      r.append(el('span', '', name));
      if (detail) r.append(el('small', '', detail));
      return r;
    }), ok);
    info.showModal();
  }
  const upd = document.querySelector('.upsw input');
  upd.checked = ZL.checkUpdates;
  upd.onchange = () => send('checkUpdates', { value: upd.checked });
  // atualização: avisa na aba Sobre e, havendo versão nova, numa faixa sobre os atalhos
  const upBtn = document.querySelector('.up button'), upText = document.querySelector('.up small');
  const idle = upText.textContent.trim(), bar = el('div', 'newver'), barText = el('b'), barBtn = el('button', 'p');
  bar.append(barText, barBtn); bar.hidden = true;
  $('#atalhos').prepend(bar);
  let update = { state: 'idle' };
  const openPage = () => send('open', { value: 'https://github.com/1bytelabs/zl-keys/releases/latest' });
  barBtn.onclick = openPage;
  function showUpdate() {
    const s = update.state, found = tr('Versão nova disponível:') + ' ' + update.version;
    upText.textContent = s === 'new' ? found : s === 'checking' ? tr('Procurando…') : s === 'current' ? tr('Você está na versão mais recente.')
      : s === 'error' ? tr('Não foi possível procurar agora. Verifique a internet e tente de novo.') : lang === 'pt' ? idle : D[idle][lang === 'en' ? 0 : 1];
    upBtn.textContent = tr(s === 'new' ? 'Atualizar agora' : 'Procurar atualização');
    upBtn.disabled = s === 'checking';
    bar.hidden = s !== 'new';
    barText.textContent = found; barBtn.textContent = tr('Atualizar agora');
  }
  upBtn.onclick = () => {
    if (update.state === 'new') return openPage();
    update = { state: 'checking' }; showUpdate(); send('checkNow');
  };
  document.querySelectorAll('.lang button').forEach(b => b.addEventListener('click', showUpdate));
  const [site, support, licenses] = document.querySelectorAll('.tile');
  site.onclick = () => send('open', { value: 'https://1bytelabs.com.br' });
  support.onclick = () => send('open', { value: 'https://livepix.gg/1bytelabs' });
  licenses.onclick = () => message(tr('Licenças'), [['.NET 8', 'Microsoft · MIT'], ['Microsoft Edge WebView2 SDK', 'Microsoft · BSD-3-Clause']]);

  host.addEventListener('message', ({ data: m }) => {
    if (m.type === 'paused') showPaused(m.value);
    if (m.type === 'update') { update = m; showUpdate(); }
    if (m.type === 'import') {
      for (const n of m.shortcuts) {
        const old = data.find(a => a.k.toLowerCase() === n.k.toLowerCase());
        if (old) Object.assign(old, n); else data.push(n);
      }
      draw();
    }
  });

  setLang(ZL.lang);
  showPaused(ZL.paused);
})();
