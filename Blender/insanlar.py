"""
Element Tanrısı - insan karakter üretici (Blender 4.2+ / 5.x, bpy)

MakeHuman topluluğunun açık verisini okur ve kendi kodumuzla iskeletli, deri ağırlıklı
karakterler üretir. Kullanılan veri (hepsi CC0 1.0, kaynak: https://github.com/makehumancommunity/mpfb2,
klasör src/mpfb/data, lisans dosyası LICENSE.ASSETS.md):
  - 3dobjs/base.obj            taban insan gövdesi (hm08) ve giysi/saç yardımcı yüzeyleri
  - targets/...                 vücut şekli hedefleri (cinsiyet, yaş, kas, kilo, boy, oran)
  - rigs/standard/rig.game_engine.json + weights.game_engine.json   oyun motoru iskeleti ve ağırlıkları
MPFB eklentisinin kodu KULLANILMAZ; yalnızca bu veri dosyaları okunur.

Her karakter: Govde (ten, kaş, dudak, sandalet), Gozler, Sac, Giysi (üst + etek + kemer + kuşak),
"Iskelet" adlı armature (53 kemik: pelvis, spine_01..03, neck_01, head, clavicle, upperarm, lowerarm,
hand, parmaklar, thigh, calf, foot, ball). Karakterler -Y yönüne bakar (Unity'de +Z ileri).
Malzeme adları "<Karakter>_<Yuva>" biçimindedir (ör. Anka_Ten); Unity kurulum aracı bunları eşler.

Kullanım:
  python insanlar.py -- <mpfb_data_klasoru> <fbx_cikti_klasoru> [onizleme.png] [Karakter1,Karakter2]
"""
import bpy
import bmesh
import gzip
import math
import os
import sys
import json
import numpy as np
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DATA = ARGS[0]
OUT_DIR = ARGS[1]
PREVIEW = ARGS[2] if len(ARGS) > 2 else ""
ONLY = [s for s in ARGS[3].split(",") if s] if len(ARGS) > 3 else []
os.makedirs(OUT_DIR, exist_ok=True)

# ================================================================ karakter tanımları
# Renkler sRGB. Yaş: 0.1875 = 11, 0.5 = 25, 1.0 = 90 yaş (MakeHuman ölçeği).

KARAKTERLER = [
    dict(ad="Lykiay_Genc", cinsiyet=1.0, yas=0.36, kas=0.66, kilo=0.40, boy=0.56, oran=0.85,
         sac="daginik", giysi="tunik", etek_boy="diz", kol="kisa", kusak=False, sakal=False,
         renk=dict(Ten=(0.80, 0.60, 0.47), Kumas=(0.66, 0.60, 0.50), Kemer=(0.33, 0.22, 0.13),
                   Sac=(0.10, 0.07, 0.05), Sandalet=(0.30, 0.19, 0.11), Bordur=(0.45, 0.33, 0.22)),
         hedef=[("chin/chin-prominent-incr", 0.3), ("cheek/l-cheek-bones-incr", 0.3), ("cheek/r-cheek-bones-incr", 0.3)]),
    dict(ad="Anka", cinsiyet=0.0, yas=0.40, kas=0.45, kilo=0.42, boy=0.52, oran=0.9, gogus=0.55,
         sac="uzun", giysi="elbise", etek_boy="bilek", kol="cok_kisa", kusak=False, sakal=False,
         renk=dict(Ten=(0.86, 0.68, 0.56), Kumas=(0.58, 0.13, 0.11), Kemer=(0.72, 0.55, 0.28),
                   Sac=(0.12, 0.07, 0.045), Sandalet=(0.35, 0.22, 0.13), Bordur=(0.75, 0.58, 0.30)),
         hedef=[("cheek/l-cheek-bones-incr", 0.2), ("cheek/r-cheek-bones-incr", 0.2), ("chin/chin-width-decr", 0.3)]),
    dict(ad="Alexander", cinsiyet=1.0, yas=0.38, kas=0.6, kilo=0.52, boy=0.66, oran=0.8,
         sac="kivircik", giysi="tunik", etek_boy="diz", kol="kisa", kusak=True, sakal=False,
         renk=dict(Ten=(0.84, 0.66, 0.52), Kumas=(0.88, 0.86, 0.80), Kemer=(0.75, 0.56, 0.25),
                   Sac=(0.36, 0.25, 0.13), Sandalet=(0.40, 0.25, 0.14), Bordur=(0.36, 0.12, 0.40),
                   Kusak=(0.40, 0.13, 0.44)),
         hedef=[("chin/chin-prominent-incr", 0.6), ("chin/chin-width-incr", 0.4)]),
    dict(ad="Cete_1", cinsiyet=1.0, yas=0.33, kas=0.55, kilo=0.5, boy=0.5, oran=0.6,
         sac="kisa", giysi="tunik", etek_boy="diz", kol="kisa", kusak=False, sakal=False,
         renk=dict(Ten=(0.74, 0.55, 0.42), Kumas=(0.36, 0.40, 0.33), Kemer=(0.25, 0.17, 0.10),
                   Sac=(0.08, 0.06, 0.05), Sandalet=(0.28, 0.18, 0.11), Bordur=(0.30, 0.33, 0.27)),
         hedef=[("nose/nose-compression-compress", 0.4)]),
    dict(ad="Cete_2", cinsiyet=1.0, yas=0.31, kas=0.45, kilo=0.62, boy=0.42, oran=0.5,
         sac="kivircik", giysi="tunik", etek_boy="diz", kol="kisa", kusak=False, sakal=False,
         renk=dict(Ten=(0.70, 0.50, 0.38), Kumas=(0.50, 0.34, 0.22), Kemer=(0.22, 0.15, 0.09),
                   Sac=(0.06, 0.045, 0.04), Sandalet=(0.26, 0.17, 0.10), Bordur=(0.40, 0.27, 0.17)),
         hedef=[("chin/chin-width-incr", 0.5)]),
    dict(ad="Baba", cinsiyet=1.0, yas=0.64, kas=0.45, kilo=0.75, boy=0.55, oran=0.4,
         sac="kisa", giysi="tunik", etek_boy="diz_alti", kol="kisa", kusak=False, sakal=True,
         renk=dict(Ten=(0.72, 0.52, 0.40), Kumas=(0.36, 0.26, 0.18), Kemer=(0.18, 0.12, 0.08),
                   Sac=(0.13, 0.11, 0.10), Sandalet=(0.25, 0.16, 0.10), Bordur=(0.28, 0.20, 0.14))),
    dict(ad="Anne", cinsiyet=0.0, yas=0.62, kas=0.4, kilo=0.62, boy=0.45, oran=0.4,
         sac="topuz", giysi="elbise", etek_boy="bilek", kol="kisa", kusak=False, sakal=False,
         renk=dict(Ten=(0.78, 0.59, 0.46), Kumas=(0.30, 0.34, 0.40), Kemer=(0.20, 0.15, 0.10),
                   Sac=(0.10, 0.08, 0.07), Sandalet=(0.25, 0.16, 0.10), Bordur=(0.24, 0.27, 0.32))),
    dict(ad="Anka_Anne", cinsiyet=0.0, yas=0.60, kas=0.42, kilo=0.5, boy=0.48, oran=0.6,
         sac="topuz", giysi="elbise", etek_boy="bilek", kol="kisa", kusak=True, sakal=False,
         renk=dict(Ten=(0.84, 0.65, 0.52), Kumas=(0.20, 0.33, 0.26), Kemer=(0.70, 0.55, 0.30),
                   Sac=(0.14, 0.09, 0.06), Sandalet=(0.33, 0.21, 0.12), Bordur=(0.72, 0.58, 0.32),
                   Kusak=(0.55, 0.42, 0.22))),
    dict(ad="Anka_Baba", cinsiyet=1.0, yas=0.66, kas=0.5, kilo=0.6, boy=0.6, oran=0.6,
         sac="kisa", giysi="tunik", etek_boy="diz_alti", kol="kisa", kusak=True, sakal=True,
         renk=dict(Ten=(0.80, 0.62, 0.49), Kumas=(0.60, 0.46, 0.22), Kemer=(0.70, 0.52, 0.25),
                   Sac=(0.28, 0.26, 0.24), Sandalet=(0.36, 0.22, 0.12), Bordur=(0.30, 0.18, 0.10),
                   Kusak=(0.26, 0.20, 0.38))),
    dict(ad="Halk_Erkek", cinsiyet=1.0, yas=0.5, kas=0.5, kilo=0.55, boy=0.5, oran=0.5,
         sac="kisa", giysi="tunik", etek_boy="diz", kol="kisa", kusak=False, sakal=True,
         renk=dict(Ten=(0.72, 0.53, 0.40), Kumas=(0.55, 0.50, 0.42), Kemer=(0.24, 0.16, 0.10),
                   Sac=(0.09, 0.07, 0.06), Sandalet=(0.27, 0.17, 0.10), Bordur=(0.42, 0.36, 0.28))),
    dict(ad="Halk_Kadin", cinsiyet=0.0, yas=0.45, kas=0.45, kilo=0.5, boy=0.5, oran=0.5,
         sac="topuz", giysi="elbise", etek_boy="bilek", kol="kisa", kusak=False, sakal=False,
         renk=dict(Ten=(0.80, 0.61, 0.48), Kumas=(0.52, 0.42, 0.30), Kemer=(0.26, 0.18, 0.11),
                   Sac=(0.11, 0.08, 0.06), Sandalet=(0.27, 0.17, 0.10), Bordur=(0.40, 0.30, 0.20))),
]

