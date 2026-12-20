"""
Element Tanrısı - prototip modelleri (Blender 4.2+ / 5.x, Python betiği)

Komut satırından (Windows örneği):
  "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" --background --python modeller.py -- ^
      "<Unity projesi>\\Assets\\_Project\\Art\\Models" "ElementTanrisi_Modeller.blend"

Blender içinden: Scripting sekmesinde bu dosyayı açıp Run Script. Çıkış klasörü verilmezse
bu dosyanın yanındaki "Modeller" klasörüne yazar.

Kurallar (Hasan ve Yusuf için):
  - 1 Blender birimi = 1 metre. Modeller orijinde, ayak/taban z=0'da.
  - Karakterler -Y yönüne bakar (Unity'de +Z ileri). Sağ kol -X tarafındadır.
  - Karakter parçalarının orijini eklem noktasındadır (kalça, omuz, boyun). Unity'deki
    ProceduralHumanoid parçaları ADLARIYLA bulur: Govde, Etek, Kafa, Migfer, Sorguc, Gozler,
    Pelerin, Kol_L, Kol_R, Bacak_L, Bacak_R, Kilic, KilicUcu. Bu adları değiştirmeyin.
  - Malzeme adları (M_Bronz, M_Tas ...) Unity'deki malzemelerle eşleşir; adları koruyun.
  - FBX ayarı: Apply Transform açık, Forward -Z, Up Y, FBX_SCALE_ALL.
  - Apply Transform iç içe parçaları bozduğu için betik dışa aktarırken tüm parçaları köke bağlar.
    Elle dışa aktarıyorsanız aynısını yapın (parçaları köke bağlayın); Unity hiyerarşiyi kendi kurar.
"""
import bpy
import bmesh
import math
import os
import random
import sys
from mathutils import Matrix, Vector

random.seed(7)

# ---------------------------------------------------------------- argümanlar

def _args():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.getcwd()
    out_dir = rest[0] if len(rest) > 0 else os.path.join(here, "Modeller")
    blend_path = rest[1] if len(rest) > 1 else ""
    preview_dir = rest[2] if len(rest) > 2 else ""
    return out_dir, blend_path, preview_dir


OUT_DIR, BLEND_PATH, PREVIEW_DIR = _args()
os.makedirs(OUT_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
SCENE = bpy.context.scene

# ---------------------------------------------------------------- malzemeler

MATS = {}


def material(name, color, metallic=0.0, roughness=0.7, emission=None, strength=1.0):
    m = bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    bsdf = None
    if m.node_tree is not None:
        for n in m.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED':
                bsdf = n
    if bsdf is not None:
        bsdf.inputs['Base Color'].default_value = (color[0], color[1], color[2], 1.0)
        bsdf.inputs['Metallic'].default_value = metallic
        bsdf.inputs['Roughness'].default_value = roughness
        if emission is not None:
            key = 'Emission Color' if 'Emission Color' in bsdf.inputs else 'Emission'
            bsdf.inputs[key].default_value = (emission[0], emission[1], emission[2], 1.0)
            if 'Emission Strength' in bsdf.inputs:
                bsdf.inputs['Emission Strength'].default_value = strength
    m.diffuse_color = (color[0], color[1], color[2], 1.0)
    m.metallic = metallic
    m.roughness = roughness
    MATS[name] = m
    return m


material("M_Ten", (0.42, 0.29, 0.22), roughness=0.6)
material("M_Bronz", (0.50, 0.33, 0.15), metallic=0.85, roughness=0.4)
material("M_Bronz_Koyu", (0.25, 0.17, 0.10), metallic=0.7, roughness=0.55)
material("M_Kirmizi", (0.45, 0.05, 0.04), roughness=0.75)
material("M_Deri", (0.17, 0.10, 0.06), roughness=0.7)
material("M_Kumas_Koyu", (0.11, 0.10, 0.10), roughness=0.9)
material("M_Eskiya_Kumas", (0.19, 0.15, 0.11), roughness=0.9)
material("M_Metal", (0.75, 0.76, 0.78), metallic=1.0, roughness=0.25)
material("M_Metal_Koyu", (0.40, 0.40, 0.42), metallic=0.9, roughness=0.5)
material("M_Ahsap", (0.28, 0.18, 0.11), roughness=0.75)
material("M_Goz", (0.02, 0.02, 0.02), emission=(1.0, 0.92, 0.75), strength=4.0)
material("M_Goz_Eskiya", (0.02, 0.02, 0.02), emission=(1.0, 0.45, 0.10), strength=4.0)
material("M_Tas", (0.40, 0.38, 0.35), roughness=0.85)
material("M_Tas_Zemin", (0.25, 0.24, 0.23), roughness=0.65)
material("M_Kil", (0.45, 0.24, 0.13), roughness=0.7)
material("M_Ates", (0.10, 0.03, 0.0), emission=(1.0, 0.38, 0.08), strength=6.0)
material("M_Siyah", (0.03, 0.03, 0.03), roughness=0.8)
material("M_Sembol_Ates", (0.08, 0.07, 0.06), emission=(1.0, 0.45, 0.10), strength=0.5)
material("M_Sembol_Su", (0.08, 0.07, 0.06), emission=(0.20, 0.50, 1.00), strength=0.5)
material("M_Sembol_Toprak", (0.08, 0.07, 0.06), emission=(0.45, 0.80, 0.30), strength=0.5)
material("M_Sembol_Hava", (0.08, 0.07, 0.06), emission=(0.75, 0.90, 1.00), strength=0.5)

# ---------------------------------------------------------------- nesne yardımcıları

WORLD = {}
COLL = None


def new_collection(name):
    global COLL
    COLL = bpy.data.collections.new(name)
    SCENE.collection.children.link(COLL)
    WORLD.clear()
    return COLL


def place(ob, world, parent):
    w = Vector(world)
    WORLD[ob.name] = w.copy()
    if parent is not None:
        ob.parent = parent
        ob.location = w - WORLD[parent.name]
    else:
        ob.location = w


def empty(name, world=(0, 0, 0), parent=None):
    ob = bpy.data.objects.new(name, None)
    ob.empty_display_type = 'PLAIN_AXES'
    ob.empty_display_size = 0.1
    COLL.objects.link(ob)
    place(ob, world, parent)
    return ob


def set_smooth(me, smooth):
    try:
        if smooth:
            me.shade_smooth()
        else:
            me.shade_flat()
    except AttributeError:
        for p in me.polygons:
            p.use_smooth = smooth


def finish(bm, name, mat, origin=(0, 0, 0), parent=None, smooth=False, recalc=True):
    if recalc:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=-Vector(origin))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    set_smooth(me, smooth)
    me.materials.append(MATS[mat])
    ob = bpy.data.objects.new(name, me)
    COLL.objects.link(ob)
    place(ob, origin, parent)
    return ob

