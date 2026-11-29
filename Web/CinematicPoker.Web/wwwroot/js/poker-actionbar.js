// Fits the bottom action row to the width it is given.
// The bar lays out at its natural size. When that is wider than the
// slot, zoom scales plaques, letters and amounts together. Zoom changes
// layout size (unlike transform), so the page does not keep a horizontal
// scrollbar. scrollWidth stays the unscaled content width, which is what
// the next fit compares against the slot.
(function () {
    var slot = null;
    var observer = null;
    var frame = 0;

    function watch() {
        var next = document.querySelector('.actionbar-slot');
        if (next === slot) return slot;
        slot = next;
        if (observer) observer.disconnect();
        observer = null;
        if (slot && window.ResizeObserver) {
            observer = new ResizeObserver(schedule);
            observer.observe(slot);
        }
        return slot;
    }

    function schedule() {
        if (frame) return;
        frame = requestAnimationFrame(function () {
            frame = 0;
            fit();
        });
    }

    function fit() {
        var slotEl = watch();
        if (!slotEl) return;
        var bar = slotEl.querySelector('.actionbar');
        if (!bar) return;
        var available = slotEl.clientWidth;
        var natural = bar.scrollWidth;
        if (available <= 0 || natural <= 0) return;
        var scale = natural > available + 0.5 ? available / natural : 1;
        scale = scale < 1 ? Math.floor(scale * 1000) / 1000 : 1;
        slotEl.style.setProperty('--actionbar-fit', String(scale));
    }

    window.pokerActionBar = { fit: fit };
})();
