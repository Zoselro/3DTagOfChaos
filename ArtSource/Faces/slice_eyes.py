#!/usr/bin/env python3
"""Slice the four-character eye expression sheet into per-character atlases.

Usage:
    python3 slice_eyes.py <source_sheet.png> [--out <dir>] [--debug]

Source layout (rows top->bottom): Macaron, Montblanc, Lemonade, Bungeo.
Source columns (left->right): angry, sad, laugh, default, duplicate (dropped).
Output atlas: one row of 4 cells in enum order 0 default, 1 angry, 2 sad, 3 laugh.

The sheet has a baked-in light checkerboard background (alpha is all 255).
Background is detected per pixel by texture and tint (the checker is noisy and
slightly bluish; Macaron's near-white brows are smooth and slightly warm), then
cleaned with connected-component analysis so brows, glasses frames, the
monocle and its chain survive, and finally edges are feathered and the
background colour is unmixed from the semi-transparent fringe.

Requires only Pillow and numpy.
"""
import argparse
import json
import os
from collections import deque

import numpy as np
from PIL import Image

NAMES = ["Macaron", "Montblanc", "Lemonade", "Bungeo"]
# source column index for each output slot (0 default, 1 angry, 2 sad, 3 laugh)
SLOT_ORDER = ["default", "angry", "sad", "laugh"]
SRC_COL_FOR_SLOT = [3, 0, 1, 2]
SRC_COLS = 5
# The source draws Lemonade's laugh cell with Bungeo-like yellow brows and a
# brown "> <". Recolour it from her default cell (user decision 2026-12-07).
RECOLOR = {"Lemonade": {"slot": 3, "from_slot": 0}}
# The source gives Montblanc a flat monocle and chain on his right eye, but his
# 3D model already has one (user decision 2026-12-07). Rebuild the right half
# of every cell by mirroring the left half about the cell centre.
MIRROR_LEFT = {"Montblanc"}
# Lemonade's angry / sad cells differ from her default only by the lashes, which
# is unreadable at in-game size (user decision 2026-12-07). Rebuild them from
# the default eye with a cut upper lid, a lid line and a thick brow.
LID_CELLS = {"Lemonade": {"from_slot": 0, "cells": {1: "angry", 2: "sad"}}}
LID = {
    # cut line, as a fraction of the eye height from the top: (outer, inner)
    "angry": {"cut": (0.20, 0.52), "brow_gap": 50, "brow_tilt": (-14, 6)},
    "sad": {"cut": (0.50, 0.20), "brow_gap": 50, "brow_tilt": (12, -10)},
}
LID_RADIUS = 6.5     # lid line half thickness (atlas px), close to the eye rim
# Thin pink brows vanish on her pink face and white glass hair (user decision
# 2026-12-07): every Lemonade cell gets a thick, near-black wine brow.
BROW_RADIUS = 21.0   # brow half thickness (about twice the old 11)
BROW_TONE = {"dark": (30, 0, 8), "mid": (58, 2, 24), "light": (118, 14, 62)}
BROW_SEGMENTS = 32   # polyline resolution of a curved brow
BROW_MARGIN = 24     # min distance (atlas px) from the brow to the cell edge
# brows for cells taken straight from the sheet: (left-eye polyline arch in px,
# gap in px between the brow underside and the highest eye part)
BROW_CELLS = {"Lemonade": {0: {"bulge": 9, "gap": 14}, 3: {"bulge": 26, "gap": 22}}}
# the laugh cell's source brows are replaced, so they are cut out first
BROW_REPLACE = {"Lemonade": {3}}
BROW_SPECK_AREA = 400   # leftover pieces of a replaced brow smaller than this are dropped
BROW_GLOW_LUM = 170     # edge pixels lighter than this are leftover glow, not the strokes
BROW_BULGE_LID = 5   # slight roundness of the angry / sad brows
LASH_TONE_FRACTION = 0.45   # darker share of the default cell used as the brow palette

CELL_W = 512
CELL_H = 512
SCALE = 2.0          # uniform for every character (source px -> atlas px)
FEATHER_SIGMA = 0.9  # source px
MIN_OBJECT_AREA = 80     # smaller object specks in the background are noise
MAX_HOLE_AREA = 120      # smaller enclosed islands are highlights, filled (their own edge makes them look noisy)
RIM_MIN_LEVEL = 200      # glow rim: min channel above this
RIM_MAX_CHROMA = 16
RIM_MAX_WARM = 4.0       # Macaron's brows are pink-tinted (R-B > 4 per pixel)
PEEL_STEPS = 3           # peel light, low-chroma rim pixels off the sprite edge
PEEL_MIN_LEVEL = 190
PEEL_MAX_CHROMA = 60
MAX_GLOW_SPOT = 60       # smaller smooth islands are specular spots, kept
GLOW_RING_LEVEL = 170    # islands framed darker than this are trapped glow
GLOW_MIN_ASPECT = 2.5    # islands longer than this ratio are strips, not highlights
ISLAND_TEXTURE_SD = 4.0  # enclosed islands noisier than this are checker
UNMIX_COLOR = (250, 250, 252)
EDGE_BAND = 1            # px from the edge treated as mixed with the glow
COLOR_ALPHA_MIN_DIST = 60
GLOW_MIN_LEVEL = 200     # trapped glow strip: light and weakly tinted
GLOW_MAX_CHROMA = 45
GLOW_STRIP_RADIUS = 3    # strips thinner than ~2*r px are glow