# ================================================================ veri okuma


def load_base():
    verts, uvs, faces, fuv, fgroup = [], [], [], [], []
    group = "body"
    with open(os.path.join(DATA, "3dobjs", "base.obj")) as f:
        for line in f:
            if line.startswith("v "):
                p = line.split()
                verts.append((float(p[1]), float(p[2]), float(p[3])))
            elif line.startswith("vt "):
                p = line.split()
                uvs.append((float(p[1]), float(p[2])))
            elif line.startswith("g "):
                group = line[2:].strip()
            elif line.startswith("f "):
                vi, ti = [], []
                for tok in line.split()[1:]:
                    s = tok.split("/")
                    vi.append(int(s[0]) - 1)
                    ti.append(int(s[1]) - 1 if len(s) > 1 and s[1] else 0)
                faces.append(vi)
                fuv.append(ti)
                fgroup.append(group)
    return np.array(verts, dtype=np.float64), uvs, faces, fuv, fgroup


BASE, UVS, FACES, FUV, FGROUP = load_base()
GROUP_FACES = {}
for i, g in enumerate(FGROUP):
    GROUP_FACES.setdefault(g, []).append(i)
GROUP_VERTS = {g: np.array(sorted({v for fi in fl for v in FACES[fi]})) for g, fl in GROUP_FACES.items()}
BODY_V = GROUP_VERTS["body"]

with open(os.path.join(DATA, "rigs", "standard", "rig.game_engine.json")) as f:
    RIG = json.load(f)
with open(os.path.join(DATA, "rigs", "standard", "weights.game_engine.json")) as f:
    _W = json.load(f)["weights"]
VW = [[] for _ in range(len(BASE))]  # köşe -> [(kemik, ağırlık)]
for bone, lst in _W.items():
    for vi, w in lst:
        if w > 1e-4:
            VW[vi].append((bone, w))
DOMINANT = []
for lst in VW:
    DOMINANT.append(max(lst, key=lambda e: e[1])[0] if lst else "")

_TCACHE = {}


def target(rel):
    if rel in _TCACHE:
        return _TCACHE[rel]
    path = os.path.join(DATA, "targets", rel + ".target.gz")
    t = None
    if os.path.exists(path):
        idx, off = [], []
        with gzip.open(path, "rt") as f:
            for line in f:
                line = line.strip()
                if not line or line[0] == "#":
                    continue
                p = line.split()
                idx.append(int(p[0]))
                off.append((float(p[1]), float(p[2]), float(p[3])))
        if idx:
            t = (np.array(idx, dtype=np.int64), np.array(off, dtype=np.float64))
    _TCACHE[rel] = t
    return t


def tri(v, lo, mid, hi):
    if v < 0.5:
        t = v / 0.5
        return {lo: 1 - t, mid: t}
    t = (v - 0.5) / 0.5
    return {mid: 1 - t, hi: t}


