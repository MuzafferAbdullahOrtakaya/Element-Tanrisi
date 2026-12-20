#!/usr/bin/env python3
# Dosya: Blender/leke_dokulari.py  (Blender gerekmez: numpy + Pillow)
# Çarpımlı leke shader'ı (Art/Shaders/CarpimLeke.shader) için dokular üretir. Hepsi bizim kodumuz, dış kaynak yok.
#   T_Leke_Toz.png    1024x1024  2x2 atlas: düzensiz toz/çamur lekeleri (her hücre ayrı malzeme)
#   T_Leke_Is.png     256x512    pencere/kapı üstüne çıkan is (alt orta koyu, yukarı yayılıp söner)
#   T_Leke_Iz.png     256x1024   arnavut kaldırımında araba tekerleği izi (iki koyu şerit, uçları söner)
#   T_Leke_Kenar.png  512x128    duvar/bordür dibinde biriken kir (alt kenar koyu, U yönünde döşenir)
# RGB = çarpılan renk, A = yoğunluk. Unity'de PNG'nin üst satırı v=1'dir: "alt" = görüntünün alt satırları.
# Kullanım: python3 leke_dokulari.py <cikis_klasoru>
import os
import sys

import numpy as np
from PIL import Image


def spektral(h, w, beta, tohum):
    """1/f^beta gürültüsü: FFT ile üretildiği için iki yönde de kendiliğinden döşenir. 0..1 aralığına normalize."""
    rng = np.random.default_rng(tohum)
    beyaz = rng.standard_normal((h, w))
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    spek = np.fft.fft2(beyaz) / (f ** (beta / 2.0))
    spek[0, 0] = 0.0
    n = np.real(np.fft.ifft2(spek))
    n -= n.min()
    n /= max(n.max(), 1e-6)
    return n


