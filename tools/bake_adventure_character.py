"""Bake Adventure Character (Maksim Bugrimov) to Adventure.glb.
Seated bind + Sit/SitCards. Textures from /tmp/adventure-char/tex1024.
Runtime uses ADVENTURE_SCALE (cm→m). Do not Jacob-retarget this rig.
  blender --background --python tools/bake_adventure_character.py
"""
import bpy, math
from pathlib import Path
from mathutils import Euler, Vector

FBX = Path("/tmp/adventure-char/tree/Assets/Adventure_Character/Mesh/Man_Mesh.FBX")
TEX = Path("/tmp/adventure-char/tex1024")
WWW = Path("/agent/repos/red-dead-texas-holdem/Web/CinematicPoker.Web/wwwroot")
OUT = WWW / "models/characters/western/Adventure.glb"
# Preview CI strips models/; keep a twin outside that folder for branch Pages.
OUT_PREVIEW = WWW / "branch-models/characters/western/Adventure.glb"
KEEP = {
    "Man_Head_Mesh", "Man_Eyes_Mesh", "Man_Jaw_Mesh",
    "Man_Body_For_Jacket_Mesh", "Man_Jacket_Mesh", "Man_Pullover_For_Jacket_Mesh",
    "Man_Pants_Mesh", "Man_Shoes_Mesh",
}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(FBX))
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")

for o in list(bpy.data.objects):
    if o.type == "MESH" and o.name not in KEEP:
        bpy.data.objects.remove(o, do_unlink=True)


def load_img(p):
    img = bpy.data.images.load(str(p))
    img.pack()
    return img


def make_pbr(name, albedo, normal, metallic, ao):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = load_img(albedo)
    tex.image.colorspace_settings.name = "sRGB"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if ao.exists():
        aot = nt.nodes.new("ShaderNodeTexImage")
        aot.image = load_img(ao)
        aot.image.colorspace_settings.name = "Non-Color"
        mix = nt.nodes.new("ShaderNodeMixRGB")
        mix.blend_type = "MULTIPLY"
        mix.inputs["Fac"].default_value = 1
        nt.links.new(tex.outputs["Color"], mix.inputs["Color1"])
        nt.links.new(aot.outputs["Color"], mix.inputs["Color2"])
        nt.links.new(mix.outputs["Color"], bsdf.inputs["Base Color"])
    if normal.exists():
        nt_img = nt.nodes.new("ShaderNodeTexImage")
        nt_img.image = load_img(normal)
        nt_img.image.colorspace_settings.name = "Non-Color"
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(nt_img.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    if metallic.exists():
        mt = nt.nodes.new("ShaderNodeTexImage")
        mt.image = load_img(metallic)
        mt.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mt.outputs["Color"], bsdf.inputs["Metallic"])
        bsdf.inputs["Roughness"].default_value = 0.65
    else:
        bsdf.inputs["Metallic"].default_value = 0.0
        bsdf.inputs["Roughness"].default_value = 0.72
    mat.use_backface_culling = True
    return mat


body = make_pbr("Body", TEX / "Man_Body_Albedo.jpg", TEX / "Man_Body_Normals.png", TEX / "Man_Body_Metallic.jpg", TEX / "Man_Body_Ao.jpg")
up = make_pbr("ClothUp", TEX / "Man_Cloth_Up_Albedo_01.jpg", TEX / "Man_Cloth_Up_Normals.png", TEX / "Man_Cloth_Up_Metallic.jpg", TEX / "Man_Cloth_Up_Ao.jpg")
down = make_pbr("ClothDown", TEX / "Man_Cloth_Down_Albedo_01.jpg", TEX / "Man_Cloth_Down_Normals.png", TEX / "Man_Cloth_Down_Metallic.jpg", TEX / "Man_Cloth_Down_Ao.jpg")
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    mat = up if any(k in o.name for k in ("Jacket", "Pullover")) else down if any(k in o.name for k in ("Pants", "Shoes")) else body
    if not o.material_slots:
        o.data.materials.append(mat)
    else:
        for i in range(len(o.material_slots)):
            o.material_slots[i].material = mat

bpy.context.view_layer.update()
max_z = 0.0
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    if o.parent is None:
        o.parent = arm
    for c in o.bound_box:
        max_z = max(max_z, (o.matrix_world @ Vector(c)).z)
s = 1.80 / max_z
print("scale factor", s, "from height", max_z)
arm.scale = (s, s, s)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

bpy.ops.object.mode_set(mode="POSE")
pb = arm.pose.bones


def rot(name, xyz_deg):
    b = pb.get(name)
    if not b:
        return
    b.rotation_mode = "XYZ"
    b.rotation_euler = Euler(tuple(math.radians(v) for v in xyz_deg), "XYZ")


rot("thigh_l", (-78, 0, 8))
rot("thigh_r", (-78, 0, -8))
rot("calf_l", (85, 0, 0))
rot("calf_r", (85, 0, 0))
rot("foot_l", (-10, 0, 0))
rot("foot_r", (-10, 0, 0))
rot("spine_01", (12, 0, 0))
rot("spine_02", (8, 0, 0))
rot("spine_03", (6, 0, 0))
rot("clavicle_l", (0, 0, -8))
rot("clavicle_r", (0, 0, 8))
rot("upperarm_l", (15, -25, -40))
rot("upperarm_r", (15, 25, 40))
rot("lowerarm_l", (35, 0, 0))
rot("lowerarm_r", (35, 0, 0))
rot("hand_l", (0, 0, -10))
rot("hand_r", (0, 0, 10))
rot("neck_01", (-8, 0, 0))
rot("head", (-4, 0, 0))
if pb.get("pelvis"):
    pb["pelvis"].location.z -= 0.05

bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")

arm.name = "root"
arm.data.name = "root"
for o in bpy.data.objects:
    if o.type == "MESH":
        o.data.name = o.name

bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")
action = bpy.data.actions.new(name="Sit")
arm.animation_data_create()
arm.animation_data.action = action
bpy.context.scene.frame_set(1)
for b in arm.pose.bones:
    b.keyframe_insert(data_path="rotation_euler", frame=1)
    b.keyframe_insert(data_path="location", frame=1)
bpy.context.scene.frame_set(48)
for b in arm.pose.bones:
    b.keyframe_insert(data_path="rotation_euler", frame=48)
    b.keyframe_insert(data_path="location", frame=48)
sit_cards = action.copy()
sit_cards.name = "SitCards"
bpy.ops.object.mode_set(mode="OBJECT")

bpy.ops.export_scene.gltf(
    filepath=str(OUT), export_format="GLB", export_apply=True,
    export_texcoords=True, export_normals=True, export_materials="EXPORT",
    export_colors=False, export_animations=True, export_skins=True,
    export_morph=False, export_yup=True, export_anim_single_armature=True,
)
OUT_PREVIEW.parent.mkdir(parents=True, exist_ok=True)
OUT_PREVIEW.write_bytes(OUT.read_bytes())
print("wrote", OUT, OUT.stat().st_size)
print("wrote", OUT_PREVIEW, OUT_PREVIEW.stat().st_size)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(OUT))
max_z = 0
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    for c in o.bound_box:
        max_z = max(max_z, (o.matrix_world @ Vector(c)).z)
print("exported height", max_z)
print("actions", [a.name for a in bpy.data.actions])