def box_mean(x, r):
    k = 2 * r + 1
    p = np.pad(x, r, mode="edge")
    c = np.pad(p.cumsum(0).cumsum(1), ((1, 0), (1, 0)))
    return (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)


def gaussian_blur(x, sigma):
    r = max(1, int(round(sigma * 3)))
    t = np.arange(-r, r + 1, dtype=np.float64)
    g = np.exp(-(t * t) / (2 * sigma * sigma))
    g /= g.sum()
    p = np.pad(x, ((r, r), (0, 0)), mode="edge")
    y = sum(g[i] * p[i:i + x.shape[0], :] for i in range(2 * r + 1))
    p = np.pad(y, ((0, 0), (r, r)), mode="edge")
    return sum(g[i] * p[:, i:i + x.shape[1]] for i in range(2 * r + 1))


def label(mask):
    """4-connected component labelling. Returns (labels, sizes, touches_border)."""
    h, w = mask.shape
    lab = np.zeros((h, w), dtype=np.int32)
    flat = mask.ravel()
    labf = lab.ravel()
    sizes = [0]
    border = [False]
    cur = 0
    for start in np.flatnonzero(flat):
        if labf[start]:
            continue
        cur += 1
        labf[start] = cur
        q = deque([start])
        n = 0
        touch = False
        while q:
            i = q.popleft()
            n += 1
            y, x = divmod(i, w)
            if y == 0 or x == 0 or y == h - 1 or x == w - 1:
                touch = True
            for j, ok in ((i - w, y > 0), (i + w, y < h - 1), (i - 1, x > 0), (i + 1, x < w - 1)):
                if ok and flat[j] and not labf[j]:
                    labf[j] = cur
                    q.append(j)
        sizes.append(n)
        border.append(touch)
    return lab, np.array(sizes), np.array(border)


def pixel_features(rgb):
    a = rgb.astype(np.float64)
    lum = a.mean(2)
    mn = a.min(2)
    chroma = a.max(2) - mn
    m = box_mean(lum, 3)
    sd = np.sqrt(np.maximum(box_mean(lum * lum, 3) - m * m, 0))
    warm7 = box_mean(a[..., 0] - a[..., 2], 3)
    warm1 = a[..., 0] - a[..., 2]
    return mn, chroma, sd, warm7, warm1


def background_mask(rgb):
    """Candidate background: light, nearly grey, and not pink-tinted.

    This is deliberately aggressive: it also catches the white glow rim the
    sheet has around every sprite and white specular highlights. Highlights are
    restored in clean_mask because they are enclosed and smooth.
    """
    mn, chroma, sd, warm7, warm1 = pixel_features(rgb)
    checker = (mn > 185) & (chroma < 24) & ((warm7 < -1.0) | ((sd > 5.0) & (warm7 < 1.5)))
    rim = (mn > RIM_MIN_LEVEL) & (chroma < RIM_MAX_CHROMA) & (warm1 <= RIM_MAX_WARM)
    # glow trapped between two parts (brow over pupil) is tinted by its
    # neighbours, so colour alone misses it. It is thin, while light parts
    # such as Macaron's brows are thick: remove light pixels that do not
    # survive a morphological opening.
    light = (mn > GLOW_MIN_LEVEL) & (chroma < GLOW_MAX_CHROMA)
    opened = dilate(erode(light, GLOW_STRIP_RADIUS), GLOW_STRIP_RADIUS)
    strip = light & ~opened
    return checker | rim | strip, sd, mn, chroma


def _shift_any(m, r, fn):
    out = m.copy()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dy * dy + dx * dx > r * r:
                continue
            sh = np.zeros_like(m) if fn is np.logical_or else np.ones_like(m)
            ys = slice(max(dy, 0), m.shape[0] + min(dy, 0))
            yd = slice(max(-dy, 0), m.shape[0] + min(-dy, 0))
            xs = slice(max(dx, 0), m.shape[1] + min(dx, 0))
            xd = slice(max(-dx, 0), m.shape[1] + min(-dx, 0))
            sh[yd, xd] = m[ys, xs]
            out = fn(out, sh)
    return out


def erode(m, r):
    return _shift_any(m, r, np.logical_and)


def dilate(m, r):
    return _shift_any(m, r, np.logical_or)


