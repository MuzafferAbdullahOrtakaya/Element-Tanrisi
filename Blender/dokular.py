"""
Element Tanrısı - döşenebilir (tileable) doku üretici. Python 3 + numpy + Pillow.

Üretilen dokular (hepsi bizim kodumuzla, harici kaynak yok):
  T_ArnavutKaldirimi.png / _N.png  : Arnavut kaldırımı taş yol (renk + normal), 1024 px, ~2 m alanı kaplar
  T_Siva.png / _N.png              : kireç sıva duvar (renk + normal), 512 px
  T_Ahsap.png                      : ahşap damar, 512 px
  T_Toprak.png                     : sıkışmış toprak, 512 px
  T_Kiremit.png                    : pişmiş toprak renk oynaması, 256 px

Kullanım: python3 dokular.py <cikti_klasoru>
"""
import os
import sys

import numpy as np
from PIL import Image

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
os.makedirs(OUT, exist_ok=True)
RNG = np.random.default_rng(7)


def periodic_noise(n, beta, seed):
    """FFT ile süzülmüş, kendiliğinden döşenebilir gürültü (0..1)."""
    rng = np.random.default_rng(seed)
    white = rng.normal(size=(n, n))
    f = np.fft.fft2(white)
    fx = np.fft.fftfreq(n)[:, None]
    fy = np.fft.fftfreq(n)[None, :]
    r = np.sqrt(fx * fx + fy * fy)
    r[0, 0] = 1.0
    f *= 1.0 / (r ** beta)
    f[0, 0] = 0
    out = np.real(np.fft.ifft2(f))
    out -= out.min()
    out /= max(out.max(), 1e-9)
    return out


def normal_from_height(h, strength):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5
    nx = -dx * strength
    ny = dy * strength  # Unity: yeşil kanal yukarı (OpenGL)
    nz = np.ones_like(h)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([nx / ln, ny / ln, nz / ln], axis=-1) * 0.5 + 0.5
    return (np.clip(rgb, 0, 1) * 255).astype(np.uint8)


def save(arr, name):
    Image.fromarray(arr).save(os.path.join(OUT, name))
    print("doku:", name)


def cobblestone(n=1024, cells=11):
    rng = np.random.default_rng(11)
    jitter = rng.uniform(0.15, 0.85, size=(cells, cells, 2))
    tint = rng.uniform(-1, 1, size=(cells, cells, 3))
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    u = xs / n * cells
    v = ys / n * cells
    cu = np.floor(u).astype(int)
    cv = np.floor(v).astype(int)
    f1 = np.full((n, n), 9.0, np.float32)
    f2 = np.full((n, n), 9.0, np.float32)
    id1 = np.zeros((n, n, 2), np.int32)
    for oy in (-1, 0, 1):
        for ox in (-1, 0, 1):
            gx = cu + ox
            gy = cv + oy
            wx = np.mod(gx, cells)
            wy = np.mod(gy, cells)
            px = gx + jitter[wy, wx, 0]
            py = gy + jitter[wy, wx, 1]
            # taşlar biraz yatay uzun: yol boyunca döşenmiş gibi
            d = np.sqrt(((u - px) * 0.85) ** 2 + ((v - py) * 1.1) ** 2)
            closer = d < f1
            f2 = np.where(closer, f1, np.minimum(f2, d))
            id1[..., 0] = np.where(closer, wx, id1[..., 0])
            id1[..., 1] = np.where(closer, wy, id1[..., 1])
            f1 = np.where(closer, d, f1)
    edge = f2 - f1
    grain = periodic_noise(n, 1.6, 3)
    fine = periodic_noise(n, 0.9, 4)
    stone = np.clip(edge / 0.16, 0, 1)
    dome = np.sqrt(np.clip(1.0 - (f1 / 0.75) ** 2, 0, 1))
    height = stone * (0.55 + 0.45 * dome) + 0.12 * grain * stone + 0.05 * fine
    mortar = 1.0 - np.clip(edge / 0.05, 0, 1)
    t = tint[id1[..., 1], id1[..., 0]]
    base = np.array([0.40, 0.37, 0.33])
    bright = 1.0 + 0.13 * t[..., 0:1]
    warm = 0.025 * t[..., 1:2]
    col = base[None, None, :] * bright + warm * np.array([1.0, 0.3, -0.6])[None, None, :]
    col = col * (0.82 + 0.3 * grain[..., None]) * (0.92 + 0.12 * fine[..., None])
    col = col * (0.85 + 0.25 * dome[..., None])
    dirt = np.array([0.2, 0.17, 0.13])
    col = col * (1 - mortar[..., None]) + dirt[None, None, :] * (0.7 + 0.4 * fine[..., None]) * mortar[..., None]
    save((np.clip(col, 0, 1) * 255).astype(np.uint8), "T_ArnavutKaldirimi.png")
    save(normal_from_height(height, 9.0), "T_ArnavutKaldirimi_N.png")


def plaster(n=512):
    a = periodic_noise(n, 1.9, 21)
    b = periodic_noise(n, 1.1, 22)
    c = periodic_noise(n, 2.6, 23)
    shade = 0.86 + 0.1 * a + 0.05 * b - 0.08 * np.clip(c - 0.6, 0, 1)
    col = np.array([0.80, 0.75, 0.66])[None, None, :] * shade[..., None]
    stain = np.clip((a - 0.62) * 3, 0, 1)[..., None]
    col = col * (1 - 0.18 * stain) + np.array([0.55, 0.47, 0.37])[None, None, :] * 0.18 * stain
    save((np.clip(col, 0, 1) * 255).astype(np.uint8), "T_Siva.png")
    save(normal_from_height(0.6 * a + 0.4 * b, 3.0), "T_Siva_N.png")


def wood(n=512):
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    warp = periodic_noise(n, 2.2, 31)
    rings = np.sin((ys / n * 2 * np.pi) * 14 + warp * 9.0)
    streak = periodic_noise(n, 1.0, 32)
    v = 0.5 + 0.25 * rings + 0.25 * (streak - 0.5)
    col = np.array([0.42, 0.29, 0.18])[None, None, :] * (0.75 + 0.45 * v[..., None])
    save((np.clip(col, 0, 1) * 255).astype(np.uint8), "T_Ahsap.png")


def dirt(n=512):
    a = periodic_noise(n, 1.7, 41)
    b = periodic_noise(n, 0.8, 42)
    col = np.array([0.36, 0.30, 0.23])[None, None, :] * (0.8 + 0.3 * a[..., None] + 0.12 * b[..., None])
    pebbles = np.clip((b - 0.8) * 6, 0, 1)[..., None]
    col = col * (1 - pebbles) + np.array([0.5, 0.47, 0.43])[None, None, :] * pebbles
    save((np.clip(col, 0, 1) * 255).astype(np.uint8), "T_Toprak.png")


def tile(n=256):
    a = periodic_noise(n, 1.5, 51)
    col = np.array([0.62, 0.30, 0.17])[None, None, :] * (0.8 + 0.35 * a[..., None])
    save((np.clip(col, 0, 1) * 255).astype(np.uint8), "T_Kiremit.png")


cobblestone()
plaster()
wood()
dirt()
tile()
