# Dosya: Blender/gok_harfleri.py  (Blender gerekmez; düz Python: fontTools + mapbox_earcut + numpy)
# Görev: Marcellus yazı tipinin (SIL OFL 1.1) büyük harf dış hatlarını okur, üçgenler ve
#        Assets/_Project/Scripts/Visuals/GokYazisiHarfleri.cs dosyasını üretir.
#        Gökteki ateş yazısı bu üçgenlerden kendi harf meshlerini kurar; alev partikülleri harf yüzeyinden çıkar.
# Kullanım: python3 gok_harfleri.py <Marcellus-Regular.ttf> <cikti.cs>
import sys
import numpy as np
import mapbox_earcut as earcut
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen

HARFLER = "ABCÇDEFGĞHIİJKLMNOÖPQRSŞTUÜVWXYZ"
EGRI_ADIM = 6


class DuzPen(BasePen):
    def __init__(self, glyphSet):
        super().__init__(glyphSet)
        self.konturlar = []
        self.k = None

    def _moveTo(self, p):
        self.k = [p]

    def _lineTo(self, p):
        self.k.append(p)

    def _curveToOne(self, p1, p2, p3):
        p0 = self.k[-1]
        for i in range(1, EGRI_ADIM + 1):
            t = i / EGRI_ADIM
            a = (1 - t) ** 3; b = 3 * (1 - t) ** 2 * t; c = 3 * (1 - t) * t * t; d = t ** 3
            self.k.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))

    def _qCurveToOne(self, p1, p2):
        p0 = self.k[-1]
        for i in range(1, EGRI_ADIM + 1):
            t = i / EGRI_ADIM
            a = (1 - t) ** 2; b = 2 * (1 - t) * t; c = t * t
            self.k.append((a * p0[0] + b * p1[0] + c * p2[0], a * p0[1] + b * p1[1] + c * p2[1]))

    def _closePath(self):
        if self.k and len(self.k) > 2:
            if self.k[0] == self.k[-1]:
                self.k.pop()
            self.konturlar.append(self.k)
        self.k = None

    _endPath = _closePath


def alan(k):
    a = 0.0
    for i in range(len(k)):
        x0, y0 = k[i]; x1, y1 = k[(i + 1) % len(k)]
        a += x0 * y1 - x1 * y0
    return a * 0.5


def icinde(p, k):
    x, y = p; ic = False
    j = len(k) - 1
    for i in range(len(k)):
        xi, yi = k[i]; xj, yj = k[j]
        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi):
            ic = not ic
        j = i
    return ic


def ucgenle(konturlar):
    # iç içelik derinliği: çift = dış kontur, tek = delik
    n = len(konturlar)
    derinlik = []
    for i in range(n):
        d = 0
        for j in range(n):
            if i != j and icinde(konturlar[i][0], konturlar[j]):
                d += 1
        derinlik.append(d)
    noktalar = []
    ucgenler = []
    for i in range(n):
        if derinlik[i] % 2 == 1:
            continue
        halkalar = [konturlar[i]]
        for j in range(n):
            if derinlik[j] == derinlik[i] + 1 and icinde(konturlar[j][0], konturlar[i]):
                halkalar.append(konturlar[j])
        v = np.array([p for h in halkalar for p in h], dtype=np.float32)
        sonlar = np.cumsum([len(h) for h in halkalar]).astype(np.uint32)
        idx = earcut.triangulate_float32(v, sonlar)
        taban = len(noktalar)
        noktalar.extend([tuple(p) for p in v.tolist()])
        tri = idx.reshape(-1, 3)
        for a, b, c in tri:
            # saat yönünün tersine (ön yüz kameraya baksın diye Unity'de ters çevrilecek)
            pa, pb, pc = v[a], v[b], v[c]
            cr = (pb[0] - pa[0]) * (pc[1] - pa[1]) - (pb[1] - pa[1]) * (pc[0] - pa[0])
            if cr < 0:
                b, c = c, b
            ucgenler.extend([taban + int(a), taban + int(b), taban + int(c)])
    return noktalar, ucgenler


def main():
    ttf, cikti = sys.argv[1], sys.argv[2]
    f = TTFont(ttf)
    upm = f['head'].unitsPerEm
    cmap = f.getBestCmap()
    gs = f.getGlyphSet()
    hmtx = f['hmtx']
    cap = getattr(f['OS/2'], 'sCapHeight', 0) or 700
    satirlar = []
    vakalar = []
    for ch in HARFLER:
        g = cmap[ord(ch)]
        pen = DuzPen(gs)
        gs[g].draw(pen)
        noktalar, ucgenler = ucgenle(pen.konturlar)
        adv = hmtx[g][0] / upm
        ad = "H%04X" % ord(ch)
        nstr = ",".join("%.4ff,%.4ff" % (x / upm, y / upm) for x, y in noktalar)
        ustr = ",".join(str(i) for i in ucgenler)
        satirlar.append("        private static readonly float[] %s_N = { %s };" % (ad, nstr))
        satirlar.append("        private static readonly int[] %s_U = { %s };" % (ad, ustr))
        vakalar.append("                case '%s': ilerleme = %.4ff; noktalar = %s_N; ucgenler = %s_U; return true;" % (ch, adv, ad, ad))
        print(ch, "nokta", len(noktalar), "ucgen", len(ucgenler) // 3)
    bosluk = hmtx[cmap[32]][0] / upm
    cs = []
    cs.append("// Dosya: Assets/_Project/Scripts/Visuals/GokYazisiHarfleri.cs")
    cs.append("// OTOMATİK ÜRETİLDİ: Blender/gok_harfleri.py (elle düzenleme). Objeye eklenmez.")
    cs.append("// Marcellus yazı tipinin (SIL Open Font License 1.1, Resources/Fontlar/LISANS_Marcellus_OFL.txt) büyük harf")
    cs.append("// dış hatlarından üçgenlenmiş harfler. Birim: em (1 = yazı tipi boyu), taban çizgisi y = 0.")
    cs.append("namespace GameCore")
    cs.append("{")
    cs.append("    public static class GokYazisiHarfleri")
    cs.append("    {")
    cs.append("        /// <summary>Büyük harf yüksekliği (em).</summary>")
    cs.append("        public const float BuyukHarf = %.4ff;" % (cap / upm))
    cs.append("        /// <summary>Boşluk genişliği (em).</summary>")
    cs.append("        public const float Bosluk = %.4ff;" % bosluk)
    cs.append("")
    cs.append("        /// <summary>Harfin ilerleme genişliğini, köşe noktalarını (x,y çiftleri) ve üçgenlerini verir.</summary>")
    cs.append("        public static bool Al(char c, out float ilerleme, out float[] noktalar, out int[] ucgenler)")
    cs.append("        {")
    cs.append("            switch (char.ToUpperInvariant(c))")
    cs.append("            {")
    cs.extend(vakalar)
    cs.append("                default: ilerleme = Bosluk; noktalar = null; ucgenler = null; return false;")
    cs.append("            }")
    cs.append("        }")
    cs.append("")
    cs.extend(satirlar)
    cs.append("    }")
    cs.append("}")
    open(cikti, "w", encoding="utf-8").write("\n".join(cs) + "\n")


if __name__ == "__main__":
    main()