def clean_mask(bg, sd, mn, chroma):
    """Connected-component cleanup of the background candidate."""
    # background islands: keep as background if they touch the border, or are
    # enclosed but textured (checker seen through glasses / monocle / chain);
    # smooth enclosed islands are highlights on the sprite and stay opaque.
    lab, sizes, touch = label(bg)
    n = len(sizes)
    sd_sum = np.bincount(lab.ravel(), weights=sd.ravel(), minlength=n)
    mean_sd = sd_sum / np.maximum(sizes, 1)
    textured = (mean_sd > ISLAND_TEXTURE_SD) & (sizes >= MAX_HOLE_AREA)
    # smooth islands framed by dark / saturated parts (pupil, gold ring) are
    # the white glow trapped between parts, not highlights. Brow highlights
    # are framed by the light brow itself.
    ring_lab = np.zeros_like(lab)
    r = 2
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            sh = np.roll(np.roll(lab, dy, 0), dx, 1)
            ring_lab = np.maximum(ring_lab, sh)
    ring_lab[bg] = 0
    ring_n = np.bincount(ring_lab.ravel(), minlength=n)
    ring_mn = np.bincount(ring_lab.ravel(), weights=mn.ravel(), minlength=n) / np.maximum(ring_n, 1)
    # trapped glow is a long thin strip; specular highlights are compact blobs
    yy, xx = np.indices(lab.shape)
    lf = lab.ravel()
    cnt = np.maximum(sizes, 1).astype(np.float64)
    my = np.bincount(lf, weights=yy.ravel(), minlength=n) / cnt
    mx = np.bincount(lf, weights=xx.ravel(), minlength=n) / cnt
    syy = np.bincount(lf, weights=(yy * yy).ravel(), minlength=n) / cnt - my * my
    sxx = np.bincount(lf, weights=(xx * xx).ravel(), minlength=n) / cnt - mx * mx
    sxy = np.bincount(lf, weights=(xx * yy).ravel(), minlength=n) / cnt - mx * my
    tr = syy + sxx
    disc = np.sqrt(np.maximum((syy - sxx) ** 2 / 4 + sxy * sxy, 0))
    l1 = tr / 2 + disc
    l2 = np.maximum(tr / 2 - disc, 1e-6)
    elongated = np.sqrt(l1 / l2) > GLOW_MIN_ASPECT
    trapped_glow = (sizes >= MAX_GLOW_SPOT) & (ring_mn < GLOW_RING_LEVEL) & elongated
    is_bg = touch | textured | trapped_glow
    is_bg[0] = False
    obj = ~is_bg[lab]
    # peel the blended glow rim: light, greyish pixels on the outer edge
    peelable = (mn > PEEL_MIN_LEVEL) & (chroma < PEEL_MAX_CHROMA)
    for _ in range(PEEL_STEPS):
        out = ~obj
        edge = np.zeros_like(obj)
        edge[1:] |= out[:-1]
        edge[:-1] |= out[1:]
        edge[:, 1:] |= out[:, :-1]
        edge[:, :-1] |= out[:, 1:]
        obj &= ~(edge & peelable)
    # drop small object specks (checker noise)
    lab, sizes, _ = label(obj)
    small = sizes < MIN_OBJECT_AREA
    small[0] = False
    obj[small[lab]] = False
    return obj


def soft_alpha(obj, rgb, bg_color):
    """Feathered alpha plus colour decontamination of the edge band.

    Edge pixels are a mix of the sprite colour and the white glow. For each
    edge pixel the nearest interior colour Ci is propagated outwards, then the
    pixel is treated as C = a*Ci + (1-a)*W and solved for a. Where Ci is itself
    close to white (Macaron's brows) the geometric feather is used instead.
    """
    a = rgb.astype(np.float64)
    geo = gaussian_blur(obj.astype(np.float64), FEATHER_SIGMA)
    geo = np.clip((geo - 0.15) / 0.7, 0.0, 1.0)
    interior = erode(obj, EDGE_BAND)
    ci = np.where(interior[..., None], a, 0.0)
    have = interior.astype(np.float64)
    acc_c, acc_w = ci.copy(), have.copy()
    for _ in range(EDGE_BAND + 3):
        sc = np.zeros_like(acc_c)
        sw = np.zeros_like(acc_w)
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1), (0, 0)):
            sc += np.roll(np.roll(acc_c, dy, 0), dx, 1)
            sw += np.roll(np.roll(acc_w, dy, 0), dx, 1)
        fill = (acc_w == 0) & (sw > 0)
        acc_c[fill] = sc[fill] / sw[fill][..., None]
        acc_w[fill] = 1.0
    w = bg_color[None, None, :]
    d_int = w - acc_c
    d_pix = w - a
    den = (d_int * d_int).sum(2)
    a_col = np.clip((d_pix * d_int).sum(2) / np.maximum(den, 1e-6), 0.0, 1.0)
    use_col = (den > COLOR_ALPHA_MIN_DIST ** 2) & (acc_w > 0) & ~interior
    alpha = np.where(use_col, np.minimum(geo, a_col), geo)
    alpha[interior] = 1.0
    color = np.where(use_col[..., None], acc_c, a)
    # light parts: plain unmix against the glow colour
    al = np.maximum(alpha, 1e-3)[..., None]
    un = np.clip((a - (1.0 - al) * w) / al, 0, 255)
    color = np.where((~use_col & (alpha < 0.999))[..., None], un, color)
    return np.clip(color, 0, 255), alpha


