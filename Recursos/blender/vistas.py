"""Renderiza vistas de control de un .glb: blender -b -P vistas.py -- modelo.glb salida.png"""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
bpy.ops.import_scene.gltf(filepath=a[0])
objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
c = sum(pts, Vector()) / len(pts); r = max((p - c).length for p in pts)
scn = bpy.context.scene
scn.render.engine = "BLENDER_WORKBENCH"; scn.display.shading.light = "STUDIO"
scn.display.shading.color_type = "MATERIAL"; scn.display.shading.show_shadows = True
scn.render.resolution_x, scn.render.resolution_y = 1200, 400
scn.world = bpy.data.worlds.new("W"); scn.world.color = (0.85, 0.88, 0.9)
bpy.ops.object.camera_add(); cam = bpy.context.object; scn.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = r * 2.3
import os
base, ext = os.path.splitext(a[1])
for nombre, d in (("frente", (0, -1, 0.25)), ("lado", (1, 0, 0.15)), ("tres4", (0.8, -0.8, 0.6)), ("arriba", (0, 0.0001, 1))):
    v = Vector(d).normalized()
    cam.location = c + v * r * 4
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    scn.render.resolution_x, scn.render.resolution_y = 500, 500
    scn.render.filepath = f"{base}_{nombre}{ext}"
    bpy.ops.render.render(write_still=True)