# ---------------------------------------------------------------- şekil yardımcıları


def box(bm, center, size, bevel=0.0):
    m = Matrix.Translation(Vector(center)) @ Matrix.Diagonal(Vector((size[0], size[1], size[2], 1.0)))
    verts = bmesh.ops.create_cube(bm, size=1.0, matrix=m)['verts']
    if bevel > 0:
        bevel_verts(bm, verts, bevel)
    return verts


def bevel_verts(bm, verts, amount, segments=1):
    edges = list({e for v in verts for e in v.link_edges})
    bmesh.ops.bevel(bm, geom=edges, offset=amount, offset_type='OFFSET', segments=segments,
                    profile=0.5, affect='EDGES', clamp_overlap=True)


def tapered(bm, z0, z1, hw0, hd0, hw1, hd1, cx=0.0, cy=0.0, bevel=0.0):
    vs = []
    for (z, hw, hd) in ((z0, hw0, hd0), (z1, hw1, hd1)):
        for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            vs.append(bm.verts.new((cx + sx * hw, cy + sy * hd, z)))
    b, t = vs[:4], vs[4:]
    bm.faces.new(b[::-1])
    bm.faces.new(t)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((b[i], b[j], t[j], t[i]))
    if bevel > 0:
        bevel_verts(bm, vs, bevel)


def fan_cap(bm, ring, up):
    c = Vector((0.0, 0.0, 0.0))
    for v in ring:
        c += v.co
    c /= len(ring)
    cv = bm.verts.new(c)
    n = len(ring)
    for i in range(n):
        j = (i + 1) % n
        if up:
            bm.faces.new((ring[i], ring[j], cv))
        else:
            bm.faces.new((ring[j], ring[i], cv))


def lathe(bm, profile, segments, matrix=None, rmul=None, zjitter_top=0.0,
          cap_bottom=True, cap_top=True, phase=0.0):
    M = matrix if matrix is not None else Matrix.Identity(4)
    rings = []
    last = len(profile) - 1
    for k, (r, z) in enumerate(profile):
        ring = []
        for i in range(segments):
            a = phase + 2.0 * math.pi * i / segments
            rr = r * (rmul(i, k) if rmul else 1.0)
            zz = z
            if zjitter_top and k == last:
                zz += random.uniform(-zjitter_top, zjitter_top * 0.6)
            ring.append(bm.verts.new(M @ Vector((rr * math.cos(a), rr * math.sin(a), zz))))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(segments):
            j = (i + 1) % segments
            bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
    if cap_bottom:
        fan_cap(bm, rings[0], up=False)
    if cap_top:
        fan_cap(bm, rings[-1], up=True)
    return rings