def _lum(c):
    return c @ np.array([0.299, 0.587, 0.114])


def _ramp(ref_rgb, bins=32):
    """Mean reference colour per luminance bin -> smooth luminance->colour ramp."""
    l = _lum(ref_rgb)
    lo, hi = np.quantile(l, 0.02), np.quantile(l, 0.98)
    edges = np.linspace(lo, hi, bins + 1)
    idx = np.clip(np.digitize(l, edges) - 1, 0, bins - 1)
    keys, cols = [], []
    for i in range(bins):
        m = idx == i
        if m.sum() >= 3:
            keys.append(_lum(ref_rgb[m].mean(0)))
            cols.append(ref_rgb[m].mean(0))
    return np.array(keys), np.array(cols)


def _ramp_map(src_rgb, ref_rgb):
    """Recolour by luminance: the source shading range is stretched onto the
    reference ramp, so the 3D shading is kept and only the palette changes."""
    if len(src_rgb) == 0:
        return src_rgb
    keys, cols = _ramp(ref_rgb)
    l = _lum(src_rgb)
    s_lo, s_hi = np.quantile(l, 0.02), np.quantile(l, 0.98)
    t = np.clip((l - s_lo) / max(s_hi - s_lo, 1e-6), 0.0, 1.0)
    tl = keys[0] + t * (keys[-1] - keys[0])
    return np.stack([np.interp(tl, keys, cols[:, c]) for c in range(3)], axis=1)


def recolor_cell(atlas, slot, from_slot):
    """Recolour one atlas cell with the palette of another cell of the same atlas.

    Yellow parts (brows) take the darker tones of the reference (lashes and
    brows); everything else (the eye shapes) takes the reference eye ramp
    (dark rim, mid tone, highlight). Alpha is untouched.
    """
    cell = atlas[:, slot * CELL_W:(slot + 1) * CELL_W]
    ref = atlas[:, from_slot * CELL_W:(from_slot + 1) * CELL_W]
    ref_rgb = ref[ref[..., 3] >= 250][:, :3].astype(np.float64)
    ref_l = _lum(ref_rgb)
    lash_rgb = ref_rgb[ref_l <= np.quantile(ref_l, LASH_TONE_FRACTION)]
    eye_rgb = ref_rgb
    rgb = cell[..., :3].astype(np.float64)
    vis = cell[..., 3] > 0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    core = vis & (g - b > 35) & (r > 140)
    dark = vis & (_lum(rgb) < 110) & ~core
    # brow edge pixels are blended and lose their yellow; grow the brow region
    yellow = dilate(core, 3) & vis & ~dilate(dark, 1)
    other = vis & ~yellow
    out = rgb.copy()
    out[yellow] = _ramp_map(rgb[yellow], lash_rgb)
    out[other] = _ramp_map(rgb[other], eye_rgb)
    cell[..., :3] = np.clip(out, 0, 255).round().astype(np.uint8)
    return yellow


def _palette(ref):
    """Dark / mid / light tones of a cell (rim, body, highlight side)."""
    px = ref[ref[..., 3] >= 250][:, :3].astype(np.float64)
    l = _lum(px)
    o = np.argsort(l)
    n = len(o)

    def band(a, b):
        return px[o[int(a * n):max(int(b * n), int(a * n) + 1)]].mean(0)
    return band(0.02, 0.10), band(0.18, 0.30), band(0.50, 0.62)


def _segment_dist(xx, yy, p0, p1):
    d = p1 - p0
    t = np.clip(((xx - p0[0]) * d[0] + (yy - p0[1]) * d[1]) / max(d @ d, 1e-6), 0.0, 1.0)
    return np.hypot(xx - (p0[0] + t * d[0]), yy - (p0[1] + t * d[1]))


def _tube(shape, p0, p1, radius, dark, mid, light):
    """Antialiased capsule shaded like the sheet's rounded strokes.

    Returns premultiplied RGBA (float, 0..1)."""
    h, w = shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    dist = _segment_dist(xx, yy, p0, p1)
    alpha = np.clip(radius + 0.5 - dist, 0.0, 1.0)
    d = p1 - p0
    nrm = np.array([d[1], -d[0]]) / max(np.hypot(*d), 1e-6)
    if nrm[1] > 0:
        nrm = -nrm  # point upwards (image y grows downwards)
    v = np.clip(((xx - p0[0]) * nrm[0] + (yy - p0[1]) * nrm[1]) / radius, -1.0, 1.0)
    hi = np.clip(1.0 - np.abs(v - 0.35) / 0.65, 0.0, 1.0) ** 1.5
    lo = np.clip(-v, 0.0, 1.0)
    col = mid[None, None, :] * (1 - hi[..., None]) + light[None, None, :] * hi[..., None]
    col = col * (1 - lo[..., None] * 0.6) + dark[None, None, :] * (lo[..., None] * 0.6)
    edge = np.clip((dist - radius * 0.6) / (radius * 0.4), 0.0, 1.0)
    col = col * (1 - edge[..., None]) + dark[None, None, :] * edge[..., None]
    out = np.zeros((h, w, 4))
    out[..., :3] = col / 255.0 * alpha[..., None]
    out[..., 3] = alpha
    return out


