# Dosya: Blender/vfx_dokular.py
# Blender gerektirmez: python3 vfx_dokular.py <Textures klasoru>
# Partikul dokularini kodla uretir (lisans sorunu yok, tamamen bize ait):
#   T_Alev_Atlas.png  : 4x4 = 16 karelik alev dili animasyonu (dogus -> uzama -> kopup sonme)
#   T_Duman.png       : 2x2 = 4 farkli duman topagi
#   T_Kivilcim.png    : yumusak, ortasi parlak kivilcim/kor noktasi
#   T_Yaprak.png      : agac yapraklari icin doseme doku (zeytin/selvi)
import os
import sys

import numpy as np
from PIL import Image

RNG = np.random.default_rng(7)


def _lattice(n):
    return RNG.random((n, n)).astype(np.float32)


_LAT = [_lattice(64) for _ in range(6)]


def value_noise(x, y, lat):
    """Duzgun (smoothstep) aradegerli, periyodik deger gurultusu. x, y: dizi (kafes birimi)."""
    n = lat.shape[0]
    xi = np.floor(x).astype(np.int64)
    yi = np.floor(y).astype(np.int64)
    fx = x - xi
    fy = y - yi
    fx = fx * fx * (3 - 2 * fx)
    fy = fy * fy * (3 - 2 * fy)
    x0 = xi % n
    y0 = yi % n
    x1 = (x0 + 1) % n
    y1 = (y0 + 1) % n
    a = lat[y0, x0]
    b = lat[y0, x1]
    c = lat[y1, x0]
    d = lat[y1, x1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(x, y, oct=5, lac=2.0, gain=0.5, seed=0):
    s = np.zeros_like(x, dtype=np.float32)
    amp = 0.5
    f = 1.0
    norm = 0.0
    for o in range(oct):
        s += amp * value_noise(x * f + 17.3 * o, y * f + 9.1 * o, _LAT[(seed + o) % len(_LAT)])
        norm += amp
        amp *= gain
        f *= lac
    return s / norm


def smoothstep(e0, e1, v):
    t = np.clip((v - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def alev_karesi(t, size=256, seed=0):
    """t: 0..1 alev dilinin yasam evresi (dogus -> uzama -> kopup sonme)."""
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    u = (xs / (size - 1)) * 2 - 1           # -1..1
    v = 1 - ys / (size - 1)                  # 0 alt, 1 ust
    sc = 3.0
    # yukari akan turbulans (evre ilerledikce yukari kayar)
    n1 = fbm(u * sc + seed * 3.7, v * sc * 1.3 - t * 3.0, oct=5, seed=seed)
    n2 = fbm(u * sc * 2.2 + 40 + seed, v * sc * 2.6 - t * 6.0, oct=5, seed=seed + 2)
    # alev evreye gore yukari kalkar, kisalir
    kalk = 0.5 * smoothstep(0.45, 1.0, t)
    vv = (v - 0.05 - kalk) / (0.8 - 0.22 * t)
    # yatay kivrilma: yukarida daha fazla
    uu = u + (n1 - 0.5) * (0.15 + 0.9 * np.clip(vv, 0, 1)) * 0.85
    gen = 0.34 * (1 - 0.35 * t) * (1 - 0.62 * np.clip(vv, 0, 1))
    yatay = np.exp(-(uu / np.maximum(gen, 1e-3)) ** 2)
    # altta yuvarlak taban, ustte incelen dil
    alt = smoothstep(-0.12, 0.16, vv) * (0.6 + 0.4 * smoothstep(0.0, 0.3, vv + 0.1))
    ust = np.clip(1 - vv, 0, 1) ** 0.55
    d = yatay * alt * ust
    # yukseklikle artan gurultu cikarma: diller ve kopan parcalar
    d = d * 1.35 - np.maximum(n2 - 0.35, 0) * (0.2 + 1.1 * np.clip(vv, 0, 1)) * (0.75 + 0.6 * t) * 1.6
    d *= 1 - 0.55 * smoothstep(0.7, 1.0, t)
    d = np.clip(d, 0, 1)
    a = np.clip(d * 1.5, 0, 1) ** 1.35
    # kare kenarlari tamamen saydam (komsu karelere tasmasin)
    kenar = smoothstep(0.0, 0.06, 1 - np.abs(u)) * smoothstep(0.0, 0.05, v) * smoothstep(0.0, 0.05, 1 - v)
    a *= kenar
    sic = np.clip(d * 1.7 - 0.2, 0, 1)
    r = np.ones_like(d)
    g = 0.38 + 0.6 * sic
    b = 0.1 + 0.75 * sic ** 2
    rgba = np.stack([r, g, b, a], -1)
    return (np.clip(rgba, 0, 1) * 255).astype(np.uint8)


def duman_karesi(seed, size=256):
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    u = (xs / (size - 1)) * 2 - 1
    v = (ys / (size - 1)) * 2 - 1
    r = np.sqrt(u * u + v * v)
    n = fbm(u * 2.6 + seed * 5.1, v * 2.6 + seed * 2.3, oct=6, seed=seed)
    n2 = fbm(u * 5.5 + 11 + seed, v * 5.5 - 7, oct=4, seed=seed + 3)
    kenar = 0.78 + (n - 0.5) * 0.55
    d = 1 - smoothstep(kenar - 0.55, kenar, r)
    d *= 0.55 + 0.7 * n2
    d = np.clip(d, 0, 1) ** 1.2
    shade = 0.75 + 0.25 * (1 - v * 0.5) * n  # ust taraf hafif acik
    rgb = np.clip(np.stack([shade, shade, shade], -1), 0, 1)
    rgba = np.concatenate([rgb, d[..., None]], -1)
    return (rgba * 255).astype(np.uint8)


def kivilcim(size=128):
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    u = (xs / (size - 1)) * 2 - 1
    v = (ys / (size - 1)) * 2 - 1
    r = np.sqrt(u * u + v * v)
    core = np.exp(-(r / 0.16) ** 2)
    halo = np.exp(-(r / 0.5) ** 2) * 0.45
    a = np.clip(core + halo, 0, 1)
    rgb = np.stack([np.ones_like(a), 0.75 + 0.25 * core, 0.45 + 0.55 * core], -1)
    rgba = np.concatenate([np.clip(rgb, 0, 1), a[..., None]], -1)
    return (rgba * 255).astype(np.uint8)


def tile_noise(size, cells, seed):
    """Doseme (tileable) deger gurultusu: kafes boyu = hucre sayisi."""
    rng = np.random.default_rng(seed)
    lat = rng.random((cells, cells)).astype(np.float32)
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    x = xs / size * cells
    y = ys / size * cells
    return value_noise(x, y, lat)


def tile_fbm(size, cells, oct, seed):
    s = np.zeros((size, size), np.float32)
    amp, norm = 0.5, 0.0
    for o in range(oct):
        s += amp * tile_noise(size, cells * (2 ** o), seed + o * 13)
        norm += amp
        amp *= 0.5
    return s / norm


def yaprak(size=512):
    """Yaprak dokusu: koyu boşluklar, öbek öbek yapraklar, açık uçlar (döşenebilir)."""
    obek = tile_fbm(size, 6, 4, 101)
    ince = tile_fbm(size, 48, 3, 202)
    benek = tile_fbm(size, 96, 2, 303)
    yogun = smoothstep(0.32, 0.68, obek * 0.7 + ince * 0.5 - 0.1)
    isik = np.clip(0.35 + 0.65 * yogun + (benek - 0.5) * 0.5, 0, 1)
    koyu = np.array([0.07, 0.12, 0.05], np.float32)
    orta = np.array([0.22, 0.32, 0.13], np.float32)
    acik = np.array([0.46, 0.55, 0.3], np.float32)
    t = isik[..., None]
    rgb = np.where(t < 0.55, koyu + (orta - koyu) * (t / 0.55), orta + (acik - orta) * ((t - 0.55) / 0.45))
    # gumusi zeytin tonu icin ufak mavi-gri benekler
    gri = smoothstep(0.62, 0.8, benek)[..., None] * 0.12
    rgb = np.clip(rgb + gri * np.array([0.6, 0.65, 0.7]), 0, 1)
    return (rgb * 255).astype(np.uint8)


def main(out):
    os.makedirs(out, exist_ok=True)
    tile = 256
    atlas = np.zeros((tile * 4, tile * 4, 4), np.uint8)
    for i in range(16):
        t = i / 15.0
        fr = alev_karesi(t, tile, seed=1)
        row, col = divmod(i, 4)
        atlas[row * tile:(row + 1) * tile, col * tile:(col + 1) * tile] = fr
    Image.fromarray(atlas, "RGBA").save(os.path.join(out, "T_Alev_Atlas.png"))

    sm = np.zeros((tile * 2, tile * 2, 4), np.uint8)
    for i in range(4):
        row, col = divmod(i, 2)
        sm[row * tile:(row + 1) * tile, col * tile:(col + 1) * tile] = duman_karesi(i + 1, tile)
    Image.fromarray(sm, "RGBA").save(os.path.join(out, "T_Duman.png"))

    Image.fromarray(kivilcim(), "RGBA").save(os.path.join(out, "T_Kivilcim.png"))
    Image.fromarray(yaprak(), "RGB").save(os.path.join(out, "T_Yaprak.png"))
    print("tamam:", out)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
