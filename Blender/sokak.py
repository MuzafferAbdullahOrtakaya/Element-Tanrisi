"""
Element Tanrısı - Sparta sokağı ve ev eşyaları üretici (Blender 4.2+ / 5.x, bpy). Hepsi bizim kodumuz.

Üretilen modeller (FBX; Blender -Y ön, Z yukarı. Unity (x,y,z) = Blender (x,z,y), yani ön Unity -Z):
  Ev_Tek, Ev_Iki (iki katlı, balkonlu; yanan ev), Duvar_Bahce, Pazar_Tezgahi, Kuyu, Testi, Kova,
  Kilic_Xiphos, Masa, Sedir, Tabure, Yatak, Dolap, Kapi, Merdiven_Kirik, Kandil, Fici, Sepet, Cuval,
  Kiris_Yanik, Sutun_Ahsap
Malzeme adları Unity kurulum aracındaki adlarla aynıdır (M_Siva, M_Kiremit, M_Ahsap ...).
UV: kutu izdüşümü, 1 UV birimi = 2 m (döşenebilir dokular için).

Kullanım: python sokak.py -- <fbx_cikti_klasoru> [onizleme.png]
"""
import bpy
import bmesh
import math
import os
import random
import sys
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_DIR = ARGS[0] if ARGS else "."
PREVIEW = ARGS[1] if len(ARGS) > 1 else ""
os.makedirs(OUT_DIR, exist_ok=True)
random.seed(5)

RENK = {
    "M_Siva": (0.80, 0.75, 0.66), "M_Siva_Boya": (0.48, 0.18, 0.11), "M_Tas": (0.47, 0.44, 0.40),
    "M_Kiremit": (0.60, 0.29, 0.17), "M_Kiremit_Koyu": (0.45, 0.20, 0.12), "M_Ahsap": (0.42, 0.28, 0.17),
    "M_Ahsap_Koyu": (0.22, 0.14, 0.09), "M_Ahsap_Yanik": (0.05, 0.04, 0.035), "M_Kor": (0.3, 0.06, 0.01),
    "M_Kumas_Kirmizi": (0.55, 0.12, 0.09), "M_Kumas_Krem": (0.80, 0.74, 0.62), "M_Kumas_Mavi": (0.18, 0.26, 0.42),
    "M_Hasir": (0.62, 0.50, 0.30), "M_Pismis_Toprak": (0.64, 0.34, 0.18), "M_Siyah_Figur": (0.05, 0.04, 0.035),
    "M_Meyve_Kirmizi": (0.6, 0.1, 0.08), "M_Meyve_Yesil": (0.35, 0.45, 0.15), "M_Meyve_Turuncu": (0.85, 0.45, 0.1),
    "M_Su": (0.05, 0.12, 0.14), "M_Pencere": (0.02, 0.02, 0.025), "M_Ip": (0.52, 0.44, 0.31),
    "M_Bronz": (0.66, 0.45, 0.21), "M_Metal": (0.82, 0.82, 0.84), "M_Metal_Koyu": (0.4, 0.4, 0.42),
    "M_Deri": (0.24, 0.14, 0.08), "M_Ekmek": (0.70, 0.48, 0.25), "M_Cuval": (0.55, 0.47, 0.33),
}


def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        c = RENK.get(name, (0.5, 0.5, 0.5))
        lin = tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)
        m.diffuse_color = (*lin, 1)
        try:
            if not m.use_nodes:
                m.use_nodes = True
            m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lin, 1)
            m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8
        except Exception:
            pass
    return m


