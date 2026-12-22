// Local-only coach settings and sanitized hand history. Quota and privacy
// errors must not break the table; the C# side keeps an in-memory copy.
window.pokerCoachStore = {
  loadMode() {
    try { return localStorage.getItem('cinematic-poker-coach-mode') || 'request'; }
    catch (e) { return 'request'; }
  },
  saveMode(mode) {
    try { localStorage.setItem('cinematic-poker-coach-mode', mode); return true; }
    catch (e) { return false; }
  },
  loadHistory() {
    try { return localStorage.getItem('cinematic-poker-coach-history') || ''; }
    catch (e) { return ''; }
  },
  saveHistory(json) {
    try { localStorage.setItem('cinematic-poker-coach-history', json); return true; }
    catch (e) { return false; }
  },
  prefersReducedMotion() {
    return !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  },
  loadMetrics() {
    try { return localStorage.getItem('cinematic-poker-coach-metrics') || ''; }
    catch (e) { return ''; }
  },
  saveMetrics(text) {
    try { localStorage.setItem('cinematic-poker-coach-metrics', text || ''); return true; }
    catch (e) { return false; }
  },
  bindEscape(dotNet) {
    if (this._escapeBound) return;
    this._escapeBound = true;
    window.addEventListener('keydown', function (e) {
      if (e.key !== 'Escape') return;
      if (!document.querySelector('.coach-layer')) return;
      e.preventDefault();
      dotNet.invokeMethodAsync('CloseCoachFromKey');
    }, true);
  },
  // Open live coach: remember whether the finger panned, so a scroll does
  // not count as the tap that closes the window. Capture phase so the
  // plate-body pointerdown stop does not hide the gesture from us.
  bindAdviceTap() {
    if (this._adviceTapBound) return;
    this._adviceTapBound = true;
    const store = this;
    const slop = 12;
    document.addEventListener('pointerdown', function (e) {
      const root = e.target && e.target.closest ? e.target.closest('.ai-advice') : null;
      if (!root || root.classList.contains('collapsed')) {
        store._advicePan = false;
        store._adviceTapArmed = false;
        return;
      }
      store._adviceTapArmed = true;
      store._advicePan = false;
      store._adviceTapX = e.clientX;
      store._adviceTapY = e.clientY;
    }, true);
    document.addEventListener('pointermove', function (e) {
      if (!store._adviceTapArmed || store._advicePan) return;
      if (Math.abs(e.clientX - store._adviceTapX) + Math.abs(e.clientY - store._adviceTapY) > slop)
        store._advicePan = true;
    }, true);
  },
  adviceWasPan() {
    return !!this._advicePan;
  }
};