def ages(a):
    if a < 0.1875:
        t = a / 0.1875
        return {"baby": 1 - t, "child": t}
    if a < 0.5:
        t = (a - 0.1875) / 0.3125
        return {"child": 1 - t, "young": t}
    t = (a - 0.5) / 0.5
    return {"young": 1 - t, "old": t}


def side(v, lo, hi):
    return {lo: (0.5 - v) / 0.5} if v < 0.5 else {hi: (v - 0.5) / 0.5}


def macro_list(c):
    g = {"female": 1 - c["cinsiyet"], "male": c["cinsiyet"]}
    a = ages(c["yas"])
    m = tri(c["kas"], "minmuscle", "averagemuscle", "maxmuscle")
    w = tri(c["kilo"], "minweight", "averageweight", "maxweight")
    r = c.get("irk", {"caucasian": 0.8, "african": 0.08, "asian": 0.12})
    h = side(c.get("boy", 0.5), "minheight", "maxheight")
    pr = side(c.get("oran", 0.5), "uncommonproportions", "idealproportions")
    cup = tri(c.get("gogus", 0.5), "mincup", "averagecup", "maxcup")
    firm = tri(0.5, "minfirmness", "averagefirmness", "maxfirmness")
    out = []
    for gk, gw in g.items():
        if gw <= 1e-4:
            continue
        for ak, aw in a.items():
            if aw <= 1e-4:
                continue
            for rk, rw in r.items():
                out.append((f"macrodetails/{rk}-{gk}-{ak}", rw * gw * aw))
            for mk, mw in m.items():
                if mw <= 1e-4:
                    continue
                for wk, ww in w.items():
                    if ww <= 1e-4:
                        continue
                    base = gw * aw * mw * ww
                    out.append((f"macrodetails/universal-{gk}-{ak}-{mk}-{wk}", base))
                    for hk, hw in h.items():
                        if hw > 1e-4:
                            out.append((f"macrodetails/height/{gk}-{ak}-{mk}-{wk}-{hk}", base * hw))
                    for pk, pw in pr.items():
                        if pw > 1e-4:
                            out.append((f"macrodetails/proportions/{gk}-{ak}-{mk}-{wk}-{pk}", base * pw))
                    if gk == "female":
                        for ck, cw in cup.items():
                            for fk, fw in firm.items():
                                if cw * fw > 1e-4:
                                    out.append((f"breast/{gk}-{ak}-{mk}-{wk}-{ck}-{fk}", base * cw * fw))
    return out


def vertex_normals(co):
    n = np.zeros_like(co)
    for f in FACES:
        p0, p1, p2 = co[f[0]], co[f[1]], co[f[2]]
        if len(f) == 4:
            fn = np.cross(co[f[2]] - co[f[0]], co[f[3]] - co[f[1]])
        else:
            fn = np.cross(p1 - p0, p2 - p0)
        for v in f:
            n[v] += fn
    ln = np.linalg.norm(n, axis=1)
    ln[ln < 1e-12] = 1.0
    return n / ln[:, None]

# ================================================================ Blender yardımcıları


def srgb_to_linear(c):
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)


def material(name, color, rough=0.7, metal=0.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        if not m.use_nodes:
            m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (*srgb_to_linear(color), 1.0)
            bsdf.inputs["Roughness"].default_value = rough
            bsdf.inputs["Metallic"].default_value = metal
        m.diffuse_color = (*srgb_to_linear(color), 1.0)
    return m


def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.armatures, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for d in list(coll):
            if d.users == 0:
                coll.remove(d)


def build_mesh_object(name, positions, faces, loop_uvs, face_mats, mat_names, weights):
    """positions: (n,3); faces: yerel indeks listeleri; weights: her köşe için [(kemik, w)]."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in positions], [], faces)
    me.validate(clean_customdata=False)
    if loop_uvs is not None and len(loop_uvs) == len(me.loops):
        uvl = me.uv_layers.new(name="UVMap")
        uvl.data.foreach_set("uv", np.array(loop_uvs, dtype=np.float32).ravel())
    for mn in mat_names:
        me.materials.append(bpy.data.materials[mn])
    idx = [mat_names.index(fm) for fm in face_mats]
    if len(idx) == len(me.polygons):
        me.polygons.foreach_set("material_index", idx)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    groups = {}
    for vi, lst in enumerate(weights):
        for bone, w in lst:
            vg = groups.get(bone)
            if vg is None:
                vg = groups[bone] = ob.vertex_groups.new(name=bone)
            vg.add([vi], w, 'REPLACE')
    return ob


def keskin_kes(ob, duzlemler, malzeme_sec, bolgeler=None):
    """Mesh'i verilen düzlemlerle keser (yeni köşelerin ağırlık ve uv'leri ara değerlenir), sonra her yüzün
    malzemesini yüz merkezine göre yeniden seçer: malzeme sınırları basamaklı değil, düz çizgi olur.
    bolgeler: her özgün yüz için tamsayı (ör. 1/2 = sol/sağ kol); kesilen parçalar özgün yüzünkünü taşır."""
    me = ob.data
    if bolgeler is not None and len(bolgeler) == len(me.polygons):
        at = me.attributes.new("bolge", 'INT', 'FACE')
        at.data.foreach_set("value", [int(b) for b in bolgeler])
    bm = bmesh.new()
    bm.from_mesh(me)
    katman = bm.faces.layers.int.get("bolge")
    for co, no in duzlemler:
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-5, plane_co=Vector(co), plane_no=Vector(no).normalized(),
                               clear_inner=False, clear_outer=False)
    adlar = [m.name for m in me.materials]
    for f in bm.faces:
        cen = np.array(f.calc_center_median())
        yeni = malzeme_sec(cen, adlar[f.material_index], f[katman] if katman is not None else 0)
        if yeni is None:
            continue
        if yeni not in adlar:
            me.materials.append(bpy.data.materials[yeni])
            adlar.append(yeni)
        f.material_index = adlar.index(yeni)
        f.smooth = True
    bm.to_mesh(me)
    bm.free()
    if me.attributes.get("bolge") is not None:
        me.attributes.remove(me.attributes["bolge"])
    me.update()


def sinir_yumusat(ob, tur=6, z_alt=-1.0):
    """Açık kenar halkalarını (yaka, kol ağzı, saç dibi) yumuşatır: yüz seçiminden kalan basamaklar düz eğri olur.
    Yalnız z_alt'tan yukarıdaki kenar köşelerine dokunur (etek ucu zaten düz)."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    komsu = {}
    for e in bm.edges:
        if e.is_boundary:
            a, b = e.verts
            komsu.setdefault(a.index, []).append(b.index)
            komsu.setdefault(b.index, []).append(a.index)
    sec = [i for i, n in komsu.items() if len(n) == 2 and bm.verts[i].co.z > z_alt]
    for _ in range(tur):
        yeni = {}
        for i in sec:
            a, b = komsu[i]
            yeni[i] = bm.verts[i].co * 0.5 + (bm.verts[a].co + bm.verts[b].co) * 0.25
        for i, co in yeni.items():
            bm.verts[i].co = co
    bm.to_mesh(me)
    bm.free()
    me.update()


