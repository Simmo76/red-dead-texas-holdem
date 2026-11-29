// Fits the bottom action row to the width it is given.
// Measures the real right edge of every button (images included) against
// the slot, then zooms the whole row. Zoom changes layout size, so the
// page does not keep a horizontal scrollbar. Re-measures when images
// finish loading, because the first layout pass is often before they do.
(function () {
    var slot = null;
    var observer = null;
    var frame = 0;
    var resizeBound = false;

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
        if (!resizeBound) {
            resizeBound = true;
            window.addEventListener('resize', schedule);
            if (document.fonts && document.fonts.ready) document.fonts.ready.then(schedule);
        }
        return slot;
    }

    function bindImages(bar) {
        var imgs = bar.querySelectorAll('img');
        for (var i = 0; i < imgs.length; i++) {
            if (imgs[i].dataset.fitBound) continue;
            imgs[i].dataset.fitBound = '1';
            if (!imgs[i].complete) imgs[i].addEventListener('load', schedule);
        }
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
        bindImages(bar);
        // Measure at full size. getBoundingClientRect includes buttons
        // that overflow, which scrollWidth does not in every browser.
        slotEl.style.setProperty('--actionbar-fit', '1');
        var available = slotEl.clientWidth;
        if (available <= 0) return;
        var left = bar.getBoundingClientRect().left;
        var right = left;
        var nodes = bar.querySelectorAll('button, .hud-stack, img, .plaque-amt');
        for (var i = 0; i < nodes.length; i++) {
            var rect = nodes[i].getBoundingClientRect();
            if (rect.width > 0) right = Math.max(right, rect.right);
        }
        var padRight = parseFloat(getComputedStyle(bar).paddingRight) || 0;
        var natural = (right - left) + padRight;
        var scale = natural > available + 1 ? available / natural : 1;
        if (scale < 1) scale = Math.floor(scale * 1000) / 1000;
        slotEl.style.setProperty('--actionbar-fit', String(scale));
    }

    window.pokerActionBar = { fit: fit };
})();
