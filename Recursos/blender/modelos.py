"""Genera los tres modelos del Micromuseo del Ajolote.

Uso:  blender -b -P modelos.py -- <carpeta_salida>
Exporta cada objeto como .glb (web) y .fbx (Unity) y un render de vista previa.
Unidades en metros; el frente de cada modelo mira hacia -Y de Blender (+Z en glTF).
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/tmp/modelos"
os.makedirs(OUT, exist_ok=True)


# ---------------------------------------------------------------- utilidades
def limpiar():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for col in (bpy.data.meshes, bpy.data.materials, bpy.data.metaballs, bpy.data.curves):
        for b in list(col):
            col.remove(b)


def material(nombre, color, rough=0.55, metal=0.0, emision=None):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.use_nodes = True
    p = m.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if emision:
        p.inputs["Emission Color"].default_value = (*emision, 1)
        p.inputs["Emission Strength"].default_value = 0.6
    m.diffuse_color = (*color, 1)
    return m


def hex2rgb(h):
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    # a lineal, que es lo que espera Principled BSDF
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb)


def asignar(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def suavizar(obj):
    for p in obj.data.polygons:
        p.use_smooth = True


def esfera(nombre, loc, escala, mat, seg=16, anillos=10):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=anillos, location=loc)
    o = bpy.context.object
    o.name = nombre
    o.scale = escala
    asignar(o, mat)
    suavizar(o)
    return o


def cilindro_entre(nombre, a, b, r, mat, verts=8, r2=None):
    """Cilindro (o cono si r2) que une los puntos a y b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=d.length)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=d.length)
    o = bpy.context.object
    o.name = nombre
    o.location = (a + b) / 2
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    asignar(o, mat)
    suavizar(o)
    return o


def unir(objs, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = nombre
    o.data.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o


def lamina(nombre, contorno_yz, grosor, mat):
    """Lámina delgada en el plano YZ a partir de un contorno, con bordes redondeados."""
    bm = bmesh.new()
    vs = [bm.verts.new((0, y, z)) for y, z in contorno_yz]
    bm.faces.new(vs)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(o)
    asignar(o, mat)
    sol = o.modifiers.new("Grosor", "SOLIDIFY")
    sol.thickness = grosor
    sol.offset = 0
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=sol.name)
    suavizar(o)
    return o