def sac_tellendir(ob, stil, head_c, eye_z, tepe_z, tohum):
    """Pürüzsüz saç kabuğunu (kask görünümü) tel tutamlarına çevirir: ikiye böler, yüzeye tutam oyukları açar,
    alın/ense kenarını düzensiz tutamlarla keser. Ağırlıklar bölmede ara değerlenir."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True, smooth=0.6)
    bm.normal_update()
    rng = np.random.default_rng(tohum)
    faz = rng.uniform(0, 2 * np.pi, 8)
    kadin = stil in ("uzun", "topuz")
    sayi = {"kisa": 46, "daginik": 30, "kivircik": 0, "uzun": 52, "topuz": 56}.get(stil, 40)
    genlik = {"kisa": 0.0016, "daginik": 0.0034, "kivircik": 0.0, "uzun": 0.0022, "topuz": 0.0018}.get(stil, 0.002)
    for v in bm.verts:
        p = np.array(v.co)
        r = p - head_c
        if kadin:
            # geriye taranmış: tutamlar alından enseye boylam çizgileri gibi
            aci = math.atan2(r[0], r[2] + 0.02)
        else:
            # tepeden aşağı taranmış kısa saç: tutamlar tepe noktasından yayılır
            aci = math.atan2(r[0], -r[1])
        bozulma = 0.6 * math.sin(aci * 3 + faz[0]) + 0.35 * math.sin(r[2] * 90 + faz[1])
        oyuk = math.sin(aci * sayi + bozulma * 2.2)
        tepe = float(np.clip((tepe_z - p[2]) / 0.05, 0.25, 1.0))
        d = genlik * tepe * (0.55 + 0.45 * oyuk)
        if stil == "daginik":
            d += 0.0025 * math.sin(r[0] * 140 + faz[2]) * math.sin(r[1] * 120 + faz[3])
        v.co = v.co + v.normal * d
    # düzensiz saç dibi: sınır köşeleri tutam tutam aşağı/yukarı
    if stil in ("kisa", "daginik", "kivircik"):
        for v in bm.verts:
            if v.is_boundary:
                r = np.array(v.co) - head_c
                aci = math.atan2(r[0], -r[1])
                k = 0.5 + 0.5 * math.sin(aci * 22 + faz[4]) + 0.3 * math.sin(aci * 51 + faz[5])
                v.co.z -= 0.0045 * max(0.0, k) * (1.6 if stil == "daginik" else 1.0)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(me)
    bm.free()
    me.update()


def subset(face_ids, co, offset_fn=None):
    """Seçili özgün yüzlerden yerel mesh verisi: konumlar, yüzler, uv'ler, ağırlıklar, özgün köşe indeksleri."""
    used = sorted({v for fi in face_ids for v in FACES[fi]})
    remap = {v: i for i, v in enumerate(used)}
    pos = co[used].copy()
    if offset_fn is not None:
        pos = offset_fn(np.array(used), pos)
    faces = [[remap[v] for v in FACES[fi]] for fi in face_ids]
    uvs = [UVS[t] for fi in face_ids for t in FUV[fi]]
    weights = [list(VW[v]) for v in used]
    return pos, faces, uvs, weights, used

# ================================================================ karakter


