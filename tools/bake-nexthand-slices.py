#!/usr/bin/env python3
"""Regenerate NEXT HAND slice assets from the ornate plaque source.

  python3 tools/bake-nexthand-slices.py

Reads wwwroot/img/ui/action-nexthand-full.png (committed ornate art).
Writes nexthand_* slices and the simplified coach plaque action-nexthand.png.
"""
from __future__ import annotations

import shutil
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Web/CinematicPoker.Web/wwwroot/img/ui"
BUTTONS = UI / "buttons"
SOURCE = UI / "action-nexthand-full.png"


def _letter_mask(rgb: np.ndarray, alpha: np.ndarray) -> np.ndarray:
    """Cream letters plus darker gold edges (the N serif is easy to lose)."""
    lum = rgb.mean(axis=2)
    cream = (rgb[:, :, 0] > 160) & (rgb[:, :, 1] > 150) & (rgb[:, :, 2] > 120) & (lum < 245)
    gold_edge = (
        (rgb[:, :, 0] > 90)
        & (lum > 70)
        & (lum < 220)
        & (rgb[:, :, 0] >= rgb[:, :, 1])
    )
    return (alpha > 30) & (cream | gold_edge)


def main() -> None:
    src = Image.open(SOURCE).convert("RGBA")
    w, h = src.size
    y0, y1 = 52, 308
    pill = np.array(src.crop((0, y0, w, y1)))
    rgb = pill[:, :, :3].astype(np.int16)
    alpha = pill[:, :, 3]
    text_mask = _letter_mask(rgb, alpha)
    inner = (alpha > 40) & ~text_mask
    fill = np.median(rgb[inner], axis=0).astype(np.uint8)
    clean = pill.copy()
    for c in range(3):
        clean[:, :, c] = np.where(text_mask, fill[c], pill[:, :, c])
    pill_clean = Image.fromarray(clean)

    target_h = 193
    scale = target_h / pill_clean.size[1]
    target_w = int(round(pill_clean.size[0] * scale))
    pill_s = pill_clean.resize((target_w, target_h), Image.Resampling.LANCZOS)

    lw, mw, rw = 141, 48, 140
    left = pill_s.crop((0, 0, lw, target_h))
    mid = pill_s.crop((int(target_w * 0.12), 0, int(target_w * 0.12) + mw, target_h))
    right = pill_s.crop((target_w - rw, 0, target_w, target_h))

    # The N sits left of the old 0.22 crop; 0.14 keeps the full word + arrow.
    text_box = src.crop((int(w * 0.14), int(h * 0.34), int(w * 0.82), int(h * 0.58)))
    ta = np.array(text_box)
    trgb = ta[:, :, :3].astype(np.int16)
    talpha = ta[:, :, 3]
    mask = _letter_mask(trgb, talpha)
    out = np.zeros_like(ta)
    out[:, :, :3] = ta[:, :, :3]
    out[:, :, 3] = np.where(mask, 255, 0).astype(np.uint8)
    text_img = Image.fromarray(out)
    ys, xs = np.where(out[:, :, 3] > 0)
    pad = 4
    tx0 = max(0, xs.min() - pad)
    ty0 = max(0, ys.min() - pad)
    tx1 = min(ta.shape[1] - 1, xs.max() + pad)
    ty1 = min(ta.shape[0] - 1, ys.max() + pad)
    text = text_img.crop((tx0, ty0, tx1 + 1, ty1 + 1))

    BUTTONS.mkdir(parents=True, exist_ok=True)
    left.save(BUTTONS / "nexthand_left_cap.png")
    mid.save(BUTTONS / "nexthand_stretch_middle.png")
    right.save(BUTTONS / "nexthand_right_cap.png")
    text.save(BUTTONS / "nexthand_text.png")
    shutil.copy(BUTTONS / "call_bottom_ornament.png", BUTTONS / "nexthand_bottom_ornament.png")

    plaque = pill_clean.copy()
    plaque.paste(text, ((plaque.size[0] - text.size[0]) // 2, (plaque.size[1] - text.size[1]) // 2 - 6), text)
    plaque.save(UI / "action-nexthand.png")
    print("baked nexthand slices and simplified plaque")


if __name__ == "__main__":
    main()