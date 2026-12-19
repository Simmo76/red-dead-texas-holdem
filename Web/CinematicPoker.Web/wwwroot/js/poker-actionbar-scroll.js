// Horizontal thumb for the bottom action row. Stack names and Call / All-in
// amounts can grow wider than a landscape phone; the bar pans and this gold
// handle shows where the row sits. Native swipe on the buttons still works.
(function () {
  var bar = null;
  var rail = null;
  var track = null;
  var thumb = null;
  var drag = null;
  var observing = null;

  function maxScroll() {
    if (!bar) return 0;
    return Math.max(0, bar.scrollWidth - bar.clientWidth);
  }

  function sync() {
    if (!bar || !rail || !track || !thumb) return;
    // Victory parks NEXT HAND with position:fixed. That row stays put.
    var victory = document.querySelector('.game3d.banner-victory');
    var max = maxScroll();
    var overflow = !victory && max > 2;
    rail.hidden = !overflow;
    bar.classList.toggle('can-scroll', overflow);
    if (!overflow) {
      if (bar.scrollLeft) bar.scrollLeft = 0;
      return;
    }
    var trackW = track.clientWidth;
    var thumbW = Math.max(44, Math.round(trackW * (bar.clientWidth / Math.max(bar.scrollWidth, 1))));
    thumbW = Math.min(thumbW, trackW);
    var travel = Math.max(0, trackW - thumbW);
    var x = max > 0 ? Math.round((bar.scrollLeft / max) * travel) : 0;
    thumb.style.width = thumbW + 'px';
    thumb.style.transform = 'translateX(' + x + 'px)';
  }

  function scrollFromClientX(clientX, grabOffset) {
    if (!bar || !track || !thumb) return;
    var rect = track.getBoundingClientRect();
    var thumbW = thumb.offsetWidth;
    var travel = Math.max(1, rect.width - thumbW);
    var x = clientX - rect.left - grabOffset;
    x = Math.max(0, Math.min(travel, x));
    bar.scrollLeft = (x / travel) * maxScroll();
    sync();
  }

  function onPointerDown(ev) {
    if (!thumb || !track || rail.hidden) return;
    if (ev.pointerType === 'mouse' && ev.button !== 0) return;
    var thumbRect = thumb.getBoundingClientRect();
    var onThumb = ev.target === thumb || thumb.contains(ev.target);
    var grab = onThumb ? ev.clientX - thumbRect.left : thumb.offsetWidth / 2;
    drag = { id: ev.pointerId, grab: grab };
    try { track.setPointerCapture(ev.pointerId); } catch (e) { /* older WebKit */ }
    scrollFromClientX(ev.clientX, grab);
    ev.preventDefault();
  }

  function onPointerMove(ev) {
    if (!drag || ev.pointerId !== drag.id) return;
    scrollFromClientX(ev.clientX, drag.grab);
    ev.preventDefault();
  }

  function onPointerUp(ev) {
    if (!drag || ev.pointerId !== drag.id) return;
    drag = null;
  }

  function bindRail() {
    if (!track || track.dataset.bound === '1') return;
    track.dataset.bound = '1';
    track.addEventListener('pointerdown', onPointerDown);
    track.addEventListener('pointermove', onPointerMove);
    track.addEventListener('pointerup', onPointerUp);
    track.addEventListener('pointercancel', onPointerUp);
  }

  function bindBar() {
    var nextBar = document.querySelector('.actionbar');
    var nextRail = document.querySelector('.actionbar-scroll');
    if (!nextBar || !nextRail) return;
    if (bar !== nextBar) {
      if (bar) bar.removeEventListener('scroll', sync);
      bar = nextBar;
      bar.addEventListener('scroll', sync, { passive: true });
      if (observing) observing.disconnect();
      observing = new MutationObserver(sync);
      observing.observe(bar, { childList: true, subtree: true, characterData: true });
      if (window.ResizeObserver) {
        var ro = new ResizeObserver(sync);
        ro.observe(bar);
      }
    }
    rail = nextRail;
    track = rail.querySelector('.actionbar-scroll-track');
    thumb = rail.querySelector('.actionbar-scroll-thumb');
    bindRail();
    sync();
  }

  function boot() {
    bindBar();
    // Blazor paints the table after this script runs, so watch the document
    // until the action bar and its thumb exist, then keep them in sync.
    var mo = new MutationObserver(bindBar);
    mo.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['class'] });
    window.addEventListener('resize', sync);
    window.addEventListener('orientationchange', sync);
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot);
  else boot();

  window.pokerActionbarScroll = { sync: sync };
})();