class Builder:
    """Bir modelin parçalarını tek bmesh içinde toplar; her yüzün malzemesi ayrı tutulur.
    Eksen: Blender -Y (ön) Unity'de -Z olur; Unity (x, y, z) = Blender (x, z, y)."""

    def __init__(self):
        self.bm = bmesh.new()
        self.mats = []

    def mi(self, name):
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def _tag(self, faces, m):
        idx = self.mi(m)
        for f in faces:
            f.material_index = idx

    def box(self, center, size, m, rot_z=0.0, bevel=0.0):
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = res["verts"]
        sx, sy, sz = size
        mtx = Matrix.Translation(Vector(center)) @ Matrix.Rotation(rot_z, 4, 'Z') @ Matrix.Diagonal((sx, sy, sz, 1))
        bmesh.ops.transform(self.bm, matrix=mtx, verts=verts)
        faces = list({f for v in verts for f in v.link_faces})
        if bevel > 0:
            edges = list({e for f in faces for e in f.edges})
            r = bmesh.ops.bevel(self.bm, geom=edges + verts, offset=bevel, segments=1, affect='EDGES', profile=0.5)
            faces = list({f for v in self.bm.verts if v.select or True for f in []})  # yer tutucu
            faces = [f for f in self.bm.faces if f.material_index == 0 and f.tag is False]
        self._tag([f for f in {f for v in verts if v.is_valid for f in v.link_faces}], m)
        return verts

    def box_rot(self, center, size, m, matrix):
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = res["verts"]
        mtx = Matrix.Translation(Vector(center)) @ matrix @ Matrix.Diagonal((size[0], size[1], size[2], 1))
        bmesh.ops.transform(self.bm, matrix=mtx, verts=verts)
        self._tag(list({f for v in verts for f in v.link_faces}), m)
        return verts

    def cyl(self, center, r1, r2, depth, m, seg=12, axis='Z', cap=True):
        res = bmesh.ops.create_cone(self.bm, cap_ends=cap, cap_tris=False, segments=seg, radius1=r1, radius2=r2, depth=depth)
        verts = res["verts"]
        rot = Matrix.Identity(4)
        if axis == 'X':
            rot = Matrix.Rotation(math.pi / 2, 4, 'Y')
        elif axis == 'Y':
            rot = Matrix.Rotation(math.pi / 2, 4, 'X')
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(Vector(center)) @ rot, verts=verts)
        self._tag(list({f for v in verts for f in v.link_faces}), m)
        return verts

    def cyl_between(self, a, b, r, m, seg=8):
        a = Vector(a)
        b = Vector(b)
        d = b - a
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=d.length)
        verts = res["verts"]
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation((a + b) / 2) @ q.to_matrix().to_4x4(), verts=verts)
        self._tag(list({f for v in verts for f in v.link_faces}), m)
        return verts

    def sphere(self, center, r, m, scale=(1, 1, 1), u=10, v=7):
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=u, v_segments=v, radius=r)
        verts = res["verts"]
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(Vector(center)) @ Matrix.Diagonal((*scale, 1)), verts=verts)
        self._tag(list({f for v_ in verts for f in v_.link_faces}), m)
        return verts

    def lathe(self, profile, m, seg=16, center=(0, 0, 0), mats=None, closed_top=False):
        """profile: [(r, z)] alttan üste. mats: halka aralıkları için malzeme listesi (isteğe bağlı)."""
        rings = []
        for (r, z) in profile:
            ring = []
            for i in range(seg):
                a = 2 * math.pi * i / seg
                ring.append(self.bm.verts.new((center[0] + r * math.cos(a), center[1] + r * math.sin(a), center[2] + z)))
            rings.append(ring)
        faces = []
        for k in range(len(rings) - 1):
            mk = mats[k] if mats else m
            idx = self.mi(mk)
            for i in range(seg):
                f = self.bm.faces.new((rings[k][i], rings[k][(i + 1) % seg], rings[k + 1][(i + 1) % seg], rings[k + 1][i]))
                f.material_index = idx
                faces.append(f)
        if profile[0][0] > 1e-4:
            f = self.bm.faces.new(list(reversed(rings[0])))
            f.material_index = self.mi(m)
        if closed_top and profile[-1][0] > 1e-4:
            f = self.bm.faces.new(rings[-1])
            f.material_index = self.mi(mats[-1] if mats else m)
        return rings

    def poly_prism(self, pts2d, z0, z1, m, plane='XZ', offset=0.0):
        """Düz çokgen (x, z) noktaları, Y boyunca kalınlık (plane XZ) ile prizma."""
        top, bot = [], []
        for (x, z) in pts2d:
            bot.append(self.bm.verts.new((x, offset + z0, z)))
            top.append(self.bm.verts.new((x, offset + z1, z)))
        idx = self.mi(m)
        n = len(pts2d)
        f = self.bm.faces.new(bot)
        f.material_index = idx
        f = self.bm.faces.new(list(reversed(top)))
        f.material_index = idx
        for i in range(n):
            f = self.bm.faces.new((bot[i], bot[(i + 1) % n], top[(i + 1) % n], top[i]))
            f.material_index = idx
        return bot + top

    def finish(self, name, parent=None, smooth=False):
        bm = self.bm
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        uv = bm.loops.layers.uv.verify()
        for f in bm.faces:
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                co = loop.vert.co
                if ax == 0:
                    loop[uv].uv = (co.y * 0.5, co.z * 0.5)
                elif ax == 1:
                    loop[uv].uv = (co.x * 0.5, co.z * 0.5)
                else:
                    loop[uv].uv = (co.x * 0.5, co.y * 0.5)
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        for mn in self.mats:
            me.materials.append(mat(mn))
        me.polygons.foreach_set("use_smooth", [smooth] * len(me.polygons))
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        if parent is not None:
            ob.parent = parent
        return ob


EXPORTED = []


def export(objs, filename):
    bpy.context.view_layer.update()
    for o in list(bpy.context.scene.objects):
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT_DIR, filename + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=True,
                             add_leaf_bones=False, bake_anim=False, path_mode='AUTO')
    EXPORTED.append((filename, objs))
    print("FBX:", path)


def single(name, build, smooth=False):
    b = Builder()
    build(b)
    ob = b.finish(name, smooth=smooth)
    export([ob], name)
    return ob

# ================================================================ mimari


