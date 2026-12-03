#!/usr/bin/env python3
"""Composite front-bg.jpg under Kenney rank/suit ink for 3D table card faces.

Reads pristine Kenney faces from tools/card-front/kenney-src/ and writes
suit_rank.png into the web and Unity card folders (not ui/, not back.png).
Requires: pip install pillow numpy
"""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
BG_PATH = ROOT / "Web/CinematicPoker.Web/wwwroot/img/cards/front-bg.jpg"
SRC_DIR = ROOT / "tools/card-front/kenney-src"
OUT_DIRS = [
    ROOT / "Web/CinematicPoker.Web/wwwroot/img/cards",
    ROOT / "Assets/Resources/Poker/Cards",
]
PREVIEW_DIR = ROOT / "tools/settings-preview/img/cards"
PREVIEW_FACES = {"clubs_6.png", "hearts_7.png"}

W, H = 140, 190
# Grow the transparent outside at full-res so LANCZOS AA against studio white
# does not leave a pale halo around the gold frame (~3px at card size).
OUTSIDE_DILATE_ITERS = 12


def card_alpha_from_bg(bg_full: Image.Image) -> np.ndarray:
    """Alpha mask at card size: 0 outside the gold rounded frame, 1 on face."""
    arr = np.array(bg_full.convert("RGB"), dtype=np.float32)
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]
    mx = np.maximum(np.maximum(r, g), b)
    mn = np.minimum(np.minimum(r, g), b)
    sat = mx - mn
    dist = np.sqrt((255.0 - r) ** 2 + (255.0 - g) ** 2 + (255.0 - b) ** 2)
    outside = ((mn >= 248.0) & (sat <= 12.0)) | (dist < 12.0)
    mask = Image.fromarray((outside.astype(np.uint8) * 255), "L")
    for _ in range(OUTSIDE_DILATE_ITERS):
        mask = mask.filter(ImageFilter.MaxFilter(3))
    card = Image.fromarray(np.where(np.array(mask) > 128, 0, 255).astype(np.uint8), "L")
    card = card.filter(ImageFilter.GaussianBlur(radius=1.2))
    return np.array(card.resize((W, H), Image.Resampling.LANCZOS), dtype=np.float32) / 255.0


def deepen_ink(out: np.ndarray, use_ink: np.ndarray) -> None:
    """Push rank/suit ink darker so red and black read clearly on felt."""
    if not np.any(use_ink):
        return
    r, g, b = out[..., 0], out[..., 1], out[..., 2]
    red = use_ink & (r > g + 12.0) & (r > b + 12.0)
    black = use_ink & ~red
    for c in range(3):
        out[black, c] *= 0.68
    out[red, 0] = np.clip(out[red, 0] * 1.06 + 8.0, 0, 255)
    out[red, 1] *= 0.42
    out[red, 2] *= 0.42


def composite(face_rgba: np.ndarray, bg: np.ndarray, card_a: np.ndarray) -> np.ndarray:
    r, g, b, a = face_rgba[..., 0], face_rgba[..., 1], face_rgba[..., 2], face_rgba[..., 3]
    out = np.zeros_like(face_rgba, dtype=np.float32)

    transparent = a < 8
    mx = np.maximum(np.maximum(r, g), b)
    mn = np.minimum(np.minimum(r, g), b)
    mean = (r + g + b) / 3.0
    near_white = (r >= 230) & (g >= 230) & (b >= 230)
    neutral_gray = ((mx - mn) <= 18) & (mean >= 150) & (mean <= 235)
    paper = near_white | neutral_gray

    use_bg = (~transparent) & paper
    use_ink = (~transparent) & (~paper)

    out[use_bg, 0] = bg[use_bg, 0]
    out[use_bg, 1] = bg[use_bg, 1]
    out[use_bg, 2] = bg[use_bg, 2]
    out[use_bg, 3] = a[use_bg]

    whiteness = mn / 255.0
    sat = (mx - mn) / 255.0
    ink_a = np.clip(np.maximum(1.0 - whiteness, sat * 0.95) * 1.15, 0.0, 1.0)
    for c in range(3):
        out[use_ink, c] = (
            face_rgba[use_ink, c] * ink_a[use_ink] + bg[use_ink, c] * (1.0 - ink_a[use_ink])
        )
    out[use_ink, 3] = a[use_ink]

    deepen_ink(out, use_ink)

    out[..., 3] = out[..., 3] * card_a
    gone = out[..., 3] < 12
    out[gone, 0:3] = 0
    out[gone, 3] = 0
    return np.clip(out, 0, 255).astype(np.uint8)


def main() -> None:
    bg_full = Image.open(BG_PATH)
    card_a = card_alpha_from_bg(bg_full)
    bg = np.array(
        bg_full.convert("RGB").resize((W, H), Image.Resampling.LANCZOS),
        dtype=np.float32,
    )
    faces = sorted(SRC_DIR.glob("*.png"))
    if len(faces) != 52:
        raise SystemExit(f"expected 52 Kenney faces in {SRC_DIR}, found {len(faces)}")

    for src in faces:
        face = np.array(Image.open(src).convert("RGBA"), dtype=np.float32)
        if face.shape[0] != H or face.shape[1] != W:
            raise SystemExit(f"unexpected size {src} {face.shape}")
        baked = Image.fromarray(composite(face, bg, card_a), "RGBA")
        for out_dir in OUT_DIRS:
            out_dir.mkdir(parents=True, exist_ok=True)
            baked.save(out_dir / src.name, optimize=True)
        if src.name in PREVIEW_FACES:
            PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
            baked.save(PREVIEW_DIR / src.name, optimize=True)

    print(f"baked {len(faces)} faces -> {[str(d.relative_to(ROOT)) for d in OUT_DIRS]}")


if __name__ == "__main__":
    main()