def build_character(c):
    name = c["ad"]
    co = BASE.copy()
    for rel, w in macro_list(c) + list(c.get("hedef", [])):
        t = target(rel)
        if t is not None and abs(w) > 1e-5:
            co[t[0]] += w * t[1]
    bl = np.stack([co[:, 0], -co[:, 2], co[:, 1]], 1) * 0.1
    bl[:, 2] -= bl[BODY_V, 2].min()
    nrm = vertex_normals(bl)

    def joint(gname):
        return bl[GROUP_VERTS[gname]].mean(axis=0)

    def spec_pos(spec):
        st = spec["strategy"]
        if st == "CUBE":
            return joint(spec["cube_name"])
        if st == "MEAN":
            return bl[spec["vertex_indices"]].mean(axis=0)
        return bl[spec["vertex_index"]]

    J = {b: (spec_pos(s["head"]), spec_pos(s["tail"])) for b, s in RIG.items()}
    J["Root"] = (np.array([0.0, 0.0, 0.0]), np.array([0.0, 0.0, 0.12]))
    pelvis_z = J["pelvis"][0][2]
    neck_z = J["neck_01"][0][2]
    head_z = J["head"][0][2]
    knee_z = J["calf_l"][0][2]
    ankle_z = J["foot_l"][0][2]
    sh_l, sh_r = J["upperarm_l"][0], J["upperarm_r"][0]
    el_l, el_r = J["lowerarm_l"][0], J["lowerarm_r"][0]
    le, re = joint("helper-l-eye"), joint("helper-r-eye")
    skirt_v = GROUP_VERTS["helper-skirt"]
    waist_z = bl[skirt_v, 2].max()
    teeth = bl[GROUP_VERTS["helper-upper-teeth"]]
    R = c["renk"]
    M = {k: f"{name}_{k}" for k in ("Ten", "Kas", "Dudak", "Sandalet", "Goz", "GozIris", "GozAk", "Sac", "Kumas", "Kemer", "Bordur", "Kusak")}
    material(M["Ten"], R["Ten"], 0.62)
    material(M["Kas"], tuple(x * 0.9 for x in R["Sac"]), 0.8)
    material(M["Dudak"], (R["Ten"][0] * 0.86, R["Ten"][1] * 0.6, R["Ten"][2] * 0.58), 0.5)
    material(M["Sandalet"], R["Sandalet"], 0.75)
    material(M["Goz"], (0.03, 0.025, 0.02), 0.1)
    material(M["GozIris"], GOZ_IRIS, 0.12)
    material(M["GozAk"], GOZ_AK, 0.2)
    material(M["Sac"], R["Sac"], 0.55)
    material(M["Kumas"], R["Kumas"], 0.9)
    material(M["Kemer"], R["Kemer"], 0.6, 0.3 if R["Kemer"][0] > 0.6 else 0.0)
    material(M["Bordur"], R["Bordur"], 0.85)
    material(M["Kusak"], R.get("Kusak", R["Bordur"]), 0.85)

    def arm_dist(p, side_sign):
        sh = sh_l if side_sign > 0 else sh_r
        el = el_l if side_sign > 0 else el_r
        d = el - sh
        return float(np.dot(p - sh, d / np.linalg.norm(d)))

    sleeve = {"kisa": 0.13, "cok_kisa": 0.06, "yok": -0.02}[c.get("kol", "kisa")]
    top_low = waist_z - 0.06

    # ---------------- Gövde malzemeleri (kaş, dudak, sandalet) ve giysi altında kalan yüzler
    def in_top(v):
        p = bl[v]
        if p[2] < top_low or p[2] > neck_z - 0.012:
            return False
        dom = DOMINANT[v]
        if dom.startswith(("upperarm", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky")):
            sgn = 1 if dom.endswith("_l") else -1
            return arm_dist(p, sgn) < sleeve
        if dom.startswith(("thigh", "calf")):
            return False
        return True

    # etek/elbisenin örttüğü kalça ve uyluklar (diz boyu: etek ucundan biraz yukarısı; bilek boyu: baldır ortasına kadar)
    etek_ucu = {"diz": knee_z + 0.05, "diz_alti": knee_z - 0.06, "bilek": 0.0}[c["etek_boy"]] if c["giysi"] else 0.0
    gizle_alt = etek_ucu + 0.09 if c.get("etek_boy") != "bilek" else 0.34
    alt_kemikler = ("pelvis", "spine_01", "thigh_l", "thigh_r") + (("calf_l", "calf_r") if c.get("etek_boy") == "bilek" else ())

    def under_skirt(v):
        p = bl[v]
        return DOMINANT[v] in alt_kemikler and gizle_alt < p[2] < top_low + 0.05

    body_faces, body_mats = [], []
    hidden = 0
    for fi in GROUP_FACES["body"]:
        f = FACES[fi]
        pts = bl[f]
        doms = [DOMINANT[v] for v in f]
        # giysinin tamamen örttüğü gövde yüzleri silinir (içi görünmez, çakışma olmaz)
        if c["giysi"] and all(in_top(v) for v in f) and pts[:, 2].min() > top_low + 0.03 and pts[:, 2].max() < neck_z - 0.05:
            if all(not d.startswith(("upperarm",)) for d in doms):
                hidden += 1
                continue
        if c["giysi"] and all(under_skirt(v) for v in f):
            hidden += 1
            continue
        mat = M["Ten"]
        zc = pts[:, 2].mean()
        if zc < ankle_z + 0.005 and all(d.startswith(("foot", "ball")) for d in doms) and pts[:, 2].max() < ankle_z + 0.02:
            mat = M["Sandalet"]
            if pts[:, 2].min() > 0.035 and abs(pts[:, 1].mean() - J["foot_l"][0][1]) < 0.06 and pts[:, 2].min() > 0.05:
                mat = M["Ten"]  # ayak üstü açık: sandalet, yalnız taban ve kayış
        elif ankle_z + 0.012 < zc < ankle_z + 0.035:
            mat = M["Sandalet"]  # bilek kayışı
        else:
            for eye in (le, re):
                dx = pts[:, 0] - eye[0]
                dz = pts[:, 2] - eye[2]
                if (np.all(np.abs(dx) < 0.022) and np.all(np.abs(pts[:, 0]) > 0.009) and np.all(dz > 0.012 + 0.10 * np.abs(dx)) and np.all(dz < 0.026 + 0.12 * np.abs(dx))
                        and np.all(pts[:, 1] < eye[1] + 0.004) and nrm[f, 1].mean() < -0.3):
                    mat = M["Kas"]
            if mat == M["Ten"]:
                tz0, tz1 = teeth[:, 2].min(), teeth[:, 2].max()
                ty = teeth[:, 1].min()
                if (np.all(np.abs(pts[:, 0]) < 0.024) and np.all(pts[:, 2] > tz0 - 0.016) and np.all(pts[:, 2] < tz1 - 0.001)
                        and np.all(pts[:, 1] < ty + 0.004) and nrm[f, 1].mean() < -0.55):
                    w = 0.024 - 0.4 * np.abs(pts[:, 2] - (tz0 + tz1) * 0.5 + 0.006)
                    if np.all(np.abs(pts[:, 0]) < np.maximum(w, 0.008)):
                        mat = M["Dudak"]
            if mat == M["Ten"] and c.get("sakal"):
                # kısa sakal: çene, yanaklar ve dudak üstü
                if (pts[:, 2].max() < le[2] - 0.045 and pts[:, 2].min() > neck_z + 0.01 and np.all(pts[:, 1] < J["head"][0][1] - 0.005)
                        and all(d in ("head", "neck_01") for d in doms)):
                    if not np.all(np.abs(pts[:, 0]) < 0.02) or pts[:, 2].mean() < teeth[:, 2].min() - 0.012 or pts[:, 2].mean() > teeth[:, 2].max():
                        mat = M["Kas"]
        body_faces.append(fi)
        body_mats.append(mat)

    objs = []
    pos, faces, uvs, wts, used = subset(body_faces, bl)
    used_mats = [m for m in M.values() if m in set(body_mats)]
    objs.append(build_mesh_object("Govde", pos, faces, uvs, body_mats, used_mats, wts))

    # ---------------- Gözler
    eye_faces = GROUP_FACES["helper-l-eye"] + GROUP_FACES["helper-r-eye"]
    pos, faces, uvs, wts, used = subset(eye_faces, bl)
    gozler = build_mesh_object("Gozler", pos, faces, uvs, [M["GozAk"]] * len(faces), [M["GozAk"]], wts)
    goz_r = float(np.mean([np.linalg.norm(bl[v] - le) for v in GROUP_VERTS["helper-l-eye"]]))
    ileri = np.array([0.0, -1.0, 0.0])
    goz_y = (le[1] + re[1]) * 0.5
    iris_cos, bebek_cos = math.cos(math.radians(31)), math.cos(math.radians(13))
    goz_duz = [((0.0, goz_y - goz_r * iris_cos, 0.0), (0.0, -1.0, 0.0)), ((0.0, goz_y - goz_r * bebek_cos, 0.0), (0.0, -1.0, 0.0))]

    def goz_malzemesi(cen, eski_mat, bolge):
        merkez = le if abs(cen[0] - le[0]) < abs(cen[0] - re[0]) else re
        d = cen - merkez
        n = np.linalg.norm(d)
        if n < 1e-6:
            return M["GozAk"]
        cs = float(np.dot(d / n, ileri))
        if cs > bebek_cos:
            return M["Goz"]
        if cs > iris_cos:
            return M["GozIris"]
        return M["GozAk"]

    keskin_kes(gozler, goz_duz, goz_malzemesi)
    objs.append(gozler)

    # ---------------- Saç: kafa derisinden kalınlaştırılmış kep; uzun saçta sırta inen perde, topuzda arkada topuz
    style = c["sac"]
    head_vs = [v for v in BODY_V.tolist() if DOMINANT[v] == "head"]
    head_c = bl[head_vs].mean(axis=0)
    head_back_y = bl[head_vs, 1].max()
    eye_z = (le[2] + re[2]) * 0.5
    front_z = {"daginik": eye_z + 0.036, "kivircik": eye_z + 0.044, "uzun": eye_z + 0.05, "topuz": eye_z + 0.052, "kisa": eye_z + 0.046}[style]
    back_z = head_z - (0.07 if style == "uzun" else 0.012)

    def hairline(p):
        dx = p[0] - head_c[0]
        dy = p[1] - head_c[1]
        ang = math.atan2(abs(dx), -dy)
        side_z = eye_z + 0.022
        if ang < math.pi / 2:
            t = ang / (math.pi / 2)
            t = t * t * (3 - 2 * t)
            return front_z + (side_z - front_z) * t
        t = (ang - math.pi / 2) / (math.pi / 2)
        t = t * t * (3 - 2 * t)
        return side_z + (back_z - side_z) * t

    def is_scalp(v):
        p = bl[v]
        if DOMINANT[v] not in ("head", "neck_01"):
            return False
        if abs(p[0] - head_c[0]) > 0.074 and p[2] < eye_z + 0.04:
            return False  # kulaklar
        return p[2] > hairline(p)

    hair_faces = [fi for fi in GROUP_FACES["body"] if all(is_scalp(v) for v in FACES[fi])]
    edge_count = {}
    for fi in hair_faces:
        f = FACES[fi]
        for k in range(len(f)):
            e = tuple(sorted((f[k], f[(k + 1) % len(f)])))
            edge_count[e] = edge_count.get(e, 0) + 1
    border = {v for e, n in edge_count.items() if n == 1 for v in e}
    rng = np.random.default_rng(sum(ord(ch) for ch in name))
    hair_noise = rng.normal(0.0, 1.0, len(BASE))

    def hair_offset(idx, p):
        amt = 0.011 + 0.017 * np.clip((p[:, 2] - eye_z) / 0.11, 0, 1)
        if style == "kivircik":
            amt = amt + 0.012 + 0.008 * np.sin(p[:, 0] * 190) * np.sin(p[:, 1] * 170) * np.sin(p[:, 2] * 210)
        elif style == "daginik":
            amt = amt + 0.006 + 0.007 * np.abs(hair_noise[idx])
        elif style == "uzun":
            amt = amt + 0.004
        edge = np.array([0.3 if v in border else 1.0 for v in idx])
        return p + nrm[idx] * (amt * edge)[:, None]

    pos, faces, uvs, wts, used = subset(hair_faces, bl, hair_offset)
    sac = build_mesh_object("Sac", pos, faces, uvs, [M["Sac"]] * len(faces), [M["Sac"]], wts)
    sinir_yumusat(sac, 5)
    sac_tellendir(sac, style, head_c, eye_z, float(pos[:, 2].max()), sum(ord(ch) for ch in name))
    objs.append(sac)

    if style == "uzun":
        nz, ny = J["neck_01"][0][2], J["neck_01"][0][1]
        sy = J["spine_03"][0][1]

        def is_curtain(v):
            p = bl[v]
            if DOMINANT[v] not in ("head", "neck_01", "spine_03", "spine_02", "clavicle_l", "clavicle_r"):
                return False
            x = abs(p[0])
            if p[2] > head_z + 0.02:
                return False
            zmin = nz - 0.26 + 3.0 * x * x
            if p[2] < zmin:
                return False
            if x > 0.08 + 0.5 * max(0.0, nz + 0.02 - p[2]):
                return False
            plane = ny - 0.004 if p[2] > nz - 0.04 else sy + 0.01
            return p[1] > plane

        cur_faces = [fi for fi in GROUP_FACES["body"] if all(is_curtain(v) for v in FACES[fi])]

        def cur_offset(idx, p):
            amt = 0.013 + 0.022 * np.clip((nz - p[:, 2]) / 0.22, 0, 1)
            return p + nrm[idx] * amt[:, None]

        pos, faces, uvs, wts, used = subset(cur_faces, bl, cur_offset)
        objs.append(build_mesh_object("Sac_Uzun", pos, faces, uvs, [M["Sac"]] * len(faces), [M["Sac"]], wts))

    if style == "topuz":
        bm = bmesh.new()
        center = Vector((0.0, head_back_y + 0.025, head_z + 0.07))
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.05)
        for v in bm.verts:
            v.co = Vector((v.co.x * 1.2, v.co.y * 0.85, v.co.z * 0.9)) + center
        me = bpy.data.meshes.new("Topuz")
        bm.to_mesh(me)
        bm.free()
        me.materials.append(bpy.data.materials[M["Sac"]])
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        bun = bpy.data.objects.new("Topuz", me)
        bpy.context.scene.collection.objects.link(bun)
        vg = bun.vertex_groups.new(name="head")
        vg.add(list(range(len(me.vertices))), 1.0, 'REPLACE')
        objs.append(bun)

    # ---------------- Giysi: üst (tayt yardımcısından), etek, kemer, kuşak
    if c["giysi"]:
        cloth_faces, cloth_mats, cloth_bolge = [], [], []
        offsets = {}
        hem = {"diz": knee_z + 0.05, "diz_alti": knee_z - 0.06, "bilek": 0.0}[c["etek_boy"]]
        for fi in GROUP_FACES["helper-tights"]:
            f = FACES[fi]
            if all(in_top(v) for v in f):
                pts = bl[f]
                mat = M["Kumas"]
                if waist_z - 0.035 < pts[:, 2].mean() < waist_z + 0.02:
                    mat = M["Kemer"]
                elif c.get("kusak"):
                    # sol omuzdan sağ kalçaya çapraz kuşak (himation)
                    a = np.array([0.16, 0.0, neck_z - 0.02])
                    b = np.array([-0.15, 0.0, waist_z - 0.02])
                    d = (b - a) / np.linalg.norm(b - a)
                    rel = pts - a
                    rel[:, 1] = 0.0
                    dist = np.linalg.norm(rel - np.outer(rel @ d, d), axis=1)
                    if np.all(dist < 0.075):
                        mat = M["Kusak"]
                elif (DOMINANT[f[0]].startswith("upperarm")
                                                         and arm_dist(pts.mean(axis=0), 1 if DOMINANT[f[0]].endswith("_l") else -1) > sleeve - 0.025):
                    mat = M["Bordur"]
                cloth_faces.append(fi)
                cloth_mats.append(mat)
                kol_say = sum(1 for v in f if DOMINANT[v].startswith("upperarm"))
                cloth_bolge.append(0 if kol_say * 2 < len(f) else (1 if DOMINANT[f[0]].endswith("_l") else 2))
        skirt_start = len(cloth_faces)
        for fi in GROUP_FACES["helper-skirt"]:
            pts = bl[FACES[fi]]
            if pts[:, 2].min() < hem:
                continue
            mat = M["Kumas"]
            if pts[:, 2].min() < hem + 0.035 or (c["etek_boy"] == "bilek" and pts[:, 2].min() < 0.12):
                mat = M["Bordur"]
            if pts[:, 2].max() > waist_z - 0.035:
                mat = M["Kemer"]
            cloth_faces.append(fi)
            cloth_mats.append(mat)
            cloth_bolge.append(0)

        def cloth_offset(idx, p):
            out = p.copy()
            for i, v in enumerate(idx):
                base = 0.007
                if GROUP_VERTS_SET["helper-skirt"].__contains__(v):
                    base = 0.004
                    # etek kalçadan aşağı hafifçe açılır
                    drop = max(0.0, waist_z - p[i, 2])
                    flare = 0.05 * drop
                    radial = np.array([p[i, 0], p[i, 1] - J["pelvis"][0][1], 0.0])
                    ln = np.linalg.norm(radial)
                    if ln > 1e-6:
                        out[i] += radial / ln * flare
                if abs(p[i, 2] - waist_z) < 0.03:
                    base += 0.006
                out[i] += nrm[v] * base
            return out

        pos, faces, uvs, wts, used = subset(cloth_faces, bl, cloth_offset)
        # etek köşeleri: bacak arası köşeler iki bacağa birden bağlansın (yürürken yırtılmasın)
        for i, v in enumerate(used):
            if v in GROUP_VERTS_SET["helper-skirt"]:
                p = pos[i]
                drop = float(np.clip((waist_z - p[2]) / 0.5, 0, 1))
                x = p[0]
                side_l = float(np.clip(0.5 + x / 0.16, 0, 1))
                wts[i] = [("pelvis", 1.0 - 0.6 * drop), ("thigh_l", 0.6 * drop * side_l), ("thigh_r", 0.6 * drop * (1 - side_l))]
                if c["etek_boy"] == "bilek" and p[2] < knee_z:
                    k = float(np.clip((knee_z - p[2]) / knee_z, 0, 1)) * 0.25
                    wts[i] = [(b, w * (1 - k)) for b, w in wts[i]] + [("calf_l", k * side_l), ("calf_r", k * (1 - side_l))]
        mats = [m for m in M.values() if m in set(cloth_mats)]
        giysi = build_mesh_object("Giysi", pos, faces, uvs, cloth_mats, mats, wts)
        kemer_alt, kemer_ust = waist_z - 0.035, waist_z + 0.02
        bordur_z = hem + 0.035 if c["etek_boy"] != "bilek" else 0.12
        duzlemler = [((0, 0, kemer_alt), (0, 0, 1)), ((0, 0, kemer_ust), (0, 0, 1)), ((0, 0, bordur_z), (0, 0, 1))]
        kollar = []
        for sgn, sh, el in ((1, sh_l, el_l), (-1, sh_r, el_r)):
            d = (el - sh) / np.linalg.norm(el - sh)
            kollar.append((sgn, sh, d))
            duzlemler.append((tuple(sh + d * (sleeve - 0.025)), tuple(d)))
        kusak = None
        if c.get("kusak"):
            ka = np.array([0.16, 0.0, neck_z - 0.02])
            kb = np.array([-0.15, 0.0, waist_z - 0.02])
            kd = (kb - ka) / np.linalg.norm(kb - ka)
            kn = np.array([-kd[2], 0.0, kd[0]])
            kusak = (ka, kn)
            duzlemler.append((tuple(ka + kn * 0.075), tuple(kn)))
            duzlemler.append((tuple(ka - kn * 0.075), tuple(kn)))

        def giysi_malzemesi(cen, eski_mat, bolge):
            z = cen[2]
            if kemer_alt < z < kemer_ust:
                return M["Kemer"]
            if z <= kemer_alt:
                return M["Bordur"] if z < bordur_z else M["Kumas"]
            if bolge in (1, 2):
                sgn, sh, d = kollar[bolge - 1]
                if float(np.dot(cen - sh, d)) > sleeve - 0.025:
                    return M["Bordur"]
            if kusak is not None and abs(float(np.dot(cen - kusak[0], kusak[1]))) < 0.075:
                return M["Kusak"]
            return M["Kumas"]

        sinir_yumusat(giysi, 6, kemer_ust)
        keskin_kes(giysi, duzlemler, giysi_malzemesi, cloth_bolge)
        objs.append(giysi)

    # ---------------- İskelet
    arm = bpy.data.armatures.new(name + "_Iskelet")
    ao = bpy.data.objects.new("Iskelet", arm)
    bpy.context.scene.collection.objects.link(ao)
    bpy.context.view_layer.update()
    for o in list(bpy.context.scene.objects):
        if o is not None:
            o.select_set(False)
    bpy.context.view_layer.objects.active = ao
    ao.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for b, s in RIG.items():
        eb = arm.edit_bones.new(b)
        h, t = J[b]
        if np.linalg.norm(t - h) < 1e-4:
            t = h + np.array([0.0, 0.0, 0.02])
        eb.head = Vector(h)
        eb.tail = Vector(t)
        eb.roll = s.get("roll", 0.0) if b != "Root" else 0.0
    for b, s in RIG.items():
        if s["parent"]:
            arm.edit_bones[b].parent = arm.edit_bones[s["parent"]]
            arm.edit_bones[b].use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    for ob in objs:
        ob.parent = ao
        mod = ob.modifiers.new("Armature", 'ARMATURE')
        mod.object = ao
    print(name, "gizlenen gövde yüzü:", hidden, "yükseklik:", round(float(bl[BODY_V, 2].max()), 3))
    return ao, objs


GROUP_VERTS_SET = {g: set(v.tolist()) for g, v in GROUP_VERTS.items()}


def export_character(ao, objs, filename):
    bpy.context.view_layer.update()
    for o in list(bpy.context.scene.objects):
        if o is not None:
            o.select_set(False)
    for o in [ao] + objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = ao
    path = os.path.join(OUT_DIR, filename + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        bake_space_transform=False, mesh_smooth_type='FACE', use_mesh_modifiers=False,
        add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        armature_nodetype='NULL', use_armature_deform_only=False, bake_anim=False, path_mode='AUTO')
    print("FBX:", path)


def pose_for_preview(ao):
    """Önizlemede A-pozu yerine doğal duruş: kollar aşağı."""
    pb = ao.pose.bones
    for side, sgn in (("l", 1), ("r", -1)):
        b = pb.get("upperarm_" + side)
        if b:
            b.rotation_mode = 'XYZ'
        # kemik eksenleri karakterden karaktere değişebilir: dünya uzayında döndürürüz
    bpy.context.view_layer.update()


def render_preview(path, chars):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 700
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.055, 0.07, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    scene.world = world
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 50
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    n = len(chars)
    width = (n - 1) * 0.75
    cam.location = (width / 2 + 0.0, -7.8, 1.25)
    cam.rotation_euler = (math.radians(88), 0, 0)
    cam_data.lens = 50 if n <= 4 else 30
    scene.camera = cam
    for i, (nm, (x, y)) in enumerate([(c, (i * 0.75, 0.0)) for i, c in enumerate(chars)]):
        pass
    key = bpy.data.lights.new("Key", 'AREA')
    key.energy = 900
    key.size = 3
    ko = bpy.data.objects.new("Key", key)
    ko.location = (width / 2 - 3, -4, 4)
    ko.rotation_euler = (math.radians(55), 0, math.radians(-35))
    scene.collection.objects.link(ko)
    rim = bpy.data.lights.new("Rim", 'AREA')
    rim.energy = 500
    rim.size = 4
    ro = bpy.data.objects.new("Rim", rim)
    ro.location = (width / 2 + 3, 3, 3)
    ro.rotation_euler = (math.radians(-60), 0, math.radians(150))
    scene.collection.objects.link(ro)
    floor = bpy.data.meshes.new("Floor")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=20)
    bm.to_mesh(floor)
    bm.free()
    fo = bpy.data.objects.new("Floor", floor)
    floor.materials.append(material("Zemin", (0.25, 0.23, 0.21), 0.9))
    scene.collection.objects.link(fo)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("Önizleme:", path)