def _brow_tone():
    return tuple(np.array(BROW_TONE[k], dtype=np.float64) for k in ("dark", "mid", "light"))


def _curve_tube(shape, p0, p1, bulge, radius, dark, mid, light):
    """Thick shaded stroke along a quadratic arc from p0 to p1.

    Same shading as _tube (highlight on the upper side, dark rim), with the
    normal taken from the nearest polyline segment. `bulge` lifts the middle
    of the arc upwards by that many px. The stroke tapers slightly towards
    both ends. Returns premultiplied RGBA (float, 0..1)."""
    h, w = shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    d = p1 - p0
    up = np.array([d[1], -d[0]]) / max(np.hypot(*d), 1e-6)
    if up[1] > 0:
        up = -up
    ctrl = (p0 + p1) / 2.0 + up * (2.0 * bulge)
    ts = np.linspace(0.0, 1.0, BROW_SEGMENTS + 1)
    pts = ((1 - ts) ** 2)[:, None] * p0 + (2 * (1 - ts) * ts)[:, None] * ctrl + (ts ** 2)[:, None] * p1
    best = np.full((h, w), np.inf)
    v = np.zeros((h, w))
    rad = np.zeros((h, w))
    for i in range(BROW_SEGMENTS):
        a, b = pts[i], pts[i + 1]
        sd = b - a
        t = np.clip(((xx - a[0]) * sd[0] + (yy - a[1]) * sd[1]) / max(sd @ sd, 1e-6), 0.0, 1.0)
        dist = np.hypot(xx - (a[0] + t * sd[0]), yy - (a[1] + t * sd[1]))
        nrm = np.array([sd[1], -sd[0]]) / max(np.hypot(*sd), 1e-6)
        if nrm[1] > 0:
            nrm = -nrm
        g = (i + t) / BROW_SEGMENTS
        r = radius * (0.8 + 0.2 * np.sin(np.pi * g))
        m = dist < best
        best = np.where(m, dist, best)
        rad = np.where(m, r, rad)
        v = np.where(m, (xx - a[0]) * nrm[0] + (yy - a[1]) * nrm[1], v)
    alpha = np.clip(rad + 0.5 - best, 0.0, 1.0)
    v = np.clip(v / rad, -1.0, 1.0)
    hi = np.clip(1.0 - np.abs(v - 0.35) / 0.65, 0.0, 1.0) ** 1.5
    lo = np.clip(-v, 0.0, 1.0)
    col = mid[None, None, :] * (1 - hi[..., None]) + light[None, None, :] * hi[..., None]
    col = col * (1 - lo[..., None] * 0.6) + dark[None, None, :] * (lo[..., None] * 0.6)
    edge = np.clip((best - rad * 0.6) / (rad * 0.4), 0.0, 1.0)
    col = col * (1 - edge[..., None]) + dark[None, None, :] * edge[..., None]
    out = np.zeros((h, w, 4))
    out[..., :3] = col / 255.0 * alpha[..., None]
    out[..., 3] = alpha
    return out


