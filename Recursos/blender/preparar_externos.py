"""Prepara los modelos de Sketchfab (CC-BY 4.0) para VR móvil.

Uso:  blender -b -P preparar_externos.py -- <entrada.glb> <salida.glb> <tipo>
  tipo = ajolote : quita la peana redonda del modelo y reduce texturas a 512 px
  tipo = adn     : reduce la geometría (~400 mil → ~35 mil triángulos)
En ambos casos el modelo queda de 1 m en su dimensión mayor, centrado y apoyado en y = 0.
"""
import bpy, sys
from mathutils import Vector, Matrix

ent, sal, tipo = sys.argv[sys.argv.index("--") + 1:][:3]
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete()
bpy.ops.import_scene.gltf(filepath=ent)
mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]

if tipo == "ajolote":
    # La peana es la malla más baja y ancha (Object_12)
    peana = min(mallas, key=lambda o: min((o.matrix_world @ Vector(c)).z for c in o.bound_box))
    print("[externos] quito peana:", peana.name)
    bpy.data.objects.remove(peana)
    mallas.remove(peana)
    for img in bpy.data.images:
        if img.size[0] > 512:
            img.scale(512, 512)
            img.pack()  # se exporta la versión reducida

if tipo == "adn":
    for o in mallas:
        bpy.context.view_layer.objects.active = o
        d = o.modifiers.new("Reducir", "DECIMATE")
        d.ratio = 0.085
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.ops.object.modifier_apply(modifier=d.name)

# Normalizar: 1 m en la dimensión mayor, centrado en X/Y y apoyado en z = 0 (Blender)
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in mallas for c in o.bound_box]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
escala = 1.0 / max(mx - mn)
centro = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
raiz = bpy.data.objects.new("Raiz", None)
bpy.context.collection.objects.link(raiz)
# reparentar todo lo de primer nivel a una raíz que aplica la normalización
for o in list(bpy.context.scene.objects):
    if o is not raiz and o.parent is None:
        o.parent = raiz
raiz.matrix_world = Matrix.Scale(escala, 4) @ Matrix.Translation(-centro)
bpy.context.view_layer.update()

tris = sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons)
print(f"[externos] {tipo}: {tris} triángulos, tamaño original {tuple(round(v, 2) for v in (mx - mn))}, escala {escala:.4f}")
bpy.ops.export_scene.gltf(filepath=sal, export_format="GLB", export_yup=True, export_apply=True,
                          export_image_format="AUTO")
