// Pinch-zoom and pan for the end-of-hand plaque. The phone viewport
// locks page scale, so the plaque itself zooms. Two fingers zoom the
// hands, pot, and board. Once they are larger than the frame, one
// finger pans. The coach and certificate buttons stay fixed.
(function (w) {
    var MAX_UPSCALE = 2.6;
    var MAX_PINCH = 3.4;
    var stage = null;
    var sheet = null;
    var fitScale = 1;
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
    var pinching = false;
    var userAdjusted = false;
    var ro = null;
    var fitQueued = false;
    var scrollAnim = 0;
    var playedScroll = null;

    function findStage() {
        return document.querySelector('.banner.banner-result .banner-result-stage');
    }

    function apply() {
        if (!sheet) return;
        sheet.style.transform =
            'translate(' + tx.toFixed(2) + 'px,' + ty.toFixed(2) + 'px) scale(' + scale.toFixed(4) + ')';
    }

    function overflow() {
        if (!stage || !sheet) return { x: 0, y: 0 };
        return {
            x: Math.max(0, sheet.offsetWidth * scale - stage.clientWidth),
            y: Math.max(0, sheet.offsetHeight * scale - stage.clientHeight)
        };
    }

    function atFit() {
        return Math.abs(scale - fitScale) < 0.03;
    }

    function canScroll() {
        return overflow().y > 8;
    }

    // Signed: positive when the sheet is taller than the stage.
    function slackY() {
        if (!stage || !sheet) return 0;
        return sheet.offsetHeight * scale - stage.clientHeight;
    }

    // The sheet is centered. This shift puts its top on the stage's top,
    // so a short hand does not float in a gap and a tall one is not clipped.
    function topTy() {
        return slackY() / 2;
    }

    function reducedMotion() {
        return window.matchMedia &&
            window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    }

    function clampPan() {
        var o = overflow();
        var maxX = o.x / 2;
        if (atFit()) {
            scale = fitScale;
            tx = 0;
        } else {
            tx = maxX < 0.5 ? 0 : Math.min(maxX, Math.max(-maxX, tx));
        }
        var slack = slackY();
        if (slack <= 0.5) {
            ty = slack / 2;
            return;
        }
        var maxY = slack / 2;
        ty = Math.min(maxY, Math.max(-maxY, ty));
    }

    function stopScroll() {
        if (scrollAnim) {
            cancelAnimationFrame(scrollAnim);
            scrollAnim = 0;
        }
    }

    // The sheet is centered, so ty = +maxY shows its top and ty = -maxY
    // shows its bottom. Travel top to bottom and back once.
    function playScroll(maxY) {
        stopScroll();
        if (reducedMotion() || maxY < 6) {
            ty = maxY;
            apply();
            return;
        }
        var down = 1100;
        var up = 1000;
        var t0 = performance.now();
        function step(now) {
            if (userAdjusted || pinching) return;
            var elapsed = now - t0;
            if (elapsed <= down) {
                var p = elapsed / down;
                var e = p < 0.5 ? 2 * p * p : 1 - Math.pow(-2 * p + 2, 2) / 2;
                ty = maxY - 2 * maxY * e;
            } else if (elapsed <= down + up) {
                var p2 = (elapsed - down) / up;
                var e2 = 1 - Math.pow(1 - p2, 3);
                ty = -maxY + 2 * maxY * e2;
            } else {
                ty = maxY;
                apply();
                return;
            }
            apply();
            scrollAnim = requestAnimationFrame(step);
        }
        scrollAnim = requestAnimationFrame(step);
    }

    function fit() {
        if (!stage || !sheet) return;
        if (userAdjusted || pinching) return;
        var prev = sheet.style.transform;
        sheet.style.transform = 'none';
        var sw = sheet.offsetWidth;
        var sh = sheet.offsetHeight;
        var aw = stage.clientWidth;
        var ah = stage.clientHeight;
        sheet.style.transform = prev;
        if (sw < 2 || sh < 2 || aw < 2 || ah < 2) return;
        // Fit the width and let a taller sheet scroll. Height still caps
        // an upscale so a short fold does not grow past the frame.
        fitScale = Math.min(MAX_UPSCALE, aw / sw, Math.max(ah / sh, 1));
        if (fitScale < 0.2) fitScale = 0.2;
        scale = fitScale;
        var top = topTy();
        var key = Math.round(top) + 'x' + Math.round(aw);
        if (playedScroll === key) return;
        playedScroll = key;
        tx = 0;
        ty = top;
        apply();
        if (top > 6) playScroll(top);
    }

    function queueFit() {
        if (fitQueued) return;
        fitQueued = true;
        requestAnimationFrame(function () {
            fitQueued = false;
            fit();
        });
    }

    function watch(nextStage) {
        if (ro) {
            ro.disconnect();
            ro = null;
        }
        stage = nextStage;
        sheet = stage ? stage.querySelector('.banner-result-sheet') : null;
        pointers.clear();
        panId = -1;
        pinching = false;
        userAdjusted = false;
        playedScroll = null;
        stopScroll();
        if (!stage || !sheet) return;
        if (typeof ResizeObserver === 'function') {
            ro = new ResizeObserver(queueFit);
            ro.observe(stage);
            ro.observe(sheet);
        }
        queueFit();
    }

    function maxScale() {
        return Math.min(4, Math.max(fitScale * MAX_PINCH, fitScale + 0.4));
    }

    function setScaleAt(clientX, clientY, next) {
        if (!stage) return;
        var r = stage.getBoundingClientRect();
        var cx = clientX - r.left - r.width / 2;
        var cy = clientY - r.top - r.height / 2;
        var contentX = (cx - tx) / scale;
        var contentY = (cy - ty) / scale;
        scale = Math.min(maxScale(), Math.max(fitScale, next));
        tx = cx - contentX * scale;
        ty = cy - contentY * scale;
        userAdjusted = !atFit();
        clampPan();
        apply();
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

    function onStage(node) {
        return node && node.closest ? node.closest('.banner-result-stage') : null;
    }

    function onPointerDown(e) {
        var next = onStage(e.target);
        if (!next || e.button > 0) return;
        if (e.target.closest && e.target.closest('button, a')) return;
        if (next !== stage) watch(next);
        if (!stage) return;
        stopScroll();
        pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
        if (pointers.size >= 2) {
            pinching = true;
            panId = -1;
            pinchSpan0 = pinchSpan();
            pinchScale0 = scale;
            var mid = pinchMid();
            pinchMidX = mid.x;
            pinchMidY = mid.y;
            pinchTx0 = tx;
            pinchTy0 = ty;
            try { stage.setPointerCapture(e.pointerId); } catch (err) { /* ignore */ }
        } else if (!atFit() || canScroll()) {
            panId = e.pointerId;
            panLastX = e.clientX;
            panLastY = e.clientY;
            try { stage.setPointerCapture(e.pointerId); } catch (err) { /* ignore */ }
        } else {
            panId = -1;
        }
    }

    function onPointerMove(e) {
        if (!pointers.has(e.pointerId) || !stage) return;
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
        if (panId === e.pointerId && (!atFit() || canScroll())) {
            e.preventDefault();
            tx += e.clientX - panLastX;
            ty += e.clientY - panLastY;
            panLastX = e.clientX;
            panLastY = e.clientY;
            userAdjusted = true;
            clampPan();
            apply();
        }
    }

    function onPointerUp(e) {
        if (!pointers.has(e.pointerId)) return;
        pointers.delete(e.pointerId);
        if (stage) {
            try { stage.releasePointerCapture(e.pointerId); } catch (err) { /* already released */ }
        }
        if (pointers.size < 2) pinching = false;
        if (pointers.size === 1 && stage && (!atFit() || canScroll())) {
            var id = pointers.keys().next().value;
            var pt = pointers.get(id);
            panId = id;
            panLastX = pt.x;
            panLastY = pt.y;
        } else {
            panId = -1;
        }
        if (pointers.size === 0 && atFit() && !canScroll()) {
            userAdjusted = false;
            scale = fitScale;
            tx = 0;
            ty = topTy();
            apply();
        }
    }

    function onWheel(e) {
        var next = onStage(e.target);
        if (!next) return;
        if (next !== stage) watch(next);
        e.preventDefault();
        if (canScroll() && !e.ctrlKey) {
            stopScroll();
            userAdjusted = true;
            ty -= e.deltaY;
            clampPan();
            apply();
            return;
        }
        var factor = e.deltaY < 0 ? 1.1 : 1 / 1.1;
        setScaleAt(e.clientX, e.clientY, scale * factor);
    }

    function onGesture(e) {
        if (!onStage(e.target)) return;
        e.preventDefault();
    }

    function reset() {
        pointers.clear();
        panId = -1;
        pinching = false;
        userAdjusted = false;
        playedScroll = null;
        stopScroll();
        queueFit();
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
        window.addEventListener('resize', function () {
            userAdjusted = false;
            queueFit();
        });
        if (typeof MutationObserver === 'function' && document.body) {
            new MutationObserver(function () {
                var next = findStage();
                if (next !== stage) watch(next);
            }).observe(document.body, { childList: true, subtree: true });
        }
        watch(findStage());
    }

    w.pokerResultZoom = { reset: reset, fit: queueFit };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', install);
    } else {
        install();
    }
})(window);