def roof_tiles(b, x0, x1, y_eave, y_ridge, z_eave, z_ridge, step=0.21, mat_a="M_Kiremit", mat_b="M_Kiremit_Koyu"):
    """Eğimli çatıda yarım silindir kiremit sıraları (oluktan mahyaya)."""
    a = Vector((0, y_eave, z_eave))
    c = Vector((0, y_ridge, z_ridge))
    d = c - a
    length = d.length
    q = Vector((0, 0, 1)).rotation_difference(d.normalized())
    # alt tahta (kiremitlerin altı)
    mid = (a + c) / 2
    n = Vector((0, -d.z, d.y)).normalized()
    if n.z < 0:
        n = -n
    deck_c = mid - n * 0.03
    rotm = q.to_matrix().to_4x4()
    b.box_rot((((x0 + x1) / 2), deck_c.y, deck_c.z), (x1 - x0, 0.06, length), "M_Ahsap_Koyu", rotm @ Matrix.Identity(4))
    count = int((x1 - x0) / step)
    for i in range(count + 1):
        x = x0 + i * (x1 - x0) / max(count, 1)
        m = mat_a if random.random() > 0.22 else mat_b
        res = bmesh.ops.create_cone(b.bm, cap_ends=False, segments=8, radius1=0.085, radius2=0.075, depth=length)
        verts = res["verts"]
        # yarım silindir: alt yarıyı bastır
        for v in verts:
            if v.co.y < 0:
                v.co.y = 0.0
            v.co.y *= 0.9
        # silindir ekseni Z; Y yönü yüzey normali olmalı
        rot = q.to_matrix().to_4x4()
        bmesh.ops.transform(b.bm, matrix=Matrix.Translation(Vector((x, mid.y, mid.z)) + n * 0.005) @ rot @ Matrix.Rotation(0.0, 4, 'Z'), verts=verts)
        idx = b.mi(m)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = idx


def gable_house(b, w, d, h, roof_h, door=True, windows=2, plinth=0.45, paint=True, overhang=0.35, door_x=0.0):
    """Tek katlı ev gövdesi: kaide, sıva, boya şeridi, kapı çerçevesi, pencere, kiriş uçları, kırma çatı."""
    hw, hd = w / 2, d / 2
    b.box((0, 0, plinth / 2), (w + 0.12, d + 0.12, plinth), "M_Tas")
    b.box((0, 0, plinth + (h - plinth) / 2), (w, d, h - plinth), "M_Siva")
    if paint:
        b.box((0, 0, plinth + 0.45), (w + 0.02, d + 0.02, 0.9), "M_Siva_Boya")
    # alınlık (üçgen duvar, X uçlarında)
    for sx in (-1, 1):
        pts = [(-hd, h), (hd, h), (0, h + roof_h)]
        verts = []
        for (y, z) in pts:
            verts.append(b.bm.verts.new((sx * hw - 0.0, y, z)))
            verts.append(b.bm.verts.new((sx * (hw - 0.25), y, z)))
        idx = b.mi("M_Siva")
        f = b.bm.faces.new([verts[0], verts[2], verts[4]])
        f.material_index = idx
        f = b.bm.faces.new([verts[1], verts[5], verts[3]])
        f.material_index = idx
        for i, j in ((0, 2), (2, 4), (4, 0)):
            f = b.bm.faces.new([verts[i], verts[j], verts[j + 1], verts[i + 1]])
            f.material_index = idx
    # çatı: iki eğim, mahya X boyunca
    for sy in (-1, 1):
        roof_tiles(b, -hw - overhang, hw + overhang, sy * (hd + overhang), 0.0, h - overhang * roof_h / hd, h + roof_h)
    b.cyl((0, 0, h + roof_h + 0.04), 0.11, 0.11, w + 2 * overhang, "M_Kiremit_Koyu", seg=8, axis='X')
    # kiriş uçları
    n = int(w / 0.75)
    for i in range(n + 1):
        x = -hw + 0.3 + i * (w - 0.6) / max(n, 1)
        for sy in (-1, 1):
            b.box((x, sy * (hd + 0.12), h - 0.12), (0.14, 0.28, 0.14), "M_Ahsap_Koyu")
    if door:
        dx = door_x
        b.box((dx, -hd - 0.025, plinth + 1.05), (1.2, 0.05, 2.1), "M_Pencere")
        b.box((dx - 0.68, -hd - 0.06, plinth + 1.12), (0.16, 0.14, 2.3), "M_Ahsap_Koyu")
        b.box((dx + 0.68, -hd - 0.06, plinth + 1.12), (0.16, 0.14, 2.3), "M_Ahsap_Koyu")
        b.box((dx, -hd - 0.07, plinth + 2.3), (1.6, 0.16, 0.2), "M_Ahsap_Koyu")
        b.box((dx, -hd - 0.3, plinth * 0.5), (1.6, 0.6, plinth), "M_Tas")  # eşik basamağı
    for i in range(windows):
        wx = (-hw + (i + 1) * w / (windows + 1)) if not door else (dx + (2.0 if i == 0 else -2.0))
        if abs(wx) > hw - 0.6:
            continue
        b.box((wx, -hd - 0.02, h * 0.62), (0.6, 0.04, 0.7), "M_Pencere")
        b.box((wx, -hd - 0.05, h * 0.62 - 0.4), (0.8, 0.12, 0.08), "M_Ahsap_Koyu")
        b.box((wx, -hd - 0.05, h * 0.62 + 0.4), (0.8, 0.12, 0.08), "M_Ahsap_Koyu")
        for sx in (-1, 1):
            b.box((wx + sx * 0.48, -hd - 0.08, h * 0.62), (0.34, 0.05, 0.76), "M_Ahsap", rot_z=sx * 0.5)