def base_en_cero(o):
    """Coloca el origen al centro de la base del objeto (para apoyarlo en pedestales)."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    minz = min(p.z for p in pts)
    cx = (min(p.x for p in pts) + max(p.x for p in pts)) / 2
    cy = (min(p.y for p in pts) + max(p.y for p in pts)) / 2
    o.data.transform(Matrix.Translation((-cx, -cy, -minz)))
    o.location = (0, 0, 0)


def exportar(o, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.gltf(
        filepath=os.path.join(OUT, nombre + ".glb"),
        export_format="GLB", use_selection=True, export_apply=True,
        export_yup=True,
    )
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, nombre + ".fbx"),
        use_selection=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", path_mode="COPY", embed_textures=False,
    )
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    print(f"[modelos] {nombre}: {len(o.data.vertices)} vértices, {tris} triángulos")


def vista_previa(o, nombre):
    scn = bpy.context.scene
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    scn.camera = cam
    bpy.ops.object.light_add(type="SUN", location=(2, -3, 4))
    bpy.context.object.data.energy = 3.5
    bpy.context.object.rotation_euler = (math.radians(50), 0, math.radians(30))
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    centro = sum(pts, Vector()) / len(pts)
    radio = max((p - centro).length for p in pts)
    cam.location = centro + Vector((radio * 1.6, -radio * 2.6, radio * 1.3))
    cam.rotation_euler = (centro - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.render.engine = "BLENDER_WORKBENCH"
    scn.display.shading.light = "STUDIO"
    scn.display.shading.color_type = "MATERIAL"
    scn.display.shading.show_shadows = True
    scn.render.resolution_x = scn.render.resolution_y = 640
    scn.render.film_transparent = False
    scn.world = scn.world or bpy.data.worlds.new("Mundo")
    scn.world.color = (0.9, 0.93, 0.95)
    scn.render.filepath = os.path.join(OUT, "preview_" + nombre + ".png")
    bpy.ops.render.render(write_still=True)


# ------------------------------------------------------------------ ajolote
def ajolote():
    limpiar()
    piel = material("Piel", hex2rgb("#F6B3C2"), rough=0.45)
    branq = material("Branquias", hex2rgb("#E2486A"), rough=0.5)
    ojo = material("Ojo", hex2rgb("#141414"), rough=0.15)
    vientre = material("Vientre", hex2rgb("#FBD3DC"), rough=0.5)

    # Cuerpo, cabeza y cola: un solo tubo con secciones elípticas a lo largo de Y
    # (y, medio ancho, medio alto, altura del centro); cabeza en -Y, cola en +Y
    perfil = [(-0.268, 0.012, 0.01, 0.092), (-0.255, 0.06, 0.038, 0.095), (-0.225, 0.093, 0.052, 0.1),
              (-0.185, 0.108, 0.058, 0.1), (-0.14, 0.1, 0.056, 0.1), (-0.105, 0.076, 0.053, 0.096),
              (-0.05, 0.08, 0.057, 0.091), (0.03, 0.085, 0.06, 0.088), (0.1, 0.075, 0.056, 0.085),
              (0.16, 0.055, 0.05, 0.083), (0.22, 0.034, 0.045, 0.082), (0.3, 0.021, 0.037, 0.082),
              (0.38, 0.012, 0.027, 0.082), (0.44, 0.006, 0.015, 0.082), (0.47, 0.002, 0.004, 0.082)]
    bm = bmesh.new()
    nseg = 16
    anillos = []
    for y, w, h, zc in perfil:
        anillo = []
        for k in range(nseg):
            a = 2 * math.pi * k / nseg
            z = math.sin(a) * h
            if z < 0:
                z *= 0.8  # vientre un poco más plano
            anillo.append(bm.verts.new((math.cos(a) * w, y, zc + z)))
        anillos.append(anillo)
    for a, b in zip(anillos, anillos[1:]):
        for k in range(nseg):
            bm.faces.new((a[k], b[k], b[(k + 1) % nseg], a[(k + 1) % nseg]))
    bm.faces.new(list(reversed(anillos[0])))
    bm.faces.new(anillos[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("Cuerpo")
    bm.to_mesh(me)
    bm.free()
    obj_mb = bpy.data.objects.new("Cuerpo", me)
    bpy.context.collection.objects.link(obj_mb)
    asignar(obj_mb, piel)
    sub = obj_mb.modifiers.new("Suave", "SUBSURF")
    sub.levels = sub.render_levels = 1
    bpy.context.view_layer.objects.active = obj_mb
    bpy.ops.object.modifier_apply(modifier=sub.name)
    suavizar(obj_mb)

    partes = [obj_mb]

    # Aleta continua: del lomo a la punta de la cola y de regreso por abajo
    contorno = [(0.0, 0.15), (0.1, 0.162), (0.2, 0.16), (0.3, 0.15), (0.38, 0.136), (0.44, 0.115),
                (0.49, 0.085), (0.46, 0.058), (0.4, 0.038), (0.32, 0.028), (0.24, 0.034), (0.2, 0.06),
                (0.1, 0.1), (0.0, 0.12)]
    partes.append(lamina("Aleta", contorno, 0.007, piel))

    # Ojos pequeños, arriba y a los lados de la cabeza
    for s in (-1, 1):
        partes.append(esfera(f"Ojo{s}", (s * 0.088, -0.2, 0.128), (0.013,) * 3, ojo, seg=12, anillos=8))

    # Sonrisa: arco delgado en el frente de la cabeza
    bpy.ops.mesh.primitive_torus_add(major_radius=0.045, minor_radius=0.0045,
                                     major_segments=24, minor_segments=6,
                                     location=(0, -0.252, 0.088))
    sonrisa = bpy.context.object
    sonrisa.rotation_euler = (math.radians(80), 0, 0)
    sonrisa.scale = (1.15, 0.55, 1)
    asignar(sonrisa, branq)
    bm = bmesh.new()
    bm.from_mesh(sonrisa.data)
    # nos quedamos solo con la mitad inferior del toro (la curva de la boca)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y > -0.01], context="VERTS")
    bm.to_mesh(sonrisa.data)
    bm.free()
    partes.append(sonrisa)

    # Branquias externas: tres ramas curvas por lado, con filamentos hacia atrás
    for s in (-1, 1):
        for k, (sube, abre, largo) in enumerate([(0.9, 0.5, 0.14), (0.35, 0.85, 0.15), (-0.15, 0.9, 0.13)]):
            raiz = Vector((s * 0.092, -0.125, 0.122 - k * 0.018))
            d1 = Vector((s * abre, 0.25, sube)).normalized()
            medio = raiz + d1 * largo * 0.5
            d2 = (d1 + Vector((0, 0.55, 0))).normalized()
            punta = medio + d2 * largo * 0.5
            partes.append(cilindro_entre(f"RamaA{s}{k}", raiz, medio, 0.012, branq, verts=8, r2=0.0095))
            partes.append(cilindro_entre(f"RamaB{s}{k}", medio, punta, 0.0085, branq, verts=8, r2=0.005))
            partes.append(esfera(f"Codo{s}{k}", medio, (0.0088,) * 3, branq, seg=8, anillos=6))
            for j in range(8):
                t = 0.15 + j * 0.11
                p = raiz.lerp(medio, t * 2) if t < 0.5 else medio.lerp(punta, (t - 0.5) * 2)
                eje = d1 if t < 0.5 else d2
                for lado in (-1, 1):
                    lateral = eje.cross(Vector((0, 1, 0))).normalized() * lado
                    q = p + (lateral * 0.7 + Vector((0, 0.8, 0))).normalized() * (0.022 - j * 0.0012)
                    partes.append(cilindro_entre(f"Fil{s}{k}{j}{lado}", p, q, 0.0042, branq, verts=5, r2=0.002))

    # Patas con dedos: las delanteras apuntan al frente, las traseras atrás
    for s in (-1, 1):
        for y, avance, nombre in ((-0.075, -1, "Del"), (0.12, 1, "Tra")):
            hombro = Vector((s * 0.068, y, 0.058))
            codo = Vector((s * 0.118, y + avance * 0.012, 0.03))
            pie = Vector((s * 0.135, y + avance * 0.03, 0.006))
            partes.append(cilindro_entre(f"Pata{nombre}{s}a", hombro, codo, 0.017, piel, verts=8, r2=0.013))
            partes.append(cilindro_entre(f"Pata{nombre}{s}b", codo, pie, 0.013, piel, verts=8, r2=0.01))
            partes.append(esfera(f"Rod{nombre}{s}", codo, (0.0135,) * 3, piel, seg=8, anillos=6))
            for d in range(4):
                ang = math.radians(-50 + d * 33)
                dedo = pie + Vector((s * math.sin(ang) * 0.028 + s * 0.006, avance * math.cos(ang) * 0.028, -0.002))
                partes.append(cilindro_entre(f"Dedo{nombre}{s}{d}", pie, dedo, 0.0055, piel, verts=6, r2=0.0038))

    o = unir(partes, "Ajolote")
    s = 1.3  # escala de museo: unos 70 cm de largo, se aprecia desde lejos
    o.scale = (s, s, s)
    bpy.ops.object.transform_apply(scale=True)
    base_en_cero(o)
    return o


# ----------------------------------------------------- ADN (regeneración)
def adn():
    limpiar()
    hebra_a = material("HebraA", hex2rgb("#F6B3C2"), rough=0.35)
    hebra_b = material("HebraB", hex2rgb("#3FC1C9"), rough=0.35)
    peld = [material("BaseA", hex2rgb("#FFD166"), 0.5), material("BaseT", hex2rgb("#EF476F"), 0.5),
            material("BaseG", hex2rgb("#06D6A0"), 0.5), material("BaseC", hex2rgb("#7B6CF6"), 0.5)]
    pie = material("Peana", hex2rgb("#2B2D42"), rough=0.6)

    partes = []
    n, alto, radio, vueltas = 22, 0.62, 0.11, 2.0
    prev = [None, None]
    for i in range(n):
        t = i / (n - 1)
        z = 0.06 + t * alto
        ang = t * vueltas * 2 * math.pi
        pa = Vector((math.cos(ang) * radio, math.sin(ang) * radio, z))
        pb = Vector((math.cos(ang + math.pi) * radio, math.sin(ang + math.pi) * radio, z))
        partes.append(esfera(f"NA{i}", pa, (0.022,) * 3, hebra_a, seg=10, anillos=6))
        partes.append(esfera(f"NB{i}", pb, (0.022,) * 3, hebra_b, seg=10, anillos=6))
        if prev[0] is not None:
            partes.append(cilindro_entre(f"EA{i}", prev[0], pa, 0.011, hebra_a, verts=6))
            partes.append(cilindro_entre(f"EB{i}", prev[1], pb, 0.011, hebra_b, verts=6))
        prev = [pa, pb]
        # peldaño en dos mitades de distinto color (par de bases)
        par = i % 4
        medio = (pa + pb) / 2
        partes.append(cilindro_entre(f"PA{i}", pa, medio, 0.008, peld[par], verts=6))
        partes.append(cilindro_entre(f"PB{i}", medio, pb, 0.008, peld[(par + 1) % 4 if par % 2 == 0 else par - 1], verts=6))
    # peana circular
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.17, depth=0.04, location=(0, 0, 0.02))
    base = bpy.context.object
    asignar(base, pie)
    partes.append(base)
    partes.append(cilindro_entre("Eje", (0, 0, 0.04), (0, 0, 0.06 + alto), 0.006, pie, verts=6))
    o = unir(partes, "ADN")
    base_en_cero(o)
    return o


# -------------------------------------------- trajinera (Xochimilco)
def trajinera():
    limpiar()
    madera = material("Madera", hex2rgb("#8D5A3B"), rough=0.8)
    casco_c = material("Casco", hex2rgb("#1F7A8C"), rough=0.6)
    franja = material("Franja", hex2rgb("#F2C14E"), rough=0.6)
    techo = material("Techo", hex2rgb("#C0392B"), rough=0.7)
    colores = [material(n, hex2rgb(h), 0.5) for n, h in
               (("Rosa", "#E84A8A"), ("Amarillo", "#F9C80E"), ("Verde", "#2EB872"),
                ("Azul", "#2E86DE"), ("Naranja", "#F86624"), ("Morado", "#8E44AD"))]
    agua = material("Agua", hex2rgb("#2A9D8F"), rough=0.15)
    hoja = material("Hoja", hex2rgb("#3A7D44"), rough=0.6)
    flor = material("FlorLirio", hex2rgb("#C77DFF"), rough=0.5)

    L, A = 0.62, 0.2  # largo (Y) y ancho (X) del casco
    partes = []

    # Casco: secciones transversales a lo largo de Y, extremos más angostos y levantados
    bm = bmesh.new()
    secciones = []
    n = 16
    for i in range(n + 1):
        t = -1 + 2 * i / n
        y = t * L / 2
        w = A / 2 * (1 - 0.5 * t ** 8)
        arriba = 0.075 + 0.03 * t ** 4
        abajo = 0.02 * t ** 4
        perfil = [(-w, arriba), (-w * 0.95, abajo + 0.02), (-w * 0.78, abajo), (w * 0.78, abajo),
                  (w * 0.95, abajo + 0.02), (w, arriba)]
        secciones.append([bm.verts.new((x, y, z)) for x, z in perfil])
    for a, b in zip(secciones, secciones[1:]):
        for j in range(6):
            bm.faces.new((a[j], a[(j + 1) % 6], b[(j + 1) % 6], b[j]))
    bm.faces.new(list(reversed(secciones[0])))
    bm.faces.new(secciones[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("Casco")
    bm.to_mesh(me)
    bm.free()
    casco = bpy.data.objects.new("Casco", me)
    bpy.context.collection.objects.link(casco)
    asignar(casco, casco_c)
    partes.append(casco)

    # franja amarilla a lo largo del borde
    for s in (-1, 1):
        bpy.ops.mesh.primitive_cube_add(location=(s * (A / 2 + 0.002), 0, 0.062))
        f = bpy.context.object
        f.scale = (0.004, L * 0.36, 0.01)
        asignar(f, franja)
        partes.append(f)

    # piso y bancas
    bpy.ops.mesh.primitive_cube_add(location=(0, 0, 0.078))
    piso = bpy.context.object
    piso.scale = (A * 0.42, L * 0.4, 0.004)
    asignar(piso, madera)
    partes.append(piso)
    for y in (-0.12, 0.12):
        bpy.ops.mesh.primitive_cube_add(location=(0, y, 0.095))
        b = bpy.context.object
        b.scale = (A * 0.4, 0.03, 0.006)
        asignar(b, madera)
        partes.append(b)

    # postes y techo
    alto_techo = 0.27
    for sx in (-1, 1):
        for sy in (-1, 1):
            partes.append(cilindro_entre(f"Poste{sx}{sy}", (sx * 0.08, sy * 0.2, 0.078),
                                         (sx * 0.08, sy * 0.2, alto_techo), 0.006, madera, verts=6))
    bpy.ops.mesh.primitive_cube_add(location=(0, 0, alto_techo + 0.006))
    t = bpy.context.object
    t.scale = (0.11, 0.24, 0.006)
    asignar(t, techo)
    partes.append(t)

    # Arco frontal colorido (donde va el nombre de la trajinera, aquí sin texto)
    seg = 12
    for i in range(seg):
        a0 = math.pi * i / seg
        a1 = math.pi * (i + 1) / seg
        r = 0.115
        p0 = Vector((math.cos(a0) * r, -0.21, alto_techo + 0.01 + math.sin(a0) * r * 0.75))
        p1 = Vector((math.cos(a1) * r, -0.21, alto_techo + 0.01 + math.sin(a1) * r * 0.75))
        partes.append(cilindro_entre(f"Arco{i}", p0, p1, 0.016, colores[i % len(colores)], verts=8))
        # flores en el arco
        partes.append(esfera(f"Flor{i}", (p0 + p1) / 2 + Vector((0, -0.016, 0)),
                             (0.013,) * 3, colores[(i + 3) % len(colores)], seg=8, anillos=6))
    # tablero del arco
    bpy.ops.mesh.primitive_cube_add(location=(0, -0.21, alto_techo + 0.045))
    tab = bpy.context.object
    tab.scale = (0.085, 0.004, 0.03)
    asignar(tab, franja)
    partes.append(tab)

    # Espejo de agua con lirios bajo la trajinera
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.42, depth=0.012, location=(0, 0, 0.006))
    a = bpy.context.object
    a.scale = (0.85, 1.0, 1)
    asignar(a, agua)
    partes.append(a)
    for i, (x, y) in enumerate([(-0.24, -0.25), (0.26, 0.2), (0.22, -0.3), (-0.27, 0.27)]):
        bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.045, depth=0.004, location=(x, y, 0.014))
        h = bpy.context.object
        asignar(h, hoja)
        partes.append(h)
        partes.append(esfera(f"Lirio{i}", (x, y, 0.025), (0.018, 0.018, 0.012), flor, seg=8, anillos=6))

    o = unir(partes, "Trajinera")
    s = 1.15
    o.scale = (s, s, s)
    bpy.ops.object.transform_apply(scale=True)
    base_en_cero(o)
    return o


for fn, nombre in ((ajolote, "ajolote"), (adn, "adn"), (trajinera, "trajinera")):
    obj = fn()
    exportar(obj, nombre)
    vista_previa(obj, nombre)
print("[modelos] listo:", OUT)