def cylinder_between(bm, p0, p1, r0, r1, segments=8, caps=True):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    rot = Vector((0.0, 0.0, 1.0)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    M = Matrix.Translation(p0) @ rot
    lathe(bm, [(r0, 0.0), (r1, d.length)], segments, matrix=M, cap_bottom=caps, cap_top=caps)


def sphere(bm, center, radius, scale=(1, 1, 1), u=12, v=8):
    m = Matrix.Translation(Vector(center)) @ Matrix.Diagonal(Vector((scale[0], scale[1], scale[2], 1.0)))
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=radius, matrix=m)


def crest(bm, center, th0, th1, r_in, r_out_fn, half_w, n):
    c = Vector(center)
    stations = []
    for i in range(n + 1):
        th = math.radians(th0 + (th1 - th0) * i / n)
        d = Vector((0.0, -math.cos(th), math.sin(th)))
        pin = c + d * r_in
        pout = c + d * r_out_fn(th)
        st = [bm.verts.new(pin + Vector((-half_w, 0, 0))), bm.verts.new(pin + Vector((half_w, 0, 0))),
              bm.verts.new(pout + Vector((half_w, 0, 0))), bm.verts.new(pout + Vector((-half_w, 0, 0)))]
        stations.append(st)
    for i in range(n):
        a, b = stations[i], stations[i + 1]
        for k in range(4):
            l = (k + 1) % 4
            bm.faces.new((a[k], a[l], b[l], b[k]))
    bm.faces.new(stations[0][::-1])
    bm.faces.new(stations[-1])


