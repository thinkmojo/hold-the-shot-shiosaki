(() => {
  const formats = {
    1946: ['16 MM', 'The press camera exposes soft black-and-white film at 18 fps. Turn the lens turret and the finder goes dark until the glass seats.'],
    1976: ['SUPER 8', 'A harbor launch drifts under your feet. The 18 fps Super 8 cartridge catches the sunset and the roll of the deck.'],
    1986: ['FIELD TAPE', 'The servo lens reaches across the bay. The 29.97 fps tape carries colour bleed along the crane and a tracking fault when the shock arrives.']
  };
  const film = document.getElementById('kit-film');
  const buttons = [...document.querySelectorAll('.kit-choices button')];
  let selected = '1976', position = 0, generation = 0;
  for (const button of buttons) button.addEventListener('click', () => {
    const year = button.dataset.year;
    if (year === selected) return;
    const resume = !film.paused;
    if (film.readyState >= 1) position = film.currentTime % 6;
    selected = year;
    const version = ++generation;
    for (const option of buttons) option.setAttribute('aria-pressed', String(option === button));
    document.getElementById('kit-caption').textContent = year + ' / ' + formats[year][0];
    document.getElementById('kit-note').textContent = formats[year][1];
    const link = document.getElementById('kit-play');
    link.href = './play/?camera=' + year; link.textContent = 'Take the ' + year + ' camera';
    film.setAttribute('aria-label', 'Six seconds of silent ' + year + ' camera footage');
    film.poster = './assets/gate-' + year + '.jpg';
    film.addEventListener('loadedmetadata', () => {
      if (generation !== version) return;
      if (position) film.currentTime = position;
      if (resume) film.play().catch(() => {});
    }, {once: true});
    film.src = './assets/gate-' + year + '.mp4'; film.load();
  });
})();