def ev_tek():
    b = Builder()
    gable_house(b, 6.0, 5.0, 3.4, 1.1, door=True, windows=2)
    return b.finish("Ev_Govde")


def ev_iki():
    """İki katlı ev (Anka'nın evi). Pencereler ayrı nesne: yangında malzemesi değişir."""
    w, d, h1, h2 = 7.0, 6.0, 3.2, 6.3
    hw, hd = w / 2, d / 2
    b = Builder()
    b.box((0, 0, 0.25), (w + 0.12, d + 0.12, 0.5), "M_Tas")
    b.box((0, 0, 0.5 + (h2 - 0.5) / 2), (w, d, h2 - 0.5), "M_Siva")
    b.box((0, 0, 0.5 + 0.45), (w + 0.02, d + 0.02, 0.9), "M_Siva_Boya")
    b.box((0, 0, h1), (w + 0.06, d + 0.06, 0.12), "M_Ahsap_Koyu")  # kat silmesi
    # balkon
    b.box((0, -hd - 0.6, h1 + 0.05), (w - 1.0, 1.2, 0.12), "M_Ahsap")
    for i in range(9):
        x = -hw + 0.6 + i * (w - 1.2) / 8
        b.box((x, -hd - 1.15, h1 + 0.55), (0.07, 0.07, 0.9), "M_Ahsap_Koyu")
        b.box((x, -hd - 0.6, h1 - 0.25), (0.12, 1.15, 0.12), "M_Ahsap_Koyu")
    b.box((0, -hd - 1.15, h1 + 1.0), (w - 1.0, 0.09, 0.09), "M_Ahsap_Koyu")
    for sx in (-1, 1):
        b.box((sx * (hw - 0.55), -hd - 1.15, h1 / 2), (0.16, 0.16, h1), "M_Ahsap_Koyu")
    # kapı çerçevesi
    b.box((-1.2, -hd - 0.06, 0.5 + 1.12), (0.16, 0.14, 2.3), "M_Ahsap_Koyu")
    b.box((0.2, -hd - 0.06, 0.5 + 1.12), (0.16, 0.14, 2.3), "M_Ahsap_Koyu")
    b.box((-0.5, -hd - 0.07, 0.5 + 2.3), (1.6, 0.16, 0.2), "M_Ahsap_Koyu")
    b.box((-0.5, -hd - 0.3, 0.25), (1.6, 0.6, 0.5), "M_Tas")
    # alınlık + çatı
    for sx in (-1, 1):
        verts = []
        for (y, z) in [(-hd, h2), (hd, h2), (0, h2 + 1.3)]:
            verts.append(b.bm.verts.new((sx * hw, y, z)))
        f = b.bm.faces.new(verts if sx > 0 else list(reversed(verts)))
        f.material_index = b.mi("M_Siva")
    for sy in (-1, 1):
        roof_tiles(b, -hw - 0.35, hw + 0.35, sy * (hd + 0.35), 0.0, h2 - 0.35 * 1.3 / hd, h2 + 1.3)
    b.cyl((0, 0, h2 + 1.34), 0.11, 0.11, w + 0.7, "M_Kiremit_Koyu", seg=8, axis='X')
    for i in range(10):
        x = -hw + 0.3 + i * (w - 0.6) / 9
        for sy in (-1, 1):
            b.box((x, sy * (hd + 0.12), h2 - 0.12), (0.14, 0.28, 0.14), "M_Ahsap_Koyu")
    govde = b.finish("Ev_Govde")
    # pencereler (ayrı nesne)
    p = Builder()
    p.box((-0.5, -hd - 0.02, 0.5 + 1.05), (1.2, 0.04, 2.1), "M_Pencere")      # kapı boşluğu
    for x in (1.9, -2.6):
        p.box((x, -hd - 0.02, 1.9), (0.6, 0.04, 0.75), "M_Pencere")
    for x in (-1.9, 0.0, 1.9):
        p.box((x, -hd - 0.02, h1 + 1.4), (0.75 if x != 0 else 1.0, 0.04, 1.5 if x == 0 else 0.85), "M_Pencere")
    for y in (-1.2, 1.2):
        p.box((hw + 0.02, y, h1 + 1.5), (0.04, 0.7, 0.8), "M_Pencere")
        p.box((-hw - 0.02, y, 1.9), (0.04, 0.6, 0.7), "M_Pencere")
    pen = p.finish("Pencereler")  # kardeş nesne: FBX "Apply Transform" 2. seviye çocukları bozuyor
    return [govde, pen]