def yumusak(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def kaydet(rgb, alfa, yol):
    img = np.dstack([np.clip(rgb[..., i], 0, 1) for i in range(3)] + [np.clip(alfa, 0, 1)])
    Image.fromarray((img * 255.0 + 0.5).astype(np.uint8), "RGBA").save(yol)
    print("yazildi:", yol, img.shape[1], "x", img.shape[0])


def toz_atlasi(cikis):
    n = 1024
    h = n // 2
    rgb = np.ones((n, n, 3))
    alfa = np.zeros((n, n))
    yy, xx = np.mgrid[0:h, 0:h]
    u = (xx + 0.5) / h * 2.0 - 1.0
    v = (yy + 0.5) / h * 2.0 - 1.0
    rng = np.random.default_rng(7)
    for hucre in range(4):
        kaba = spektral(h, h, 2.6, 11 + hucre)
        bukum_u = spektral(h, h, 2.8, 21 + hucre)
        bukum_v = spektral(h, h, 2.8, 41 + hucre)
        orta = spektral(h, h, 2.0, 31 + hucre)
        ince = spektral(h, h, 1.4, 51 + hucre)
        # alan bükülür, birkaç loblu düzensiz leke; içi parça parça
        bu = u + 0.42 * (bukum_u - 0.5)
        bv = v + 0.42 * (bukum_v - 0.5)
        sekil = np.zeros((h, h))
        for _ in range(4):
            cx, cy = rng.uniform(-0.25, 0.25, 2)
            rx, ry = rng.uniform(0.42, 0.66, 2)
            aci = rng.uniform(0, np.pi)
            du, dv = bu - cx, bv - cy
            ru = du * np.cos(aci) + dv * np.sin(aci)
            rv = -du * np.sin(aci) + dv * np.cos(aci)
            r = np.sqrt((ru / rx) ** 2 + (rv / ry) ** 2) * (0.85 + 0.35 * kaba)
            sekil = np.maximum(sekil, yumusak(1.0, 0.45, r))
        doku = np.clip((orta - 0.26) * 1.8, 0.0, 1.0) * (0.85 + 0.3 * ince)
        a = np.clip(sekil * doku, 0.0, 1.0)
        a *= yumusak(1.0, 0.84, np.maximum(np.abs(u), np.abs(v)))  # hücre kenarında kesinlikle sıfır
        ton = 0.55 + 0.4 * ince + 0.1 * (kaba - 0.5)
        c = np.dstack([ton, ton * 0.965, ton * 0.92])
        oy, ox = (hucre // 2) * h, (hucre % 2) * h
        rgb[oy:oy + h, ox:ox + h] = c
        alfa[oy:oy + h, ox:ox + h] = a
    kaydet(rgb, alfa, os.path.join(cikis, "T_Leke_Toz.png"))


def is_lekesi(cikis):
    w, h = 256, 512
    yy, xx = np.mgrid[0:h, 0:w]
    x = (xx + 0.5) / w * 2.0 - 1.0          # -1..1
    y = 1.0 - (yy + 0.5) / h                # 0 = alt (kaynak), 1 = üst
    serit = spektral(h // 8, w, 1.6, 71)    # dikeyde uzun izler: alçak doku dikeyde gerilir
    serit = np.array(Image.fromarray((serit * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)) / 255.0
    bulut = spektral(h, w, 2.4, 73)
    genislik = 0.4 + 0.75 * y + 0.14 * (bulut - 0.5)
    yatay = np.exp(-((x + 0.08 * (bulut - 0.5)) / genislik) ** 2 * 2.2)
    dikey = (1.0 - y) ** 1.15 * yumusak(0.0, 0.035, y)
    a = yatay * dikey * (0.55 + 0.6 * serit) * (0.8 + 0.4 * bulut)
    a = np.clip(a * 1.25, 0.0, 1.0)
    a *= yumusak(1.0, 0.9, np.abs(x))
    ton = 0.1 + 0.08 * bulut
    kaydet(np.dstack([ton * 1.05, ton, ton * 0.95]), a, os.path.join(cikis, "T_Leke_Is.png"))


def tekerlek_izi(cikis):
    w, h = 256, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    u = (xx + 0.5) / w
    v = 1.0 - (yy + 0.5) / h
    sallanti = spektral(h, 8, 2.8, 91)
    sallanti = np.array(Image.fromarray((sallanti * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)) / 255.0
    parca = spektral(h // 4, w, 1.8, 93)    # iz boyunca uzayan parçalar
    parca = np.array(Image.fromarray((parca * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)) / 255.0
    ince = spektral(h, w, 1.5, 95)
    a = np.zeros((h, w))
    for merkez in (0.2, 0.8):
        m = merkez + 0.025 * (sallanti - 0.5)
        a += np.exp(-((u - m) / 0.075) ** 2)
    a = a * (0.45 + 0.75 * parca) + 0.18 * np.exp(-((u - 0.5) / 0.22) ** 2) * parca
    a *= 0.8 + 0.4 * ince
    a *= yumusak(0.0, 0.1, v) * yumusak(1.0, 0.9, v)
    a *= yumusak(0.0, 0.06, u) * yumusak(1.0, 0.94, u)
    a = np.clip(a * 0.85, 0.0, 1.0)
    ton = 0.5 + 0.2 * ince
    kaydet(np.dstack([ton, ton * 0.93, ton * 0.85]), a, os.path.join(cikis, "T_Leke_Iz.png"))


def kenar_kiri(cikis):
    w, h = 512, 128
    yy, xx = np.mgrid[0:h, 0:w]
    v = 1.0 - (yy + 0.5) / h                 # 0 = duvar dibi
    n1 = spektral(h, w, 2.2, 111)
    n2 = spektral(h, w, 1.4, 113)
    sinir = 0.55 + 0.4 * (n1 - 0.5)
    a = (1.0 - yumusak(0.0, 1.0, v / np.maximum(sinir, 0.15))) ** 1.3
    a *= 0.55 + 0.6 * n2
    a = np.clip(a, 0.0, 1.0)
    a *= yumusak(1.0, 0.92, v)
    ton = 0.42 + 0.2 * n2
    kaydet(np.dstack([ton, ton * 0.94, ton * 0.88]), a, os.path.join(cikis, "T_Leke_Kenar.png"))


if __name__ == "__main__":
    hedef = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(hedef, exist_ok=True)
    toz_atlasi(hedef)
    is_lekesi(hedef)
    tekerlek_izi(hedef)
    kenar_kiri(hedef)
