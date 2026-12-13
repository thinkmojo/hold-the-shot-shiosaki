// Unity's browser mouse path is synchronous. Normalize canvas touches here so touch callbacks
// never enter Wasm during asynchronous GPU readback. The player consumes pinch on its own tick.
(() => {
  const canvas = document.getElementById('unity-canvas');
  let primary = null, last = null, span = 0, pinching = false;
  window.shiosakiPinch = 1;

  function mouse(type, touch, buttons) {
    canvas.dispatchEvent(new MouseEvent(type, {
      bubbles: true, cancelable: true, view: window, button: 0, buttons,
      clientX: touch.clientX, clientY: touch.clientY,
      screenX: touch.screenX || 0, screenY: touch.screenY || 0
    }));
  }
  function release(touch) {
    if (primary !== null) mouse('mouseup', touch || last, 0);
    primary = null;
  }
  function handle(event) {
    if (event.target !== canvas) return;
    event.preventDefault();
    event.stopImmediatePropagation();
    const fingers = Array.from(event.targetTouches);
    if (fingers.length >= 2) {
      if (!pinching) release({clientX: -2, clientY: -2});
      pinching = true;
      const distance = Math.hypot(fingers[0].clientX - fingers[1].clientX, fingers[0].clientY - fingers[1].clientY);
      if (span > 1 && distance > 1) window.shiosakiPinch *= span / distance;
      span = distance;
    } else if (!fingers.length) {
      const ended = Array.from(event.changedTouches).find(f => f.identifier === primary);
      release(event.type === 'touchcancel' ? {clientX:-2,clientY:-2} : ended);
      pinching = false; span = 0; last = null;
    } else if (!pinching) {
      const finger = fingers[0];
      if (primary === null) {
        primary = finger.identifier; canvas.focus({preventScroll: true});
        mouse('mousemove', finger, 0); mouse('mousedown', finger, 1);
      } else mouse('mousemove', finger, 1);
      last = finger;
    }
  }
  for (const name of ['touchstart','touchmove','touchend','touchcancel'])
    window.addEventListener(name, handle, {capture: true, passive: false});
})();