def _eye_ellipse(src_alpha):
    """Eye ellipse (cx, ax, cy, by) of a left-half cell from its solid body."""
    solid = src_alpha > 0.5
    body = dilate(erode(solid, 14), 14)
    widths = body.sum(1)
    rows = np.nonzero(widths)[0]
    bottom = rows.max()
    lower = rows[rows > (rows.min() + bottom) // 2 - 20]
    r0 = lower[np.argmax(widths[lower])]
    cols = np.nonzero(body[r0])[0]
    cx, ax = (cols.min() + cols.max()) / 2.0, (cols.max() - cols.min() + 1) / 2.0
    return cx, ax, float(r0), float(bottom - r0)


def _check_margin(layer, what):
    ys, xs = np.nonzero(layer[..., 3] > 0.01)
    w = layer.shape[1]
    if ys.min() < BROW_MARGIN or xs.min() < BROW_MARGIN:
        raise RuntimeError("%s brow too close to the cell edge" % what)
    if xs.max() > w - 3:
        raise RuntimeError("%s brow crosses the cell centre" % what)


def add_brow_cell(atlas, slot, cfg, replace_mask=None):
    """Draw a symmetric thick brow pair over a cell taken from the sheet.

    The brow arc is placed over the left eye, its underside `gap` px above the
    highest eye part (lashes included), then mirrored for the right eye."""
    half = CELL_W // 2
    cell = atlas[:, slot * CELL_W:(slot + 1) * CELL_W]
    if replace_mask is not None:
        cut = dilate(replace_mask, 2)
        cell[cut] = 0
        # the brows' faint glow fringe is left as loose specks: keep only the
        # large parts (the eye strokes)
        lab, sizes, _ = label(cell[..., 3] > 0)
        small = sizes < BROW_SPECK_AREA
        small[0] = False
        cell[small[lab]] = 0
        # and the light glow threads still hanging on the stroke edges
        light = _lum(cell[..., :3].astype(np.float64)) > BROW_GLOW_LUM
        cell[light & ~erode(cell[..., 3] > 250, 2)] = 0
        # thin slivers do not survive an opening; the thick strokes do
        cell[~dilate(erode(cell[..., 3] > 128, 4), 7)] = 0
    left = cell[:, :half]
    vis = left[..., 3] > 8
    ys, xs = np.nonzero(vis)
    top = ys.min()
    x0, x1 = xs.min(), xs.max()
    if replace_mask is None:
        cx, ax, _, _ = _eye_ellipse(left[..., 3].astype(np.float64) / 255.0)
        x0, x1 = cx - ax * 1.05, cx + ax * 1.05
    else:
        x0, x1 = x0 - 6.0, x1 + 6.0
    y = top - cfg["gap"] - BROW_RADIUS
    p0 = np.array([x0, y + 4.0])   # outer end a touch lower: soft round shape
    p1 = np.array([x1, y])
    dark, mid, light = _brow_tone()
    layer = _curve_tube((CELL_H, half), p0, p1, cfg["bulge"], BROW_RADIUS, dark, mid, light)
    _check_margin(layer, "slot %d" % slot)
    layer = np.concatenate([layer, layer[:, ::-1]], axis=1)
    pm = cell.astype(np.float64) / 255.0
    pm[..., :3] *= pm[..., 3:4]
    pm = _over(pm, layer)
    al = pm[..., 3:4]
    rgb = np.where(al > 1e-4, pm[..., :3] / np.maximum(al, 1e-4), 0.0)
    out = np.dstack([rgb * 255.0, al[..., 0] * 255.0])
    atlas[:, slot * CELL_W:(slot + 1) * CELL_W] = np.clip(out, 0, 255).round().astype(np.uint8)


def _over(dst, src):
    """Premultiplied 'over'."""
    return src + dst * (1.0 - src[..., 3:4])


def build_lid_cell(atlas, slot, from_slot, kind):
    """Build an expression cell from the default eye with a cut upper lid.

    The left eye is processed and mirrored, so both eyes are symmetric.
    """
    half = CELL_W // 2
    ref = atlas[:, from_slot * CELL_W:(from_slot + 1) * CELL_W]
    dark, mid, light = _palette(ref)
    src = ref[:, :half].astype(np.float64) / 255.0
    h, w = src.shape[:2]
    # eye ellipse from the solid body (lashes removed by an opening)
    cx, ax, cy, by = _eye_ellipse(src[..., 3])
    top = cy - by
    eh = 2.0 * by
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float64)
    q = np.sqrt(((xx - cx) / ax) ** 2 + ((yy - cy) / by) ** 2)
    keep_ellipse = np.clip((1.035 - q) / 0.03, 0.0, 1.0)
    # cut line: outer side is the left (away from the nose) for the left eye
    co, ci = LID[kind]["cut"]
    p_out = np.array([cx - ax * 1.1, top + co * eh])
    p_in = np.array([cx + ax * 1.1, top + ci * eh])
    d = p_in - p_out
    nrm = np.array([d[1], -d[0]]) / np.hypot(*d)
    if nrm[1] > 0:
        nrm = -nrm
    sdist = (xx - p_out[0]) * nrm[0] + (yy - p_out[1]) * nrm[1]
    keep_cut = np.clip(0.5 - sdist, 0.0, 1.0)
    a = src[..., 3] * keep_ellipse * keep_cut
    pm = np.zeros((h, w, 4))
    pm[..., :3] = src[..., :3] * a[..., None]
    pm[..., 3] = a
    # lid line between the two points where the cut meets the eye outline
    ts = np.linspace(0.0, 1.0, 400)
    pts = p_out[None, :] + ts[:, None] * d[None, :]
    qq = np.sqrt(((pts[:, 0] - cx) / ax) ** 2 + ((pts[:, 1] - cy) / by) ** 2)
    inside = np.nonzero(qq <= 1.0)[0]
    l0, l1 = pts[inside[0]], pts[inside[-1]]
    pm = _over(pm, _tube((h, w), l0, l1, LID_RADIUS, dark, dark * 0.3 + mid * 0.7, light))
    # brow: the lid direction lifted by a gap, with extra tilt
    gap = LID[kind]["brow_gap"]
    to, ti = LID[kind]["brow_tilt"]
    b0 = np.array([cx - ax * 0.95, p_out[1] + (l0[0] - p_out[0]) * d[1] / d[0] - gap + to])
    b1 = np.array([cx + ax * 1.0, p_out[1] + (cx + ax * 1.0 - p_out[0]) * d[1] / d[0] - gap + ti])
    bd, bm, bl = _brow_tone()
    brow = _curve_tube((h, w), b0, b1, BROW_BULGE_LID, BROW_RADIUS, bd, bm, bl)
    _check_margin(brow, kind)
    pm = _over(pm, brow)
    al = pm[..., 3:4]
    rgb = np.where(al > 1e-4, pm[..., :3] / np.maximum(al, 1e-4), 0.0)
    left = np.dstack([rgb * 255.0, al[..., 0] * 255.0])
    left = np.clip(left, 0, 255).round().astype(np.uint8)
    cell = np.concatenate([left, left[:, ::-1]], axis=1)
    atlas[:, slot * CELL_W:(slot + 1) * CELL_W] = cell


