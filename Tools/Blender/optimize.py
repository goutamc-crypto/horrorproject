# blender -b -P optimize.py -- <src_dir> <out_dir> <name> <target_tris> <tex_size> <target_height_m or 0>
import bpy, sys, os, glob
import numpy as np

src, out, name, target, tex, height = sys.argv[sys.argv.index("--") + 1:]
target, tex, height = int(target), int(tex), float(height)
os.makedirs(out, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath=glob.glob(os.path.join(src, "*.obj"))[0])
objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bpy.context.view_layer.objects.active = objs[0]
for o in objs: o.select_set(True)
if len(objs) > 1: bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active
ob.name = name

tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
# merge duplicate verts first: generated meshes are often split per triangle, which ruins decimation
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=0.0001); bpy.ops.object.mode_set(mode='OBJECT')
mod = ob.modifiers.new("dec", 'DECIMATE'); mod.ratio = min(1.0, target / tris); mod.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier="dec")
bpy.ops.object.shade_smooth()

# origin at bottom centre, optional real-world height
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
import mathutils
bb = [ob.matrix_world @ mathutils.Vector(c) for c in ob.bound_box]
mn = mathutils.Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
mx = mathutils.Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
size = mx - mn
s = height / size.z if height > 0 else 1.0
ob.data.transform(mathutils.Matrix.Translation(-mathutils.Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))))
ob.scale = (s, s, s); bpy.ops.object.transform_apply(scale=True)
after = sum(len(p.vertices) - 2 for p in ob.data.polygons)

def load(suffix):
    f = glob.glob(os.path.join(src, "texture_pbr_*" + suffix + ".png"))
    if not f: return None
    im = bpy.data.images.load(f[0]); im.scale(tex, tex); return im

def save(px, fname):
    im = bpy.data.images.new(fname, tex, tex, alpha=True); im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.join(out, fname); im.file_format = 'PNG'; im.save()

base = load(""); nrm = load("_normal"); met = load("_metallic"); rough = load("_roughness")
for im, fname in ((base, name + "_Albedo.png"), (nrm, name + "_Normal.png")):
    if im: im.filepath_raw = os.path.join(out, fname); im.file_format = 'PNG'; im.save()
if met and rough:  # URP Lit: metallic in R, smoothness in A
    m = np.empty(tex * tex * 4, np.float32); met.pixels.foreach_get(m)
    r = np.empty(tex * tex * 4, np.float32); rough.pixels.foreach_get(r)
    m = m.reshape(-1, 4); r = r.reshape(-1, 4)
    o = np.zeros_like(m); o[:, 0] = m[:, 0]; o[:, 1] = m[:, 0]; o[:, 2] = m[:, 0]; o[:, 3] = 1.0 - r[:, 0]
    save(o, name + "_MetallicSmooth.png")

bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + ".blend"))
print("RESULT", name, "tris", tris, "->", after, "size(m) x,y,z", tuple(round(v * s, 3) for v in size))
