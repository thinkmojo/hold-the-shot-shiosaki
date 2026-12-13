(() => {
  const get = id => document.getElementById(id);
  const angle = get('angle'), position = get('position'), line = get('line');
  const buttons = [...document.querySelectorAll('[data-mode]')];
  let mode = 'prediction';
  function view() {
    const index = Number(angle.value), depth = mode === 'stereo-depth';
    get('actual').src = 'view-' + index + '.webp';
    get('estimate').src = 'view-' + index + '-' + mode + '.webp';
    get('estimate').alt = depth ? 'Near and far surfaces estimated by stereo matching.' : 'Optical-flow prediction of the missing exposure.';
    get('left-label').textContent = depth ? 'STEREO DEPTH' : 'RECOVERED';
    get('score').textContent = depth ? 'Near = warm · far = cool' : (index === 12 ? '32.52' : '32.50') + ' dB · held-out view';
    get('explain').textContent = depth ? 'Stereo matching tries 80 distances and selects the one where neighboring photographs agree. Water, smoke and occluded edges produce visible errors.' : 'Two neighboring photographs, taken 20 metres apart, supply the missing view. The reconstruction follows corresponding picture details halfway between them.';
    for (const b of buttons) b.setAttribute('aria-pressed', String(b.dataset.mode === mode));
  }
  for (const b of buttons) b.addEventListener('click', () => { mode = b.dataset.mode; view(); });
  angle.addEventListener('change', view);
  position.addEventListener('input', () => get('wipe').style.setProperty('--x', position.value + '%'));
  line.addEventListener('input', () => {
    const i = Number(line.value), metres = (i - 13) * 10;
    get('line-photo').src = 'view-' + String(i).padStart(2, '0') + '.webp';
    get('line-photo').alt = 'Harbor exposure from ' + metres + ' metres along the line.';
    get('metres').textContent = (metres > 0 ? '+' : '') + metres + ' m';
  });
  view();
})();
