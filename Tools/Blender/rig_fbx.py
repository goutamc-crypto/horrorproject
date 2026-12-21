# blender -b --factory-startup -P rig_fbx.py -- <in_fbx> <out_fbx> <rig.py> <height_m>   (used for the Silent One: 2.4 m)
# Import a static humanoid FBX, normalise it for rig.py (2.4 m tall, feet at z=0, centred, facing -Y), then run rig.py.
import bpy, sys
from mathutils import Vector as V, Matrix

src, out, rigpy, target_h = sys.argv[sys.argv.index("--") + 1:][:4]
target_h = float(target_h)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in bpy.context.scene.objects: o.select_set(o in meshes)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1: bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active
for o in list(bpy.context.scene.objects):
    if o is not ob: bpy.data.objects.remove(o, do_unlink=True)
ob.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

def verts(): return [ob.matrix_world @ v.co for v in ob.data.vertices]
vs = verts()
zmin = min(v.z for v in vs); zmax = max(v.z for v in vs)
print("SRC height", round(zmax - zmin, 3), "x", round(min(v.x for v in vs), 3), round(max(v.x for v in vs), 3),
      "y", round(min(v.y for v in vs), 3), round(max(v.y for v in vs), 3))
s = target_h / (zmax - zmin)
cx = sum(v.x for v in vs) / len(vs); cy = sum(v.y for v in vs) / len(vs)
ob.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation(V((-cx, -cy, -zmin))))

# facing: toes stick out in front of the shins, so the feet band's y-centroid sits forward of the shin band's
vs = verts(); H = max(v.z for v in vs)
feet = [v for v in vs if v.z < 0.05 * H]; shin = [v for v in vs if 0.15 * H < v.z < 0.25 * H]
fwd = sum(v.y for v in feet) / len(feet) - sum(v.y for v in shin) / len(shin)
print("FACING offset feet-shin y", round(fwd, 3))
if fwd > 0:  # faces +Y: turn to -Y as rig.py expects
    ob.data.transform(Matrix.Rotation(3.14159265, 4, 'Z'))
    print("ROTATED 180 to face -Y")
vs = verts()
print("NORM height", round(max(v.z for v in vs), 3), "width", round(max(v.x for v in vs) - min(v.x for v in vs), 3))
for m in ob.data.materials: print("MAT", m.name if m else None)

sys.argv = [sys.argv[0], "--", out]
exec(compile(open(rigpy).read(), rigpy, 'exec'))