def find_bands(profile, count, min_gap=6):
    """Split a 1D occupancy profile into `count` bands separated by empty gaps."""
    occ = profile > 0
    bands = []
    i = 0
    n = len(occ)
    while i < n:
        if occ[i]:
            j = i
            while j < n and occ[j]:
                j += 1
            bands.append([i, j])
            i = j
        else:
            i += 1
    # ignore stray specks (bands with almost no mass)
    mass = [profile[b0:b1].sum() for b0, b1 in bands]
    bands = [b for b, m in zip(bands, mass) if m > 0.02 * max(mass)]
    # merge bands separated by tiny gaps until we have `count`
    while len(bands) > count:
        gaps = [bands[k + 1][0] - bands[k][1] for k in range(len(bands) - 1)]
        k = int(np.argmin(gaps))
        bands[k] = [bands[k][0], bands[k + 1][1]]
        del bands[k + 1]
    if len(bands) != count:
        raise RuntimeError("expected %d bands, found %d" % (count, len(bands)))
    return bands


def eye_pixels(rgb, row):
    """Pixels belonging to the eyeballs (not brows/glasses/monocle)."""
    a = rgb.astype(np.float64)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    lum = a.mean(2)
    chroma = a.max(2) - a.min(2)
    dark_warm = (lum < 125) & (chroma > 14) & (r >= b - 10)   # brown / purple pupils
    pink = (r > 150) & (g < 120) & (b > 70) & (r - g > 70)     # Lemonade pink eyes
    gold = (g - b > 45) & (r - b > 60) & (lum > 95)            # brows, monocle, chain
    m = (dark_warm | pink) & ~gold
    return m


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("source")
    ap.add_argument("--out", default=os.path.dirname(os.path.abspath(__file__)))
    ap.add_argument("--debug", action="store_true")
    args = ap.parse_args()

    src = Image.open(args.source).convert("RGB")
    rgb = np.asarray(src)
    H, W = rgb.shape[:2]

    bg, sd, mn, chroma = background_mask(rgb)
    obj = clean_mask(bg, sd, mn, chroma)
    # sprite edges blend into the white glow rim, so unmix against near-white
    bg_color = np.array(UNMIX_COLOR, dtype=np.float64)
    color, alpha = soft_alpha(obj, rgb, bg_color)
    rgba = np.dstack([color, alpha * 255.0]).round().astype(np.uint8)
    if args.debug:
        Image.fromarray(rgba).save(os.path.join(args.out, "_debug_cutout.png"))

    rows = find_bands(obj.sum(1), len(NAMES))
    eyes = eye_pixels(rgb, None) & obj

    layout = {
        "source": os.path.basename(args.source),
        "cellSize": [CELL_W, CELL_H],
        "atlasSize": [CELL_W * len(SLOT_ORDER), CELL_H],
        "cellOrder": SLOT_ORDER,
        "sourceScale": SCALE,
        "uvNote": "x from left, y from top, normalised to one cell; eyeCenter is the midpoint of the two eyeballs and is placed at the cell centre",
        "characters": {},
    }

    for ri, name in enumerate(NAMES):
        y0, y1 = rows[ri]
        band_obj = obj[y0:y1]
        cols = find_bands(band_obj.sum(0), SRC_COLS)
        atlas = np.zeros((CELL_H, CELL_W * len(SLOT_ORDER), 4), dtype=np.uint8)
        dists = []
        line_off = []
        clipped = []
        for slot, sc in enumerate(SRC_COL_FOR_SLOT):
            x0, x1 = cols[sc]
            # widen the crop region to the midpoint gaps so nothing is lost
            cx0 = (cols[sc - 1][1] + x0) // 2 if sc > 0 else 0
            cx1 = (x1 + cols[sc + 1][0]) // 2 if sc < SRC_COLS - 1 else W
            cy0 = (rows[ri - 1][1] + y0) // 2 if ri > 0 else 0
            cy1 = (y1 + rows[ri + 1][0]) // 2 if ri < len(NAMES) - 1 else H
            e = eyes[cy0:cy1, cx0:cx1]
            ys, xs = np.nonzero(e)
            mid = (x0 + x1) / 2.0 - cx0
            left = xs < mid
            lc = np.array([xs[left].mean(), ys[left].mean()])
            rc = np.array([xs[~left].mean(), ys[~left].mean()])
            center = (lc + rc) / 2.0 + np.array([cx0, cy0])
            if name in MIRROR_LEFT:
                # mirrored about the cell centre: right eye = reflected left eye
                # keep the horizontal centre; take the eye line from the left eye
                lc_src_x = lc[0] + cx0
                dists.append(float(2.0 * (center[0] - lc_src_x)))
                center[1] = lc[1] + cy0
                line_off.append(0.0)
            else:
                dists.append(float(rc[0] - lc[0]))
                line_off.append(float((lc[1] + rc[1]) / 2.0 + cy0 - center[1]))
            # object bounding box in this cell region
            o = obj[cy0:cy1, cx0:cx1]
            oy, ox = np.nonzero(o)
            bx0, bx1 = ox.min() + cx0, ox.max() + cx0 + 1
            by0, by1 = oy.min() + cy0, oy.max() + cy0 + 1
            half_w = CELL_W / (2 * SCALE)
            half_h = CELL_H / (2 * SCALE)
            if (bx0 < center[0] - half_w or bx1 > center[0] + half_w or
                    by0 < center[1] - half_h or by1 > center[1] + half_h):
                clipped.append(SLOT_ORDER[slot])
            # crop only this cell's region, centred on the eye midpoint
            reg = np.zeros_like(rgba)
            reg[cy0:cy1, cx0:cx1] = rgba[cy0:cy1, cx0:cx1]
            im = Image.fromarray(reg)
            # affine: atlas cell px -> source px
            inv = 1.0 / SCALE
            ox_ = center[0] - (CELL_W / 2.0) * inv
            oy_ = center[1] - (CELL_H / 2.0) * inv
            # premultiply to avoid dark/white halos when resampling
            pm = np.asarray(im).astype(np.float64)
            pm[..., :3] *= pm[..., 3:4] / 255.0
            chans = []
            for c in range(4):
                ch = Image.fromarray(pm[..., c].astype(np.float32), mode="F")
                ch = ch.transform((CELL_W, CELL_H), Image.AFFINE,
                                  (inv, 0, ox_, 0, inv, oy_), resample=Image.BICUBIC)
                chans.append(np.asarray(ch))
            cell = np.dstack(chans)
            a_ = np.clip(cell[..., 3], 0, 255)
            rgbc = np.where(a_[..., None] > 0.5, cell[..., :3] * 255.0 / np.maximum(a_[..., None], 1e-3), 0)
            cell = np.dstack([np.clip(rgbc, 0, 255), a_]).round().astype(np.uint8)
            if name in MIRROR_LEFT:
                half = CELL_W // 2
                cell[:, half:] = cell[:, :half][:, ::-1]
            atlas[:, slot * CELL_W:(slot + 1) * CELL_W] = cell
        if name in LID_CELLS:
            cfg = LID_CELLS[name]
            for slot, kind in cfg["cells"].items():
                build_lid_cell(atlas, slot, cfg["from_slot"], kind)
        brow_src = {}
        if name in RECOLOR:
            m = recolor_cell(atlas, RECOLOR[name]["slot"], RECOLOR[name]["from_slot"])
            brow_src[RECOLOR[name]["slot"]] = m
        # last, since the lid and recolour steps read the plain default cell
        for slot, bcfg in sorted(BROW_CELLS.get(name, {}).items(), reverse=True):
            mask = brow_src.get(slot) if slot in BROW_REPLACE.get(name, ()) else None
            add_brow_cell(atlas, slot, bcfg, mask)
        if clipped:
            print("WARNING %s clipped in %s" % (name, clipped))
        Image.fromarray(atlas).save(os.path.join(args.out, "Eyes_%s.png" % name), optimize=True)
        d = float(np.mean(dists)) * SCALE
        layout["characters"][name] = {
            "file": "Eyes_%s.png" % name,
            "rightHalfMirroredFromLeft": name in MIRROR_LEFT,
            "eyeCenter": [0.5, 0.5],
            "eyeLineY": round(0.5 + float(np.mean(line_off)) * SCALE / CELL_H, 4),
            "eyeDistance": round(d / CELL_W, 4),
            "eyeDistancePerCell": {SLOT_ORDER[i]: round(dists[i] * SCALE / CELL_W, 4) for i in range(4)},
        }
        print(name, "eye distance px", [round(x * SCALE, 1) for x in dists])

    with open(os.path.join(args.out, "layout.json"), "w") as f:
        json.dump(layout, f, indent=2)
        f.write("\n")

    # previews
    for tag, col in (("dark", (40, 36, 48)), ("light", (236, 226, 210))):
        tiles = [Image.open(os.path.join(args.out, "Eyes_%s.png" % n)) for n in NAMES]
        pw = tiles[0].width
        ph = sum(t.height for t in tiles)
        canvas = Image.new("RGBA", (pw, ph), col + (255,))
        y = 0
        for t in tiles:
            canvas.alpha_composite(t, (0, y))
            y += t.height
        if tag == "dark":
            # draw thin cell guides and centre cross for checking
            px = canvas.load()
            for i in range(1, len(SLOT_ORDER)):
                for yy in range(ph):
                    px[i * CELL_W, yy] = (90, 90, 110, 255)
            for k in range(len(NAMES)):
                for x in range(pw):
                    px[x, k * CELL_H] = (90, 90, 110, 255)
        canvas.convert("RGB").save(os.path.join(args.out, "preview_%s.png" % tag), optimize=True)


if __name__ == "__main__":
    main()
