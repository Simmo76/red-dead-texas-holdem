// Pinch-zoom for the Certified Victor plaque. The phone viewport locks
// page scale, and the plaque is shorter than a full win, so the plaque
// itself scrolls vertically and pinches. One finger at the normal size
// scrolls. Two fingers zoom. Once zoomed, one finger pans. Export resets
// this so the PNG stays the whole certificate.
(function (w) {
    var MIN = 1;
    var MAX = 4;
    var body = null;
    var sheet = null;
    var scale = 1;
    var tx = 0;
    var ty = 0;
    var pointers = new Map();
    var pinchSpan0 = 0;
    var pinchScale0 = 1;
    var pinchMidX = 0;
    var pinchMidY = 0;
    var pinchTx0 = 0;
    var pinchTy0 = 0;
    var panId = -1;
    var panLastX = 0;
    var panLastY = 0;

    function activeBodyFrom(node) {
        var slide = node && node.closest
            ? node.closest('.victory-carousel-slide-active')
            : null;
        if (!slide) return null;
        return slide.querySelector('.victory-cert-body');
    }

    function apply() {
        if (!sheet) return;
        sheet.style.transform =
            'translate(' + tx.toFixed(2) + 'px,' + ty.toFixed(2) + 'px) scale(' + scale.toFixed(4) + ')';
    }

    function overflow() {
        if (!body || !sheet) return { x: 0, y: 0 };
        var r = body.getBoundingClientRect();
        return {
            x: Math.max(0, sheet.offsetWidth * scale - r.width),
            y: Math.max(0, sheet.offsetHeight * scale - r.height)
        };
    }

    function clampPan() {
        var o = overflow();
        if (scale <= 1.01 && o.y < 0.5 && o.x < 0.5) {
            scale = 1;
            tx = 0;
            ty = 0;
            return;
        }
        if (scale <= 1.01) scale = 1;
        var maxX = o.x / 2;
        var maxY = o.y / 2;
        tx = maxX < 0.5 ? 0 : Math.min(maxX, Math.max(-maxX, tx));
        ty = maxY < 0.5 ? 0 : Math.min(maxY, Math.max(-maxY, ty));
    }

    function enterZoom() {
        if (!body || body.classList.contains('cert-zoomed')) return;
        var scrolled = body.scrollTop;
        body.scrollTop = 0;
        body.classList.add('cert-zoomed');
        ty = -scrolled;
        tx = 0;
        scale = 1;
    }

    function leaveZoom() {
        if (!body) return;
        var y = body.classList.contains('cert-zoomed') ? -ty : body.scrollTop;
        if (sheet) sheet.style.transform = '';
        body.classList.remove('cert-zoomed', 'cert-pinching');
        scale = 1;
        tx = 0;
        ty = 0;
        body.scrollTop = Math.max(0, y);
    }

    function setScaleAt(clientX, clientY, next) {
        if (!body) return;
        if (scale <= 1.01 && next > 1.01) enterZoom();
        var r = body.getBoundingClientRect();
        var cx = clientX - r.left - r.width / 2;
        var cy = clientY - r.top - r.height / 2;
        var contentX = (cx - tx) / scale;
        var contentY = (cy - ty) / scale;
        scale = Math.min(MAX, Math.max(MIN, next));
        tx = cx - contentX * scale;
        ty = cy - contentY * scale;
        clampPan();
        if (scale <= 1.01) leaveZoom();
        else apply();
    }

    function pinchSpan() {
        var pts = Array.from(pointers.values());
        if (pts.length < 2) return 0;
        return Math.hypot(pts[0].x - pts[1].x, pts[0].y - pts[1].y);
    }

    function pinchMid() {
        var pts = Array.from(pointers.values());
        return {
            x: (pts[0].x + pts[1].x) / 2,
            y: (pts[0].y + pts[1].y) / 2
        };
    }

    function bind(next) {
        if (body === next) return;
        if (body && body !== next) leaveZoom();
        body = next;
        sheet = body ? body.querySelector('.cert-sheet') : null;
        pointers.clear();
        panId = -1;
        if (body) body.classList.remove('cert-pinching');
    }

    function onPointerDown(e) {
        var next = activeBodyFrom(e.target);
        if (!next || e.button > 0) return;
        if (e.target.closest && e.target.closest('button, a')) return;
        bind(next);
        if (!body) return;
        pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
        if (pointers.size >= 2) {
            body.classList.add('cert-pinching');
            if (!body.classList.contains('cert-zoomed')) enterZoom();
            panId = -1;
            pinchSpan0 = pinchSpan();
            pinchScale0 = scale;
            var mid = pinchMid();
            pinchMidX = mid.x;
            pinchMidY = mid.y;
            pinchTx0 = tx;
            pinchTy0 = ty;
            try { body.setPointerCapture(e.pointerId); } catch (err) { /* ignore */ }
        } else if (body.classList.contains('cert-zoomed')) {
            panId = e.pointerId;
            panLastX = e.clientX;
            panLastY = e.clientY;
            try { body.setPointerCapture(e.pointerId); } catch (err) { /* ignore */ }
        } else {
            panId = -1;
        }
    }

    function onPointerMove(e) {
        if (!pointers.has(e.pointerId) || !body) return;
        pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
        if (pointers.size >= 2) {
            e.preventDefault();
            var span = pinchSpan();
            if (span > 16 && pinchSpan0 > 16) {
                var mid = pinchMid();
                tx = pinchTx0 + (mid.x - pinchMidX);
                ty = pinchTy0 + (mid.y - pinchMidY);
                setScaleAt(mid.x, mid.y, pinchScale0 * (span / pinchSpan0));
            }
            return;
        }
        if (panId === e.pointerId && body.classList.contains('cert-zoomed')) {
            e.preventDefault();
            tx += e.clientX - panLastX;
            ty += e.clientY - panLastY;
            panLastX = e.clientX;
            panLastY = e.clientY;
            clampPan();
            apply();
        }
    }

    function onPointerUp(e) {
        if (!pointers.has(e.pointerId)) return;
        pointers.delete(e.pointerId);
        if (body) {
            try { body.releasePointerCapture(e.pointerId); } catch (err) { /* already released */ }
        }
        if (pointers.size < 2 && body) body.classList.remove('cert-pinching');
        if (pointers.size === 1 && body && body.classList.contains('cert-zoomed')) {
            var id = pointers.keys().next().value;
            var pt = pointers.get(id);
            panId = id;
            panLastX = pt.x;
            panLastY = pt.y;
        } else {
            panId = -1;
        }
        if (pointers.size === 0 && scale <= 1.01) leaveZoom();
    }

    function onWheel(e) {
        var next = activeBodyFrom(e.target);
        if (!next) return;
        bind(next);
        if (scale <= 1.01 && !e.ctrlKey) return;
        e.preventDefault();
        if (scale <= 1.01 && e.ctrlKey) enterZoom();
        var factor = e.deltaY < 0 ? 1.12 : 1 / 1.12;
        setScaleAt(e.clientX, e.clientY, scale * factor);
    }

    function onGesture(e) {
        if (!activeBodyFrom(e.target)) return;
        e.preventDefault();
    }

    function reset() {
        pointers.clear();
        panId = -1;
        leaveZoom();
        body = null;
        sheet = null;
    }

    function install() {
        document.addEventListener('pointerdown', onPointerDown, { passive: true });
        document.addEventListener('pointermove', onPointerMove, { passive: false });
        document.addEventListener('pointerup', onPointerUp, { passive: true });
        document.addEventListener('pointercancel', onPointerUp, { passive: true });
        document.addEventListener('wheel', onWheel, { passive: false });
        document.addEventListener('gesturestart', onGesture, { passive: false });
        document.addEventListener('gesturechange', onGesture, { passive: false });
        document.addEventListener('gestureend', onGesture, { passive: false });
    }

    w.pokerCertZoom = { reset: reset };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', install);
    } else {
        install();
    }
})(window);
