# blender -b <Villager.blend> -P rig.py -- <out_fbx>
# Auto-rig a standing humanoid (A- or T-pose, feet at z=0, facing -Y) with Unity Humanoid bone names.
import bpy, sys, mathutils
from mathutils import Vector as V

out = sys.argv[sys.argv.index("--") + 1]
ob = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
H = max(v.z for v in vs)

def band(z0, z1): return [v for v in vs if z0 * H <= v.z <= z1 * H]

# hands = outermost vertices above the hips; arms point from the shoulder towards them
up = band(0.45, 0.95)
tipL = max(up, key=lambda v: v.x); tipR = min(up, key=lambda v: v.x)
chest = band(0.74, 0.80); cw = max(abs(v.x) for v in chest) if chest else 0.12 * H
sh = 0.82 * H
feetL = [v for v in band(0, 0.06) if v.x > 0] or [V((0.08 * H, 0, 0))]
feetR = [v for v in band(0, 0.06) if v.x < 0] or [V((-0.08 * H, 0, 0))]
fxL = sum(v.x for v in feetL) / len(feetL); fxR = sum(v.x for v in feetR) / len(feetR)
fyMin = min(v.y for v in feetL + feetR)

arm = bpy.data.armatures.new("Armature"); rig = bpy.data.objects.new("Armature", arm)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')

def bone(name, head, tail, parent=None):
    b = arm.edit_bones.new(name); b.head = head; b.tail = tail
    if parent: b.parent = arm.edit_bones[parent]; b.use_connect = (parent and (arm.edit_bones[parent].tail - b.head).length < 1e-4)
    return b

bone("Hips", V((0, 0, 0.52 * H)), V((0, 0, 0.60 * H)))
bone("Spine", V((0, 0, 0.60 * H)), V((0, 0, 0.70 * H)), "Hips")
bone("Chest", V((0, 0, 0.70 * H)), V((0, 0, 0.80 * H)), "Spine")
bone("Neck", V((0, 0, 0.80 * H)), V((0, 0, 0.87 * H)), "Chest")
bone("Head", V((0, 0, 0.87 * H)), V((0, 0, 1.0 * H)), "Neck")
for side, tip, fx in (("Left", tipL, fxL), ("Right", tipR, fxR)):
    s = 1 if side == "Left" else -1
    shoulder = V((s * 0.04 * H, 0, sh)); upper = V((s * max(cw * 0.85, 0.09 * H), 0, sh))
    wrist = upper + (V((tip.x, 0, tip.z)) - upper) * 0.82
    elbow = (upper + wrist) / 2
    bone(side + "Shoulder", shoulder, upper, "Chest")
    bone(side + "UpperArm", upper, elbow, side + "Shoulder")
    bone(side + "LowerArm", elbow, wrist, side + "UpperArm")
    bone(side + "Hand", wrist, V((tip.x, 0, tip.z)), side + "LowerArm")
    hip = V((s * 0.09 * H, 0, 0.50 * H)); knee = V((fx * 0.9 + s * 0.01 * H, -0.01 * H, 0.28 * H)); ankle = V((fx, 0, 0.05 * H))
    bone(side + "UpperLeg", hip, knee, "Hips")
    bone(side + "LowerLeg", knee, ankle, side + "UpperLeg")
    bone(side + "Foot", ankle, V((fx, fyMin * 0.6, 0.01 * H)), side + "LowerLeg")
    bone(side + "Toes", V((fx, fyMin * 0.6, 0.01 * H)), V((fx, fyMin, 0.01 * H)), side + "Foot")
bpy.ops.object.mode_set(mode='OBJECT')

bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
# heat weighting fails silently on non-manifold scans: fall back to envelopes if any vertex got no weight
unweighted = sum(1 for v in ob.data.vertices if not v.groups)
if unweighted > len(ob.data.vertices) * 0.02:
    ob.parent = None
    for g in list(ob.vertex_groups): ob.vertex_groups.remove(g)
    ob.modifiers.clear()
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type='ARMATURE_ENVELOPE')
    print("RIG fallback envelope, unweighted was", unweighted)
print("RIG H", round(H, 3), "tipL", tuple(round(c, 2) for c in tipL), "unweighted", sum(1 for v in ob.data.vertices if not v.groups))

bpy.ops.export_scene.fbx(filepath=out, use_selection=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, bake_anim=False, path_mode='STRIP', mesh_smooth_type='FACE')