def sheet(bm, fn, nu, nv, thickness, inward):
    inward = Vector(inward)
    outer = [[bm.verts.new(fn(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
    inner = [[bm.verts.new(fn(i / nu, j / nv) + inward * thickness) for i in range(nu + 1)] for j in range(nv + 1)]
    for j in range(nv):
        for i in range(nu):
            bm.faces.new((outer[j][i], outer[j][i + 1], outer[j + 1][i + 1], outer[j + 1][i]))
            bm.faces.new((inner[j][i], inner[j + 1][i], inner[j + 1][i + 1], inner[j][i + 1]))
    for i in range(nu):
        bm.faces.new((outer[0][i + 1], outer[0][i], inner[0][i], inner[0][i + 1]))
        bm.faces.new((outer[nv][i], outer[nv][i + 1], inner[nv][i + 1], inner[nv][i]))
    for j in range(nv):
        bm.faces.new((outer[j][0], outer[j + 1][0], inner[j + 1][0], inner[j][0]))
        bm.faces.new((outer[j + 1][nu], outer[j][nu], inner[j][nu], inner[j + 1][nu]))


def blade(bm, stations, M, curve=None):
    """Bıçak: yerel Z boyunca; genişlik yerel Y, kalınlık yerel X. Son istasyonun genişliği 0 ise uç."""
    rings = []
    for (z, hw, ht) in stations:
        off = curve(z) if curve else 0.0
        if hw <= 1e-5:
            rings.append([bm.verts.new(M @ Vector((0.0, off, z)))])
        else:
            pts = [Vector((0.0, off + hw, z)), Vector((ht, off, z)), Vector((0.0, off - hw, z)), Vector((-ht, off, z))]
            rings.append([bm.verts.new(M @ p) for p in pts])
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        if len(b) == 1:
            for i in range(4):
                bm.faces.new((a[i], a[(i + 1) % 4], b[0]))
        else:
            for i in range(4):
                bm.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]))
    bm.faces.new(rings[0][::-1])


def flat_poly_front(bm, pts_xz, y):
    """Önü -Y'ye bakan düz çokgen (x, z noktaları). Sıra kendiliğinden düzeltilir."""
    area = 0.0
    for i in range(len(pts_xz)):
        x0, z0 = pts_xz[i]
        x1, z1 = pts_xz[(i + 1) % len(pts_xz)]
        area += x0 * z1 - x1 * z0
    pts = pts_xz if area > 0 else list(reversed(pts_xz))
    bm.faces.new([bm.verts.new((x, y, z)) for (x, z) in pts])


def triangle_outline(bm, cx, cz, radius, width, y, up=True, bar=False):
    s = 1.0 if up else -1.0
    outer, inner = [], []
    for k in range(3):
        a = math.radians(90.0 * s + 120.0 * k)
        outer.append((cx + math.cos(a) * radius, cz + math.sin(a) * radius))
        ri = radius - width * 2.0
        inner.append((cx + math.cos(a) * ri, cz + math.sin(a) * ri))
    for k in range(3):
        l = (k + 1) % 3
        flat_poly_front(bm, [outer[k], outer[l], inner[l], inner[k]], y)
    if bar:
        bz = cz + (-0.15 * radius if up else 0.15 * radius)
        hw = radius * 0.75
        flat_poly_front(bm, [(cx - hw, bz - width * 0.5), (cx + hw, bz - width * 0.5),
                             (cx + hw, bz + width * 0.5), (cx - hw, bz + width * 0.5)], y)

# ---------------------------------------------------------------- dışa aktarma

EXPORTED = []


def export_model(root, filename):
    # Blender'ın FBX "Apply Transform" (bake_space_transform) seçeneği 2. seviye ve altındaki
    # çocukların dönüşünü bozuyor (kafa, kollar, pelerin yere yatık çıkıyordu). Bu yüzden dışa
    # aktarırken bütün parçaları geçici olarak köke bağlarız; .blend içindeki hiyerarşi korunur.
    # Unity'de ProceduralHumanoid hiyerarşiyi (Kafa->Govde, Kilic->Kol_R ...) oyun başında geri kurar.
    bpy.context.view_layer.update()  # yeni nesnelerin matrix_world'ü ancak güncellemeden sonra doğru olur
    nested = [(o, o.parent, o.matrix_world.copy()) for o in root.children_recursive if o.parent is not root]
    for o, _, mw in nested:
        o.parent = root
        o.matrix_world = mw
    bpy.context.view_layer.update()
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    objs = [root] + list(root.children_recursive)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(OUT_DIR, filename + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=True,
        add_leaf_bones=False, bake_anim=False, path_mode='AUTO')
    for o, parent, mw in nested:
        o.parent = parent
        o.matrix_world = mw
    bpy.context.view_layer.update()
    # .blend içinde ad çakışmasın diye parçalara model önekini ekle (FBX'te sade adlar kalır)
    for o in objs:
        if o is not root:
            o.name = filename + "." + o.name
    EXPORTED.append((root, filename))
    print("FBX:", path)

# ================================================================ KARAKTERLER


def humanoid(name, kind):
    new_collection(name)
    root = empty(name)
    lykiay = kind == "lykiay"
    cloth = "M_Kumas_Koyu" if lykiay else "M_Eskiya_Kumas"

    # Gövde (kalça ekleminde döner)
    bm = bmesh.new()
    flat = Matrix.Diagonal(Vector((1.0, 0.62, 1.0, 1.0)))
    if lykiay:
        # Kaslı zırh: elips kesitli, göğüs öne çıkık
        lathe(bm, [(0.15, 0.92), (0.165, 1.02), (0.205, 1.20), (0.225, 1.33), (0.205, 1.43), (0.10, 1.48)], 14,
              matrix=flat, rmul=lambda i, k: 1.0 + (0.08 if (k in (2, 3) and 9 <= i <= 12) else 0.0), phase=math.pi / 14)
    else:
        lathe(bm, [(0.17, 0.88), (0.18, 1.02), (0.21, 1.22), (0.22, 1.36), (0.19, 1.43), (0.09, 1.47)], 12, matrix=flat)
    govde = finish(bm, "Govde", "M_Bronz" if lykiay else cloth, origin=(0, 0, 0.98), parent=root, smooth=True)
    if lykiay:
        bm = bmesh.new()
        for sx in (-1, 1):
            sphere(bm, (sx * 0.235, 0.0, 1.40), 0.085, scale=(1.0, 1.0, 0.7), u=10, v=6)
        lathe(bm, [(0.2, 0.915), (0.205, 0.955)], 14, matrix=flat)
        finish(bm, "Omuzluk", "M_Bronz_Koyu", origin=(0, 0, 0.98), parent=govde, smooth=True)

    # Etek (deri şeritli / tunik)
    bm = bmesh.new()
    prof = [(0.20, 0.68), (0.17, 0.82), (0.155, 0.97)] if lykiay else [(0.215, 0.58), (0.185, 0.76), (0.165, 0.94)]
    lathe(bm, prof, 16, rmul=lambda i, k: (1.0 if i % 2 == 0 else 0.9) if k == 0 else 1.0, cap_bottom=True)
    finish(bm, "Etek", "M_Deri" if lykiay else "M_Kumas_Koyu", origin=(0, 0, 0.98), parent=govde)

    # Kafa (boyunda döner)
    neck = (0, 0, 1.47)
    bm = bmesh.new()
    lathe(bm, [(0.055, 1.42), (0.05, 1.56)], 8)
    sphere(bm, (0, -0.005, 1.63), 0.115, scale=(1, 1, 1.08), u=12, v=8)
    kafa = finish(bm, "Kafa", "M_Ten", origin=neck, parent=govde, smooth=True)

    if lykiay:
        bm = bmesh.new()
        sphere(bm, (0, 0, 1.645), 0.135, scale=(1.0, 1.08, 1.05), u=14, v=10)
        lathe(bm, [(0.118, 1.52), (0.132, 1.60)], 14)
        box(bm, (0, -0.15, 1.60), (0.02, 0.015, 0.07))
        finish(bm, "Migfer", "M_Bronz", origin=neck, parent=kafa, smooth=True)

        bm = bmesh.new()
        crest(bm, (0, 0.01, 1.66), 25.0, 172.0, 0.12,
              lambda th: 0.15 + 0.12 * (math.sin(th) ** 0.7), 0.026, 16)
        finish(bm, "Sorguc", "M_Kirmizi", origin=neck, parent=kafa)

        # Pelerin (omuzlardan sarkar)
        def cape(u, v):
            x = (u * 2.0 - 1.0)
            px = x * (0.21 + 0.07 * v)
            pz = 1.44 - v * 0.92
            py = 0.14 + 0.08 * v - 0.05 * x * x + 0.012 * math.sin(x * 3.0 + v * 4.0)
            return Vector((px, py, pz))
        bm = bmesh.new()
        sheet(bm, cape, 6, 8, 0.012, (0, -1, 0))
        finish(bm, "Pelerin", "M_Kirmizi", origin=(0, 0.13, 1.44), parent=govde, smooth=True)
    else:
        bm = bmesh.new()
        lathe(bm, [(0.15, 1.47), (0.155, 1.60), (0.13, 1.72), (0.07, 1.80), (0.015, 1.84)], 12,
              matrix=Matrix.Translation((0, 0.02, 0)))
        finish(bm, "Kukuleta", "M_Kumas_Koyu", origin=neck, parent=kafa, smooth=True)

    # Gözler (ışıldar)
    bm = bmesh.new()
    ey = -0.142 if lykiay else -0.150
    ez = 1.655 if lykiay else 1.64
    for sx in (-1, 1):
        sphere(bm, (sx * 0.045, ey, ez), 0.016, u=8, v=6)
    finish(bm, "Gozler", "M_Goz" if lykiay else "M_Goz_Eskiya", origin=neck, parent=kafa, smooth=True)

    # Bacaklar (kalça ekleminde döner). Sağ taraf -X.
    for side, sx in (("R", -1), ("L", 1)):
        hip = (sx * 0.09, 0, 0.94)
        bm = bmesh.new()
        lathe(bm, [(0.072, 0.94), (0.06, 0.55), (0.05, 0.12)], 8, matrix=Matrix.Translation((sx * 0.09, 0, 0)))
        leg = finish(bm, "Bacak_" + side, "M_Ten" if lykiay else cloth, origin=hip, parent=root)
        if lykiay:
            bm = bmesh.new()
            lathe(bm, [(0.058, 0.52), (0.064, 0.40), (0.056, 0.14)], 8, matrix=Matrix.Translation((sx * 0.09, 0, 0)))
            finish(bm, "Tozluk_" + side, "M_Bronz", origin=hip, parent=leg)
        bm = bmesh.new()
        box(bm, (sx * 0.09, -0.045, 0.04), (0.09, 0.20, 0.08), bevel=0.015)
        finish(bm, "Ayak_" + side, "M_Deri", origin=hip, parent=leg)

    # Kollar (omuzda döner)
    kol_r = None
    for side, sx in (("R", -1), ("L", 1)):
        shoulder = (sx * 0.265, 0, 1.40)
        bm = bmesh.new()
        lathe(bm, [(0.055, 1.43), (0.05, 1.12), (0.042, 0.84)], 8, matrix=Matrix.Translation((sx * 0.265, 0, 0)))
        sphere(bm, (sx * 0.265, -0.01, 0.80), 0.048, u=8, v=6)
        kol = finish(bm, "Kol_" + side, "M_Ten" if lykiay else cloth, origin=shoulder, parent=govde)
        if side == "R":
            kol_r = kol

    # Kılıç: kabza elde, bıçak ileri (-Y)
    grip = Vector((-0.265, -0.02, 0.80))
    M = Matrix.Translation(grip) @ Matrix.Rotation(math.radians(90.0), 4, 'X')
    bm = bmesh.new()
    if lykiay:
        st = [(0.07, 0.022, 0.006), (0.30, 0.030, 0.007), (0.50, 0.034, 0.007), (0.64, 0.022, 0.006), (0.72, 0.0, 0.0)]
        blade(bm, st, M)
        tip_len = 0.72
        mat_blade = "M_Metal"
    else:
        st = [(0.07, 0.026, 0.006), (0.30, 0.036, 0.007), (0.48, 0.042, 0.006), (0.57, 0.0, 0.0)]
        blade(bm, st, M, curve=lambda z: 0.10 * (z / 0.57) ** 2)
        tip_len = 0.57
        mat_blade = "M_Metal_Koyu"
    kilic = finish(bm, "Kilic", mat_blade, origin=tuple(grip), parent=kol_r)

    bm = bmesh.new()
    lathe(bm, [(0.017, -0.06), (0.017, 0.055)], 8, matrix=M)
    box(bm, M @ Vector((0, 0, 0.065)), (0.035, 0.025, 0.12) if True else (0, 0, 0))
    sphere(bm, M @ Vector((0, 0, -0.075)), 0.025, u=8, v=6)
    finish(bm, "Kabza", "M_Bronz" if lykiay else "M_Ahsap", origin=tuple(grip), parent=kilic)

    empty("KilicUcu", tuple(M @ Vector((0, 0, tip_len))), parent=kilic)
    return root


export_model(humanoid("Lykiay", "lykiay"), "Lykiay")
export_model(humanoid("Eskiya", "eskiya"), "Eskiya")

# ================================================================ MİMARİ VE EŞYALAR


def fluted(i, k):
    return 1.0 if i % 2 == 0 else 0.92


def column(name, broken=False):
    new_collection(name)
    root = empty(name)
    bm = bmesh.new()
    box(bm, (0, 0, 0.1), (0.95, 0.95, 0.2), bevel=0.02)
    lathe(bm, [(0.44, 0.2), (0.44, 0.26), (0.38, 0.30)], 24)
    if broken:
        lathe(bm, [(0.37, 0.30), (0.355, 1.6), (0.35, 2.2)], 40, rmul=fluted, zjitter_top=0.28)
    else:
        lathe(bm, [(0.37, 0.30), (0.365, 1.5), (0.31, 3.55)], 40, rmul=fluted)
        lathe(bm, [(0.31, 3.55), (0.36, 3.62), (0.43, 3.72), (0.45, 3.78)], 24)
        box(bm, (0, 0, 3.89), (1.0, 1.0, 0.22), bevel=0.02)
    finish(bm, name + "_Govde", "M_Tas", parent=root)
    return root


export_model(column("Sutun"), "Sutun")
export_model(column("Sutun_Kirik", broken=True), "Sutun_Kirik")

# Yerde yatan sütun parçası
new_collection("Sutun_Parca")
root = empty("Sutun_Parca")
bm = bmesh.new()
lathe(bm, [(0.35, -0.45), (0.35, 0.45)], 40, rmul=fluted,
      matrix=Matrix.Translation((0, 0, 0.35)) @ Matrix.Rotation(math.radians(90), 4, 'Y'))
finish(bm, "Sutun_Parca_Govde", "M_Tas", parent=root)
export_model(root, "Sutun_Parca")

# Kiriş (arşitrav + friz + korniş)
new_collection("Kiris")
root = empty("Kiris")
bm = bmesh.new()
L = 14.6
box(bm, (0, 0, 0.35), (L, 1.05, 0.7), bevel=0.02)
box(bm, (0, 0, 0.95), (L, 1.0, 0.5))
x = -L / 2 + 0.6
while x < L / 2 - 0.3:
    for y in (-0.52, 0.52):
        box(bm, (x, y, 0.95), (0.35, 0.06, 0.45))
    x += 1.2
box(bm, (0, 0, 1.32), (L + 0.4, 1.3, 0.24), bevel=0.03)
finish(bm, "Kiris_Govde", "M_Tas", parent=root)
export_model(root, "Kiris")

# Alınlık (üçgen)
new_collection("Alinlik")
root = empty("Alinlik")
bm = bmesh.new()
W, H, D = 7.5, 1.9, 0.6
f = [bm.verts.new((-W, -D, 0)), bm.verts.new((W, -D, 0)), bm.verts.new((0, -D, H))]
b = [bm.verts.new((-W, D, 0)), bm.verts.new((W, D, 0)), bm.verts.new((0, D, H))]
bm.faces.new(f)
bm.faces.new(b[::-1])
bm.faces.new((f[0], b[0], b[1], f[1]))
bm.faces.new((f[1], b[1], b[2], f[2]))
bm.faces.new((f[2], b[2], b[0], f[0]))
finish(bm, "Alinlik_Govde", "M_Tas", parent=root)
export_model(root, "Alinlik")

# Basamaklar (Unity'de +Z yönüne yükselir)
new_collection("Basamak")
root = empty("Basamak")
bm = bmesh.new()
for k, (y0, y1) in enumerate(((0.0, -3.2), (-0.7, -3.2), (-1.4, -3.2))):
    box(bm, (0, (y0 + y1) / 2, 0.15 + 0.3 * k), (15.0, abs(y1 - y0), 0.3), bevel=0.02)
finish(bm, "Basamak_Govde", "M_Tas", parent=root)
export_model(root, "Basamak")

# Duvar parçası (4 m)
new_collection("Duvar")
root = empty("Duvar")
bm = bmesh.new()
box(bm, (0, 0, 0.15), (4.06, 0.8, 0.3), bevel=0.02)
box(bm, (0, 0, 1.55), (4.0, 0.7, 2.5))
box(bm, (0, 0, 2.9), (4.1, 0.85, 0.2), bevel=0.03)
finish(bm, "Duvar_Govde", "M_Tas", parent=root)
export_model(root, "Duvar")

# Mangal
new_collection("Mangal")
root = empty("Mangal")
bm = bmesh.new()
for k in range(3):
    a = math.radians(90 + 120 * k)
    cylinder_between(bm, (math.cos(a) * 0.32, math.sin(a) * 0.32, 0.0),
                     (math.cos(a) * 0.20, math.sin(a) * 0.20, 0.84), 0.03, 0.025, 6)
lathe(bm, [(0.05, 0.80), (0.20, 0.84), (0.32, 0.95), (0.38, 1.06), (0.36, 1.08),
           (0.30, 1.00), (0.15, 0.93), (0.05, 0.92)], 16)
finish(bm, "Mangal_Govde", "M_Bronz_Koyu", parent=root)
bm = bmesh.new()
lathe(bm, [(0.31, 0.97), (0.22, 1.02), (0.10, 1.05), (0.02, 1.06)], 12, cap_top=False)
finish(bm, "Komur", "M_Ates", parent=root, smooth=True)
empty("AtesNoktasi", (0, 0, 1.08), parent=root)
export_model(root, "Mangal")

# Amfora
new_collection("Amfora")
root = empty("Amfora")
bm = bmesh.new()
lathe(bm, [(0.05, 0.0), (0.07, 0.02), (0.05, 0.07), (0.09, 0.12), (0.17, 0.25), (0.21, 0.40), (0.20, 0.55),
           (0.13, 0.68), (0.075, 0.76), (0.065, 0.90), (0.085, 0.93), (0.08, 0.96), (0.06, 0.96)], 16)
for sx in (-1, 1):
    cylinder_between(bm, (sx * 0.07, 0, 0.88), (sx * 0.17, 0, 0.84), 0.018, 0.018, 6)
    cylinder_between(bm, (sx * 0.17, 0, 0.84), (sx * 0.155, 0, 0.66), 0.018, 0.018, 6)
finish(bm, "Amfora_Govde", "M_Kil", parent=root, smooth=True)
export_model(root, "Amfora")

# Sandık
new_collection("Sandik")
root = empty("Sandik")
bm = bmesh.new()
box(bm, (0, 0, 0.275), (0.8, 0.6, 0.55), bevel=0.02)
for sx in (-1, 1):
    for sy in (-1, 1):
        box(bm, (sx * 0.38, sy * 0.28, 0.285), (0.07, 0.07, 0.57))
finish(bm, "Sandik_Govde", "M_Ahsap", parent=root)
export_model(root, "Sandik")

# Yazıt (dört element sembollü taş)
new_collection("Yazit")
root = empty("Yazit")
bm = bmesh.new()
outline = [(-0.45, 0.25), (0.45, 0.25), (0.45, 1.70)]
for k in range(1, 12):
    a = math.radians(180.0 * k / 12.0)
    outline.append((math.cos(a) * 0.45, 1.70 + math.sin(a) * 0.45))
outline.append((-0.45, 1.70))
front = [bm.verts.new((x, -0.12, z)) for (x, z) in outline]
back = [bm.verts.new((x, 0.12, z)) for (x, z) in outline]
bm.faces.new(front)
bm.faces.new(back[::-1])
n = len(outline)
for i in range(n):
    j = (i + 1) % n
    bm.faces.new((front[i], back[i], back[j], front[j]))
box(bm, (0, 0, 0.125), (1.15, 0.5, 0.25), bevel=0.02)
finish(bm, "Yazit_Govde", "M_Tas", parent=root)
y_sym = -0.124
symbols = (("Ates", -0.2, 1.62, True, False), ("Su", 0.2, 1.62, False, False),
           ("Hava", -0.2, 1.05, True, True), ("Toprak", 0.2, 1.05, False, True))
for (nm, cx, cz, up, bar) in symbols:
    bm = bmesh.new()
    triangle_outline(bm, cx, cz, 0.13, 0.022, y_sym, up=up, bar=bar)
    finish(bm, "Sembol_" + nm, "M_Sembol_" + nm, parent=root, recalc=False)
export_model(root, "Yazit")

# Sancak (kırmızı bayrak, siyah lambda)
new_collection("Sancak")
root = empty("Sancak")
bm = bmesh.new()
cylinder_between(bm, (0, 0, 0), (0, 0, 4.2), 0.045, 0.035, 8)
cylinder_between(bm, (-0.62, -0.06, 3.95), (0.62, -0.06, 3.95), 0.03, 0.03, 6)
finish(bm, "Sancak_Direk", "M_Ahsap", parent=root)
bm = bmesh.new()
sphere(bm, (0, 0, 4.26), 0.07, u=8, v=6)
finish(bm, "Sancak_Tepe", "M_Bronz", parent=root, smooth=True)


def banner(u, v):
    x = (u * 2.0 - 1.0) * 0.55
    top, bottom = 3.92, 1.55 + 0.32 * (1.0 - abs(x) / 0.55)
    z = top + (bottom - top) * v
    y = -0.08 + 0.015 * math.sin(x * 5.0 + z * 1.3)
    return Vector((x, y, z))


bm = bmesh.new()
sheet(bm, banner, 6, 10, 0.01, (0, 1, 0))
finish(bm, "Sancak_Kumas", "M_Kirmizi", parent=root, smooth=True)
bm = bmesh.new()
apex, w = (0.0, 3.35), 0.09
for foot in ((-0.28, 2.25), (0.28, 2.25)):
    dx, dz = foot[0] - apex[0], foot[1] - apex[1]
    ln = math.hypot(dx, dz)
    px, pz = -dz / ln * w * 0.5, dx / ln * w * 0.5
    flat_poly_front(bm, [(apex[0] + px, apex[1] + pz), (foot[0] + px, foot[1] + pz),
                         (foot[0] - px, foot[1] - pz), (apex[0] - px, apex[1] - pz)], -0.103)
finish(bm, "Sancak_Lambda", "M_Siyah", parent=root, recalc=False)
export_model(root, "Sancak")

# Zemin taşları (32 x 32 m, 2 m karolar)
new_collection("Zemin_Tas")
root = empty("Zemin_Tas")
bm = bmesh.new()
for ix in range(16):
    for iz in range(16):
        cx = -15.0 + ix * 2.0
        cy = -15.0 + iz * 2.0
        h = random.uniform(0.0, 0.012)
        verts = box(bm, (cx, cy, -0.075 + h), (1.94, 1.94, 0.15))
        faces = list({fc for v in verts for fc in v.link_faces})
        top = max(faces, key=lambda fc: fc.calc_center_median().z)
        bmesh.ops.inset_region(bm, faces=[top], thickness=0.035, depth=0.012, use_even_offset=True)
finish(bm, "Zemin_Tas_Govde", "M_Tas_Zemin", parent=root)
export_model(root, "Zemin_Tas")

# ================================================================ .blend ve önizleme

# .blend'de modelleri yan yana diz (FBX'ler zaten orijinde dışa aktarıldı)
offsets = {"Lykiay": (0, 0, 0), "Eskiya": (1.2, 0, 0), "Sutun": (3, 2, 0), "Sutun_Kirik": (4.5, 2, 0),
           "Sutun_Parca": (6, 2, 0), "Mangal": (-2, 1, 0), "Amfora": (-3, 0.5, 0), "Sandik": (-4, 1, 0),
           "Yazit": (-1.5, -1.5, 0), "Sancak": (2.5, -1.5, 0), "Duvar": (0, 6, 0), "Basamak": (0, 12, 0),
           "Kiris": (0, 18, 0), "Alinlik": (0, 22, 0), "Zemin_Tas": (0, 0, -0.2)}
for r, nm in EXPORTED:
    r.location = Vector(offsets.get(nm, (0, 0, 0)))

if BLEND_PATH:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(BLEND_PATH))
    print("BLEND:", BLEND_PATH)