def duvar_bahce():
    b = Builder()
    b.box((0, 0, 0.2), (4.0, 0.5, 0.4), "M_Tas")
    b.box((0, 0, 1.2), (4.0, 0.42, 1.7), "M_Siva")
    for i in range(20):
        x = -1.9 + i * 0.2
        b.cyl((x, 0, 2.1), 0.09, 0.08, 0.6, "M_Kiremit" if i % 3 else "M_Kiremit_Koyu", seg=8, axis='Y')
    return b.finish("Duvar_Bahce")


def pazar_tezgahi():
    b = Builder()
    # masa
    b.box((0, 0, 0.88), (2.2, 1.0, 0.07), "M_Ahsap")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((sx * 1.0, sy * 0.42, 0.44), (0.08, 0.08, 0.88), "M_Ahsap_Koyu")
    b.box((0, -0.48, 0.6), (2.1, 0.03, 0.5), "M_Ahsap")  # ön tahta
    # direkler
    for sx in (-1, 1):
        b.box((sx * 1.1, -0.55, 1.2), (0.09, 0.09, 2.4), "M_Ahsap_Koyu")
        b.box((sx * 1.1, 0.55, 1.35), (0.09, 0.09, 2.7), "M_Ahsap_Koyu")
    # tente: çizgili, hafif sarkık
    stripes = 8
    for i in range(stripes):
        x0 = -1.25 + i * 2.5 / stripes
        x1 = x0 + 2.5 / stripes
        m = "M_Kumas_Kirmizi" if i % 2 == 0 else "M_Kumas_Krem"
        verts = []
        rows = 5
        for r in range(rows + 1):
            t = r / rows
            y = -0.85 + 1.5 * t
            z = 2.42 + 0.32 * t - 0.1 * math.sin(math.pi * t)
            verts.append((b.bm.verts.new((x0, y, z)), b.bm.verts.new((x1, y, z))))
        idx = b.mi(m)
        for r in range(rows):
            f = b.bm.faces.new((verts[r][0], verts[r][1], verts[r + 1][1], verts[r + 1][0]))
            f.material_index = idx
        # sarkan saçak
        a0 = b.bm.verts.new((x0, -0.85, 2.42))
        a1 = b.bm.verts.new((x1, -0.85, 2.42))
        a2 = b.bm.verts.new(((x0 + x1) / 2, -0.86, 2.18))
        f = b.bm.faces.new((a0, a2, a1))
        f.material_index = idx
    # mallar
    for i, (x, m) in enumerate(((-0.7, "M_Meyve_Kirmizi"), (0.0, "M_Meyve_Turuncu"), (0.7, "M_Meyve_Yesil"))):
        b.lathe([(0.2, 0.0), (0.26, 0.1), (0.27, 0.16), (0.24, 0.165)], "M_Hasir", seg=12, center=(x, -0.05, 0.92))
        for k in range(9):
            a = k * 2.4
            rr = 0.13 * (k % 3) / 2
            b.sphere((x + rr * math.cos(a), -0.05 + rr * math.sin(a), 1.08 + 0.03 * (k // 3)), 0.055, m, u=8, v=6)
    for x in (-0.95, 0.95):
        b.lathe([(0.0, 0.0), (0.1, 0.02), (0.16, 0.2), (0.12, 0.34), (0.05, 0.4), (0.06, 0.44)], "M_Pismis_Toprak", seg=12, center=(x, 0.3, 0.92))
    b.box((0.3, 0.75, 0.22), (0.6, 0.45, 0.44), "M_Ahsap")
    b.box((-0.4, 0.8, 0.18), (0.5, 0.4, 0.36), "M_Ahsap_Koyu")
    return b.finish("Pazar_Tezgahi")


def kuyu():
    b = Builder()
    b.lathe([(0.78, 0.0), (0.78, 0.82), (0.82, 0.86), (0.82, 0.92), (0.58, 0.92), (0.58, 0.4)], "M_Tas", seg=20)
    b.cyl((0, 0, 0.42), 0.58, 0.58, 0.02, "M_Su", seg=20)
    for sx in (-1, 1):
        b.box((sx * 0.72, 0, 1.35), (0.12, 0.12, 1.0), "M_Ahsap_Koyu")
    b.cyl((0, 0, 1.75), 0.07, 0.07, 1.6, "M_Ahsap", seg=8, axis='X')
    b.box((0.95, 0, 1.62), (0.05, 0.05, 0.28), "M_Ahsap_Koyu")
    b.cyl((0, 0, 1.4), 0.012, 0.012, 0.7, "M_Ip", seg=5)
    b.lathe([(0.11, 0.0), (0.13, 0.2), (0.12, 0.2), (0.1, 0.02)], "M_Ahsap", seg=10, center=(0, 0, 0.85))
    # çatı (iki eğik tahta)
    for sy in (-1, 1):
        b.box_rot((0, sy * 0.35, 2.05), (1.8, 0.9, 0.05), "M_Kiremit", Matrix.Rotation(sy * -0.55, 4, 'X'))
    return b.finish("Kuyu")


def testi(b, c=(0, 0, 0), s=1.0):
    prof = [(0.07, 0.0), (0.1, 0.03), (0.15, 0.14), (0.16, 0.22), (0.14, 0.3), (0.09, 0.36), (0.05, 0.4), (0.05, 0.44), (0.07, 0.46), (0.06, 0.47)]
    prof = [(r * s, z * s) for r, z in prof]
    mats = ["M_Pismis_Toprak", "M_Pismis_Toprak", "M_Siyah_Figur", "M_Pismis_Toprak", "M_Siyah_Figur", "M_Pismis_Toprak",
            "M_Pismis_Toprak", "M_Siyah_Figur", "M_Pismis_Toprak"]
    b.lathe(prof, "M_Pismis_Toprak", seg=14, center=c, mats=mats)
    # kulplar
    for sx in (-1, 1):
        res = bmesh.ops.create_cone(b.bm, cap_ends=False, segments=6, radius1=0.014 * s, radius2=0.014 * s, depth=0.12 * s)
        bmesh.ops.transform(b.bm, matrix=Matrix.Translation(Vector((c[0] + sx * 0.165 * s, c[1], c[2] + 0.27 * s))) @ Matrix.Rotation(sx * 0.4, 4, 'Y'), verts=res["verts"])
        idx = b.mi("M_Pismis_Toprak")
        for f in {f for v in res["verts"] for f in v.link_faces}:
            f.material_index = idx
    b.cyl_between((c[0], c[1] + 0.1 * s, c[2] + 0.42 * s), (c[0], c[1] + 0.155 * s, c[2] + 0.26 * s), 0.015 * s, "M_Pismis_Toprak", seg=6)


def kova(b, c=(0, 0, 0)):
    b.lathe([(0.0, 0.0), (0.13, 0.0), (0.155, 0.3), (0.14, 0.3), (0.12, 0.03), (0.0, 0.03)], "M_Ahsap", seg=14, center=c)
    for z in (0.06, 0.24):
        b.cyl((c[0], c[1], c[2] + z), 0.137 + z * 0.08, 0.137 + z * 0.08, 0.025, "M_Metal_Koyu", seg=14)
    # kulp
    pts = []
    for i in range(9):
        a = math.pi * i / 8
        pts.append(Vector((c[0] + 0.155 * math.cos(a), c[1], c[2] + 0.3 + 0.16 * math.sin(a))))
    for i in range(8):
        b.cyl_between(pts[i], pts[i + 1], 0.008, "M_Metal", seg=5)


def kilic(b):
    """Xiphos: bıçak +Y yönünde (Unity +Z), yassı yüzler Z'ye bakar (Unity +Y). Kabza merkezi orijinde (el burayı tutar).
    Eksen eşlemesi (deneyle doğrulandı): Unity (x, y, z) = Blender (x, z, y)."""
    stations = [(0.0, 0.022), (0.08, 0.02), (0.25, 0.024), (0.4, 0.029), (0.5, 0.026), (0.58, 0.012), (0.62, 0.0)]
    rings = []
    for (l, w) in stations:
        y = 0.06 + l
        t = 0.006 if w > 0 else 0.0
        rings.append([b.bm.verts.new((-w, y, 0)), b.bm.verts.new((0, y, t)), b.bm.verts.new((w, y, 0)), b.bm.verts.new((0, y, -t))])
    idx = b.mi("M_Metal")
    for k in range(len(rings) - 1):
        for i in range(4):
            a, c_ = rings[k][i], rings[k][(i + 1) % 4]
            d, e = rings[k + 1][(i + 1) % 4], rings[k + 1][i]
            if d == e:
                f = b.bm.faces.new((a, c_, d))
            else:
                try:
                    f = b.bm.faces.new((a, c_, d, e))
                except ValueError:
                    continue
            f.material_index = idx
    f = b.bm.faces.new(list(reversed(rings[0])))
    f.material_index = idx
    b.box((0, 0.05, 0), (0.12, 0.03, 0.03), "M_Bronz")
    b.cyl((0, 0.0, 0), 0.016, 0.016, 0.1, "M_Deri", seg=8, axis='Y')
    b.sphere((0, -0.065, 0), 0.025, "M_Bronz", scale=(1.2, 0.8, 1.0), u=8, v=6)


def masa(b, c=(0, 0, 0)):
    x, y, z = c
    b.box((x, y, z + 0.74), (1.6, 0.8, 0.06), "M_Ahsap")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((x + sx * 0.72, y + sy * 0.32, z + 0.36), (0.07, 0.07, 0.72), "M_Ahsap_Koyu")
    b.box((x, y, z + 0.18), (1.4, 0.05, 0.05), "M_Ahsap_Koyu")
    b.lathe([(0.0, 0.0), (0.06, 0.0), (0.12, 0.06), (0.13, 0.07)], "M_Pismis_Toprak", seg=12, center=(x - 0.3, y, z + 0.77))
    for dx in (0.2, 0.45):
        b.lathe([(0.0, 0.0), (0.03, 0.0), (0.04, 0.08), (0.045, 0.1)], "M_Pismis_Toprak", seg=10, center=(x + dx, y + 0.1, z + 0.77))
    b.sphere((x - 0.3, y, z + 0.84), 0.07, "M_Ekmek", scale=(1.3, 1.0, 0.6), u=8, v=6)


def build_all():
    single("Ev_Tek", lambda b: gable_house(b, 6.0, 5.0, 3.4, 1.1, door=True, windows=2))
    objs = ev_iki()
    export(objs, "Ev_Iki")
    single("Duvar_Bahce", lambda b: duvar_bahce_into(b))
    export([pazar_tezgahi()], "Pazar_Tezgahi")
    export([kuyu()], "Kuyu")
    single("Testi", lambda b: testi(b), smooth=True)
    single("Kova", lambda b: kova(b), smooth=True)
    single("Kilic_Xiphos", kilic)
    single("Masa", lambda b: masa(b))
    single("Sedir", lambda b: (b.box((0, 0, 0.42), (1.5, 0.42, 0.07), "M_Ahsap"),
                               [b.box((sx * 0.65, sy * 0.15, 0.2), (0.07, 0.07, 0.4), "M_Ahsap_Koyu") for sx in (-1, 1) for sy in (-1, 1)]))
    single("Tabure", lambda b: (b.cyl((0, 0, 0.42), 0.2, 0.2, 0.06, "M_Ahsap", seg=12),
                                [b.cyl_between((0.13 * math.cos(a), 0.13 * math.sin(a), 0), (0.1 * math.cos(a), 0.1 * math.sin(a), 0.4), 0.025, "M_Ahsap_Koyu", seg=6)
                                 for a in (0.5, 2.6, 4.7)]))
    single("Yatak", yatak)
    single("Dolap", dolap)
    single("Kapi", kapi)
    single("Merdiven_Kirik", merdiven)
    single("Kandil", lambda b: (b.lathe([(0.0, 0.0), (0.05, 0.0), (0.07, 0.03), (0.04, 0.05), (0.0, 0.05)], "M_Pismis_Toprak", seg=10),
                                b.box((0.08, 0, 0.035), (0.06, 0.025, 0.02), "M_Pismis_Toprak")), smooth=True)
    single("Fici", lambda b: (b.lathe([(0.0, 0.0), (0.27, 0.0), (0.31, 0.2), (0.32, 0.4), (0.31, 0.6), (0.27, 0.8), (0.0, 0.8)], "M_Ahsap", seg=16),
                              [b.cyl((0, 0, z), r + 0.012, r + 0.012, 0.04, "M_Metal_Koyu", seg=16) for z, r in ((0.12, 0.29), (0.68, 0.29))]), smooth=True)
    single("Sepet", lambda b: b.lathe([(0.0, 0.0), (0.2, 0.0), (0.26, 0.28), (0.24, 0.28), (0.18, 0.03), (0.0, 0.03)], "M_Hasir", seg=14), smooth=True)
    single("Cuval", lambda b: b.sphere((0, 0, 0.3), 0.3, "M_Cuval", scale=(1.0, 0.8, 1.15), u=10, v=8), smooth=True)
    single("Kiris_Yanik", kiris)
    single("Sutun_Ahsap", lambda b: (b.box((0, 0, 1.6), (0.22, 0.22, 3.2), "M_Ahsap_Koyu"), b.box((0, 0, 3.15), (0.5, 0.3, 0.12), "M_Ahsap_Koyu")))
    single("Testi_Grubu", lambda b: [testi(b, (x, y, 0), s) for x, y, s in ((0, 0, 1.0), (0.35, 0.1, 0.85), (0.15, 0.35, 1.15), (-0.3, 0.25, 0.9))], smooth=True)


def duvar_bahce_into(b):
    b.box((0, 0, 0.2), (4.0, 0.5, 0.4), "M_Tas")
    b.box((0, 0, 1.25), (4.0, 0.42, 1.7), "M_Siva")
    for i in range(20):
        x = -1.9 + i * 0.2
        b.cyl((x, 0, 2.12), 0.09, 0.08, 0.6, "M_Kiremit" if i % 3 else "M_Kiremit_Koyu", seg=8, axis='Y')


def yatak(b):
    b.box((0, 0, 0.3), (2.0, 0.95, 0.12), "M_Ahsap_Koyu")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box((sx * 0.92, sy * 0.4, 0.15), (0.08, 0.08, 0.3), "M_Ahsap_Koyu")
    b.box((-0.98, 0, 0.55), (0.06, 0.95, 0.5), "M_Ahsap_Koyu")
    b.box((0, 0, 0.42), (1.9, 0.88, 0.14), "M_Kumas_Krem")
    b.box((0.25, 0, 0.5), (1.3, 0.92, 0.06), "M_Kumas_Mavi")
    b.sphere((-0.72, 0, 0.53), 0.16, "M_Kumas_Krem", scale=(1.0, 2.2, 0.5), u=8, v=6)


def dolap(b):
    b.box((0, 0, 0.9), (1.0, 0.5, 1.8), "M_Ahsap")
    for sx in (-1, 1):
        b.box((sx * 0.24, -0.255, 0.95), (0.42, 0.02, 1.5), "M_Ahsap_Koyu")
        b.sphere((sx * 0.06, -0.28, 0.95), 0.025, "M_Bronz", u=6, v=4)
    b.box((0, 0, 1.83), (1.06, 0.56, 0.06), "M_Ahsap_Koyu")


def kapi(b):
    """Menteşe sol kenarda (x=0), kapı +X yönüne uzanır, kalınlık Y'de."""
    for i in range(5):
        x = 0.11 + i * 0.22
        b.box((x, 0, 1.05), (0.21, 0.07, 2.1 - (i % 2) * 0.01), "M_Ahsap")
    for z in (0.35, 1.75):
        b.box((0.55, 0.05, z), (1.05, 0.04, 0.14), "M_Ahsap_Koyu")
    for z in (0.35, 1.75):
        for x in (0.15, 0.55, 0.95):
            b.sphere((x, -0.04, z), 0.018, "M_Metal_Koyu", u=6, v=4)
    b.cyl((0.95, -0.06, 1.0), 0.05, 0.05, 0.015, "M_Metal_Koyu", seg=10, axis='Y')


def merdiven(b):
    """Yanmış, alt kısmı çökmüş ahşap merdiven: 3 m yüksekliğe, 3.6 m boyunca (+Y)."""
    rise, run = 3.0, 3.6
    ang = math.atan2(rise, run)
    L = math.hypot(rise, run)
    for sx in (-1, 1):
        # üst yarı sağlam, alt yarı kırılıp yere düşmüş
        top_a = Vector((sx * 0.5, run * 0.55, rise * 0.55))
        top_b = Vector((sx * 0.5, run, rise))
        b.cyl_between(top_a, top_b, 0.07, "M_Ahsap_Yanik", seg=6)
        low_a = Vector((sx * 0.5 + sx * 0.15, run * 0.15, 0.08))
        low_b = Vector((sx * 0.5, run * 0.45, 0.35 + 0.3 * (sx > 0)))
        b.cyl_between(low_a, low_b, 0.07, "M_Ahsap_Yanik", seg=6)
    for i in range(12):
        t = (i + 0.5) / 12
        y = run * t
        z = rise * t
        if t < 0.5:
            if i % 3 == 0:
                b.box((0.1 * i - 0.4, y, 0.05), (0.9, 0.24, 0.05), "M_Ahsap_Yanik", rot_z=0.3 * (i % 2) - 0.15)
            continue
        if i == 7:
            b.box_rot((0.2, y, z - 0.2), (1.0, 0.26, 0.05), "M_Ahsap_Yanik", Matrix.Rotation(0.7, 4, 'Y'))
            continue
        b.box((0, y, z), (1.0, 0.26, 0.05), "M_Ahsap_Yanik" if i % 2 else "M_Ahsap_Koyu")
    for i in range(6):
        b.box((random.uniform(-0.6, 0.6), random.uniform(0.2, 1.6), 0.04), (random.uniform(0.3, 0.8), 0.12, 0.06), "M_Kor",
              rot_z=random.uniform(0, 3))


def kiris(b):
    b.box((0, 0, 0.1), (3.0, 0.22, 0.2), "M_Ahsap_Yanik")
    for i in range(5):
        b.box((-1.2 + i * 0.6, 0, 0.21), (0.25, 0.18, 0.03), "M_Kor")


def render_preview(path):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.25, 0.28, 0.33, 1)
    scene.world = world
    # nesneleri ızgaraya diz
    x = 0.0
    y = 0.0
    row_h = 0.0
    for name, objs in EXPORTED:
        root = objs[0]
        dims = root.dimensions
        if x > 22:
            x = 0.0
            y += row_h + 2.0
            row_h = 0.0
        root.location = (x + dims.x / 2, y + dims.y / 2, 0)
        x += dims.x + 1.2
        row_h = max(row_h, dims.y)
    cam_data = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = (12, -22, 20)
    cam.rotation_euler = (math.radians(52), 0, 0)
    cam_data.lens = 24
    scene.camera = cam
    sun = bpy.data.lights.new("Sun", 'SUN')
    sun.energy = 3.5
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))
    scene.collection.objects.link(so)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("Önizleme:", path)


for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
build_all()
if PREVIEW:
    render_preview(PREVIEW)