GOZ_IRIS = (0.24, 0.14, 0.07)
GOZ_AK = (0.80, 0.76, 0.70)

PARLAKLIK = dict(Ten=(0.38, 0.0), Kas=(0.15, 0.0), Dudak=(0.45, 0.0), Sandalet=(0.3, 0.0), Goz=(0.9, 0.0),
                 GozIris=(0.85, 0.0), GozAk=(0.75, 0.0),
                 Sac=(0.42, 0.0), Kumas=(0.1, 0.0), Kemer=(0.42, 0.0), Bordur=(0.12, 0.0), Kusak=(0.15, 0.0))


def write_material_table():
    """Unity kurulum aracı malzemeleri bu tablodan üretir: ad r g b (sRGB) parlaklık metallik."""
    lines = []
    for c in KARAKTERLER:
        R = c["renk"]
        cols = dict(Ten=R["Ten"], Kas=tuple(x * 0.9 for x in R["Sac"]),
                    Dudak=(R["Ten"][0] * 0.86, R["Ten"][1] * 0.6, R["Ten"][2] * 0.58), Sandalet=R["Sandalet"],
                    Goz=(0.03, 0.025, 0.02), GozIris=GOZ_IRIS, GozAk=GOZ_AK, Sac=R["Sac"], Kumas=R["Kumas"], Kemer=R["Kemer"], Bordur=R["Bordur"],
                    Kusak=R.get("Kusak", R["Bordur"]))
        for k, col in cols.items():
            sm, mt = PARLAKLIK[k]
            if k == "Kemer" and R["Kemer"][0] > 0.6:
                sm, mt = 0.55, 0.6  # altın / bronz toka
            lines.append(f"{c['ad']}_{k} {col[0]:.4f} {col[1]:.4f} {col[2]:.4f} {sm:.2f} {mt:.2f}")
    with open(os.path.join(OUT_DIR, "karakter_malzemeleri.txt"), "w") as f:
        f.write("\n".join(lines) + "\n")


def main():
    clear_scene()
    write_material_table()
    done = []
    for i, c in enumerate(KARAKTERLER):
        if ONLY and c["ad"] not in ONLY:
            continue
        ao, objs = build_character(c)
        export_character(ao, objs, c["ad"])
        # önizleme için yan yana diz; .blend içinde ad çakışmasın
        ao.location.x = len(done) * 0.75
        for o in [ao] + objs:
            o.name = c["ad"] + "." + o.name
        done.append(c["ad"])
    if PREVIEW:
        render_preview(PREVIEW, done)


main()