if PREVIEW_DIR:
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    world = bpy.data.worlds.new("Dunya")
    SCENE.world = world
    try:
        world.use_nodes = True
    except Exception:
        pass
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.03, 0.035, 0.05, 1)
        bg.inputs[1].default_value = 1.0
    sun = bpy.data.lights.new("Ay", 'SUN')
    sun.energy = 2.5
    sun.color = (0.75, 0.82, 1.0)
    so = bpy.data.objects.new("Ay", sun)
    SCENE.collection.objects.link(so)
    so.rotation_euler = (math.radians(50), 0, math.radians(35))
    fire = bpy.data.lights.new("Ates", 'POINT')
    fire.energy = 250
    fire.color = (1.0, 0.55, 0.25)
    fo = bpy.data.objects.new("Ates", fire)
    SCENE.collection.objects.link(fo)
    fo.location = (-2, 0.5, 1.6)
    cam = bpy.data.cameras.new("Kamera")
    co = bpy.data.objects.new("Kamera", cam)
    SCENE.collection.objects.link(co)
    SCENE.camera = co
    SCENE.render.engine = 'CYCLES'
    SCENE.cycles.device = 'CPU'
    SCENE.cycles.samples = 24
    try:
        SCENE.cycles.use_denoising = False
    except Exception:
        pass
    SCENE.render.resolution_x = 960
    SCENE.render.resolution_y = 640

    def shot(loc, target, lens, path):
        co.location = Vector(loc)
        d = Vector(target) - Vector(loc)
        co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        cam.lens = lens
        SCENE.render.filepath = path
        bpy.ops.render.render(write_still=True)
        print("PNG:", path)

    shot((1.2, -4.2, 1.8), (0.6, 0, 1.0), 50, os.path.join(PREVIEW_DIR, "karakterler.png"))
    shot((-9, -9, 7), (0, 3, 1), 35, os.path.join(PREVIEW_DIR, "esyalar.png"))
