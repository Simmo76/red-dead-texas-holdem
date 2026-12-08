"""Retarget Yeehaw_Alternating_Recoil.fbx onto the seated poker rigs.

The take is rotation-only on a Unity-style humanoid (Hips / Spine / Chest /
UpperChest / arms). Hips and legs stay on each character's authored sit so
they remain in the chair. Spine, neck, clavicles and arms follow the source
bone aims in a shared shoulder frame. Head and hands take the source
orientation in that same frame, because those bones have no child to aim at.

Writes a clip named Yeehaw into mighty-cat.glb (every western body) and into
each street fighter GLB (they keep their own copy of the catalogue).

  YEEHAW_FBX   source FBX (required)
  YEEHAW_ONLY  jacob | fighter1 | fighter2 | female1 | female2
  YEEHAW_PREVIEW  directory for a few posed stills (jacob / the one target)
"""
import math
import os
import struct
import sys
import zlib

import bpy
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
WEB = os.path.join(ROOT, "Web/CinematicPoker.Web/wwwroot/models/characters")
FBX = os.environ.get("YEEHAW_FBX", "")
CLIP = "Yeehaw"
PREVIEW = os.environ.get("YEEHAW_PREVIEW", "")
ONLY = os.environ.get("YEEHAW_ONLY", "").strip()

# Destination bone -> (source bone, source child) for the aim chain.
AIM = [
    ("spine_01", "Spine", "Chest"),
    ("spine_02", "Chest", "UpperChest"),
    ("spine_03", "UpperChest", "Neck"),
    ("neck_01", "Neck", "Head"),
    ("clavicle_l", "LeftShoulder", "LeftUpperArm"),
    ("upperarm_l", "LeftUpperArm", "LeftLowerArm"),
    ("lowerarm_l", "LeftLowerArm", "LeftHand"),
    ("clavicle_r", "RightShoulder", "RightUpperArm"),
    ("upperarm_r", "RightUpperArm", "RightLowerArm"),
    ("lowerarm_r", "RightLowerArm", "RightHand"),
]
# Leaf bones: copy orientation (no child to aim through).
ORIENT = [
    ("head", "Head"),
    ("hand_l", "LeftHand"),
    ("hand_r", "RightHand"),
]

TARGETS = [
    ("jacob", os.path.join(WEB, "western/Jacob.glb"),
     [os.path.join(WEB, "western/mighty-cat.glb")], "Sit"),
    ("fighter1", os.path.join(WEB, "street/Fighter1.glb"), [
        os.path.join(WEB, "street/Fighter1.glb"),
        os.path.join(WEB, "street/Fighter1-variation.glb"),
    ], "Sit"),
    ("fighter2", os.path.join(WEB, "street/Fighter2.glb"), [
        os.path.join(WEB, "street/Fighter2.glb"),
        os.path.join(WEB, "street/Fighter2-variation.glb"),
    ], "Sit"),
    ("female1", os.path.join(WEB, "street/FemaleFighter1.glb"),
     [os.path.join(WEB, "street/FemaleFighter1.glb")], "Sit"),
    ("female2", os.path.join(WEB, "street/FemaleFighter2.glb"),
     [os.path.join(WEB, "street/FemaleFighter2.glb")], "Sit"),
]


def parse_prop(buf, off):
    code = buf[off:off + 1]
    off += 1
    if code == b"Y":
        v, = struct.unpack_from("<h", buf, off)
        return v, off + 2
    if code == b"C":
        v, = struct.unpack_from("<b", buf, off)
        return v, off + 1
    if code == b"I":
        v, = struct.unpack_from("<i", buf, off)
        return v, off + 4
    if code == b"F":
        v, = struct.unpack_from("<f", buf, off)
        return v, off + 4
    if code == b"D":
        v, = struct.unpack_from("<d", buf, off)
        return v, off + 8
    if code == b"L":
        v, = struct.unpack_from("<q", buf, off)
        return v, off + 8
    if code in (b"S", b"R"):
        n, = struct.unpack_from("<I", buf, off)
        return buf[off + 4:off + 4 + n], off + 4 + n
    if code in (b"f", b"d", b"i", b"l", b"b", b"c"):
        count, enc, clen = struct.unpack_from("<III", buf, off)
        off += 12
        raw = buf[off:off + clen]
        off += clen
        if enc == 1:
            raw = zlib.decompress(raw)
        fmt = {b"f": "f", b"d": "d", b"i": "i", b"l": "q", b"b": "b", b"c": "b"}[code]
        vals = list(struct.unpack_from("<" + fmt * count, raw))
        return vals, off
    raise RuntimeError(f"bad FBX type {code!r} at {off - 1:#x}")


def parse_node(buf, off, end):
    nodes = []
    while off < end:
        end_off, nprops, _proplen, namelen = struct.unpack_from("<IIIB", buf, off)
        off += 13
        if end_off == 0:
            break
        name = buf[off:off + namelen].decode("latin1")
        off += namelen
        props = []
        for _ in range(nprops):
            val, off = parse_prop(buf, off)
            props.append(val)
        children = parse_node(buf, off, end_off) if off < end_off else []
        nodes.append((name, props, children))
        off = end_off
    return nodes


def _dec(v):
    if isinstance(v, bytes):
        return v.split(b"\x00")[0].decode("latin1")
    return v


def _mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def _matvec(m, v):
    return [
        m[0][0] * v[0] + m[0][1] * v[1] + m[0][2] * v[2],
        m[1][0] * v[0] + m[1][1] * v[1] + m[1][2] * v[2],
        m[2][0] * v[0] + m[2][1] * v[1] + m[2][2] * v[2],
    ]


def _euler_xyz(rx, ry, rz):
    """FBX Lcl Rotation XYZ: Rx, then Ry, then Rz. Column-vector M = Rz @ Ry @ Rx."""
    x, y, z = math.radians(rx), math.radians(ry), math.radians(rz)
    cx, sx = math.cos(x), math.sin(x)
    cy, sy = math.cos(y), math.sin(y)
    cz, sz = math.cos(z), math.sin(z)
    return [
        [cy * cz, cz * sx * sy - cx * sz, sx * sz + cx * cz * sy],
        [cy * sz, cx * cz + sx * sy * sz, cx * sy * sz - cz * sx],
        [-sy, cy * sx, cx * cy],
    ]


def _to_blender_point(p):
    # FBX Y-up metres -> Blender Z-up. +Z forward becomes -Y.
    return (p[0], -p[2], p[1])


def _R_to_blender(R):
    # C @ R @ C^T, C:(x,y,z)->(x,-z,y)
    c = [[1, 0, 0], [0, 0, -1], [0, 1, 0]]
    ct = [[1, 0, 0], [0, 0, 1], [0, -1, 0]]
    return _mul(c, _mul(R, ct))


def load_yeehaw(path):
    """Per-frame bone positions and world rotations in Blender space."""
    data = open(path, "rb").read()
    if data[23:27] != struct.pack("<I", 7400):
        raise RuntimeError("expected FBX 7400")
    root = parse_node(data, 27, len(data))
    objects = next(ch for n, _p, ch in root if n == "Objects")
    conns = next(ch for n, _p, ch in root if n == "Connections")

    ids = {}
    curves = {}
    models = {}
    for n, props, ch in objects:
        i = props[0]
        name = _dec(props[1]) if len(props) > 1 else ""
        if "::" in name:
            name = name.split("::", 1)[1]
        ids[i] = (n, name)
        if n == "AnimationCurve":
            times = values = None
            for cn, cp, _cc in ch:
                if cn == "KeyTime" and cp:
                    times = cp[0]
                if cn == "KeyValueFloat" and cp:
                    values = cp[0]
            curves[i] = (times, values)
        elif n == "Model":
            pm = {}
            for pn, _pp, pc in ch:
                if pn != "Properties70":
                    continue
                for qn, qp, _qc in pc:
                    if qn == "P":
                        pm[_dec(qp[0])] = qp[4:]
            models[i] = {
                "name": name,
                "T": [float(x) for x in pm.get("Lcl Translation", [0, 0, 0])[:3]],
                "R": [float(x) for x in pm.get("Lcl Rotation", [0, 0, 0])[:3]],
            }

    parent = {}
    curve_link = {}
    node_link = {}
    for _n, props, _ch in conns:
        kind = _dec(props[0])
        if kind == "OO" and ids.get(props[1], ("",))[0] == "Model" and ids.get(props[2], ("",))[0] == "Model":
            parent[props[1]] = props[2]
        elif kind == "OP":
            src, dst, prop = props[1], props[2], _dec(props[3])
            if ids.get(src, ("",))[0] == "AnimationCurve":
                curve_link[src] = (dst, prop)
            elif ids.get(src, ("",))[0] == "AnimationCurveNode" and prop == "Lcl Rotation":
                node_link[src] = dst

    anim = {}
    for cid, (nid, channel) in curve_link.items():
        mid = node_link.get(nid)
        if mid is None:
            continue
        anim.setdefault(mid, {})[channel] = curves[cid]

    by_name = {m["name"]: i for i, m in models.items()}
    any_curve = next(iter(curves.values()))
    times = any_curve[0]
    tick = 46186158000.0

    def sample(channel, t, default):
        if not channel:
            return default
        ts, vs = channel
        if t <= ts[0]:
            return vs[0]
        if t >= ts[-1]:
            return vs[-1]
        lo, hi = 0, len(ts) - 1
        while hi - lo > 1:
            mid = (lo + hi) // 2
            if ts[mid] <= t:
                lo = mid
            else:
                hi = mid
        span = ts[hi] - ts[lo]
        u = 0.0 if span == 0 else (t - ts[lo]) / span
        return vs[lo] * (1 - u) + vs[hi] * u

    def world_at(t):
        cache = {}

        def rec(mid):
            if mid in cache:
                return cache[mid]
            m = models[mid]
            ch = anim.get(mid, {})
            rx = sample(ch.get("d|X"), t, m["R"][0])
            ry = sample(ch.get("d|Y"), t, m["R"][1])
            rz = sample(ch.get("d|Z"), t, m["R"][2])
            R = _euler_xyz(rx, ry, rz)
            T = m["T"]
            if parent.get(mid):
                pR, pT = rec(parent[mid])
                wR = _mul(pR, R)
                wT = [pT[i] + _matvec(pR, T)[i] for i in range(3)]
            else:
                wR, wT = R, T[:]
            cache[mid] = (wR, wT)
            return cache[mid]

        out = {}
        for name, i in by_name.items():
            R, T = rec(i)
            out[name] = {
                "pos": _to_blender_point([c / 100.0 for c in T]),
                "R": _R_to_blender(R),
            }
        return out

    frames = [world_at(t) for t in times]
    # The forearm bone's local +X is the axis toward the hand. If the Euler
    # order is wrong, that axis will not point at the hand.
    probe = frames[len(frames) // 3]
    arm = probe["LeftLowerArm"]
    hand = probe["LeftHand"]["pos"]
    elbow = arm["pos"]
    aim = [hand[i] - elbow[i] for i in range(3)]
    axis = [arm["R"][i][0] for i in range(3)]  # image of local +X
    dot = sum(aim[i] * axis[i] for i in range(3))
    alen = math.sqrt(sum(v * v for v in aim)) or 1
    blen = math.sqrt(sum(v * v for v in axis)) or 1
    align = dot / (alen * blen)
    print(f"yeehaw {len(frames)}f {(times[-1] - times[0]) / tick:.3f}s forearm-axis align {align:.3f}", flush=True)
    if align < 0.8:
        raise RuntimeError(f"FBX euler order looks wrong (align {align:.3f})")
    return frames


def topo_names(arm):
    seen, ordered = set(), []

    def walk(b):
        if b.name in seen:
            return
        if b.parent:
            walk(b.parent)
        seen.add(b.name)
        ordered.append(b.name)

    for b in arm.pose.bones:
        walk(b)
    return ordered


def facing_q(left, right):
    x = Vector(left) - Vector(right)
    x = x.normalized() if x.length > 1e-5 else Vector((1, 0, 0))
    z = Vector((0, 0, 1))
    y = z.cross(x)
    y = y.normalized() if y.length > 1e-5 else Vector((0, 1, 0))
    z = x.cross(y).normalized()
    m = Matrix.Identity(4)
    m.col[0][0:3] = x
    m.col[1][0:3] = y
    m.col[2][0:3] = z
    return m.to_quaternion()


def pose_arm_matrix(arm, name, cache):
    if name in cache:
        return cache[name]
    pb = arm.pose.bones[name]
    rest = pb.bone.matrix_local
    basis = pb.matrix_basis
    if pb.parent:
        parent = pose_arm_matrix(arm, pb.parent.name, cache)
        mat = parent @ pb.parent.bone.matrix_local.inverted() @ rest @ basis
    else:
        mat = rest @ basis
    cache[name] = mat
    return mat


def set_world_q(arm, name, world_q, cache):
    pb = arm.pose.bones[name]
    parent_world = arm.matrix_world if pb.parent is None else (
        arm.matrix_world @ pose_arm_matrix(arm, pb.parent.name, cache)
    )
    local_m = parent_world.inverted() @ world_q.to_matrix().to_4x4()
    rest = pb.bone.matrix_local
    if pb.parent:
        basis = rest.inverted() @ pb.parent.bone.matrix_local @ local_m
    else:
        basis = rest.inverted() @ local_m
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = basis.to_quaternion()
    cache.pop(name, None)


def wpos(arm, name):
    return (arm.matrix_world @ arm.pose.bones[name].matrix).to_translation()


def wq(arm, name):
    return (arm.matrix_world @ arm.pose.bones[name].matrix).to_quaternion()


def _cols(x, y, z):
    m = Matrix.Identity(3)
    m[0][0], m[1][0], m[2][0] = x
    m[0][1], m[1][1], m[2][1] = y
    m[0][2], m[1][2], m[2][2] = z
    return m


def orient_quat(local_a, local_b, world_a, world_b):
    a = local_a.normalized()
    b = local_b - a * local_b.dot(a)
    if b.length < 1e-5 or world_a.length < 1e-6:
        return None
    b.normalize()
    c = a.cross(b).normalized()
    wa = world_a.normalized()
    wb = world_b - wa * world_b.dot(wa)
    if wb.length < 1e-5:
        return None
    wb.normalize()
    wc = wa.cross(wb).normalized()
    return (_cols(wa, wb, wc) @ _cols(a, b, c).inverted()).to_quaternion()


def capture_local(arm):
    out = {}
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        out[pb.name] = (pb.location.copy(), pb.rotation_quaternion.copy(), pb.scale.copy())
    return out


def reset_sit(arm, sit_local):
    for name, (loc, rot, scale) in sit_local.items():
        pb = arm.pose.bones[name]
        pb.rotation_mode = "QUATERNION"
        pb.location = loc
        pb.rotation_quaternion = rot
        pb.scale = scale


def bind_local_axes(arm):
    """Bone-local directions that pointed along facing-forward / world-up at bind."""
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    face = facing_q(wpos(arm, "clavicle_l"), wpos(arm, "clavicle_r"))
    fwd = face @ Vector((0, 1, 0))
    up = Vector((0, 0, 1))
    axes = {}
    for bone, _src in ORIENT:
        if bone not in arm.pose.bones:
            continue
        q = wq(arm, bone)
        axes[bone] = (q.inverted() @ fwd, q.inverted() @ up)
    return axes


def source_bind_axes(frame0):
    """Same vectors for the FBX rig, whose bind rotations are all zero."""
    face = facing_q(frame0["LeftShoulder"]["pos"], frame0["RightShoulder"]["pos"])
    fwd = face @ Vector((0, 1, 0))
    up = Vector((0, 0, 1))
    # Bind world rotation is identity, so bone-local == world.
    axes = {}
    for _bone, src in ORIENT:
        axes[src] = (fwd.copy(), up.copy())
    return axes


def apply_frame(arm, frame, sit_local, j_face, j_axes, s_axes):
    reset_sit(arm, sit_local)
    bpy.context.view_layer.update()
    s_face = facing_q(frame["LeftShoulder"]["pos"], frame["RightShoulder"]["pos"])
    cache = {}

    def in_jacob(vec):
        return j_face @ (s_face.inverted() @ Vector(vec))

    for bone, src, child in AIM:
        if bone not in arm.pose.bones or child not in frame or src not in frame:
            continue
        src_aim = Vector(frame[child]["pos"]) - Vector(frame[src]["pos"])
        if src_aim.length < 1e-6:
            continue
        world_dir = in_jacob(src_aim.normalized())
        dest_child = {
            "spine_01": "spine_02",
            "spine_02": "spine_03",
            "spine_03": "neck_01",
            "neck_01": "head",
            "clavicle_l": "upperarm_l",
            "upperarm_l": "lowerarm_l",
            "lowerarm_l": "hand_l",
            "clavicle_r": "upperarm_r",
            "upperarm_r": "lowerarm_r",
            "lowerarm_r": "hand_r",
        }[bone]
        if dest_child not in arm.pose.bones:
            continue
        la = (arm.data.bones[bone].matrix_local.inverted()
              @ arm.data.bones[dest_child].head_local).normalized()
        cur = (arm.matrix_world @ pose_arm_matrix(arm, bone, cache)).to_quaternion()
        set_world_q(arm, bone, (cur @ la).rotation_difference(world_dir) @ cur, cache)

    for bone, src in ORIENT:
        if bone not in j_axes or src not in frame:
            continue
        R = frame[src]["R"]
        # Columns of R are images of local XYZ. Bind local axes were world vectors.
        local_fwd, local_up = s_axes[src]

        def apply_R(v):
            return Vector((
                R[0][0] * v.x + R[0][1] * v.y + R[0][2] * v.z,
                R[1][0] * v.x + R[1][1] * v.y + R[1][2] * v.z,
                R[2][0] * v.x + R[2][1] * v.y + R[2][2] * v.z,
            ))

        world_fwd = in_jacob(apply_R(local_fwd))
        world_up = in_jacob(apply_R(local_up))
        q = orient_quat(j_axes[bone][0], j_axes[bone][1], world_fwd, world_up)
        if q is not None:
            set_world_q(arm, bone, q, cache)
    bpy.context.view_layer.update()


def write_action(name, ordered, sit_local, rot_frames):
    action = bpy.data.actions.new(name)
    n = len(rot_frames)
    last = float(max(1, n))

    def curve(path, index, values):
        fc = action.fcurves.new(path, index=index)
        fc.keyframe_points.add(len(values))
        for i, (frame, value) in enumerate(values):
            kp = fc.keyframe_points[i]
            kp.co = (frame, value)
            kp.interpolation = "LINEAR"
        fc.update()

    for bone in ordered:
        loc, _, scale = sit_local[bone]
        for index in range(3):
            curve(f'pose.bones["{bone}"].location', index, [(1.0, loc[index]), (last, loc[index])])
            curve(f'pose.bones["{bone}"].scale', index, [(1.0, scale[index]), (last, scale[index])])
        samples = [frame[bone] for frame in rot_frames]
        for i in range(1, len(samples)):
            samples[i].make_compatible(samples[i - 1])
        path = f'pose.bones["{bone}"].rotation_quaternion'
        for index in range(4):
            curve(path, index, [(float(i + 1), samples[i][index]) for i in range(n)])
    action.frame_range = (1, last)
    return action


def read_glb(path):
    data = open(path, "rb").read()
    _magic, _version, length = struct.unpack_from("<III", data, 0)
    off = 12
    gltf, blob = None, b""
    while off < length:
        clen, ctype = struct.unpack_from("<II", data, off)
        chunk = data[off + 8:off + 8 + clen]
        if ctype == 0x4E4F534A:
            gltf = __import__("json").loads(chunk)
        elif ctype == 0x004E4942:
            blob = chunk
        off += 8 + clen
    return gltf, blob


def write_glb(path, gltf, blob):
    import json
    raw = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    raw += b" " * ((4 - len(raw) % 4) % 4)
    blob += b"\x00" * ((4 - len(blob) % 4) % 4)
    gltf["buffers"][0]["byteLength"] = len(blob)
    raw = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    raw += b" " * ((4 - len(raw) % 4) % 4)
    total = 12 + 8 + len(raw) + 8 + len(blob)
    out = bytearray()
    out += struct.pack("<III", 0x46546C67, 2, total)
    out += struct.pack("<II", len(raw), 0x4E4F534A)
    out += raw
    out += struct.pack("<II", len(blob), 0x004E4942)
    out += blob
    open(path, "wb").write(out)


def merge_clip(dst_path, src_path, clip_name):
    import json
    dst, dbin = read_glb(dst_path)
    src, sbin = read_glb(src_path)
    anim = next(a for a in src["animations"] if a.get("name") == clip_name)
    dst_nodes = {n.get("name"): i for i, n in enumerate(dst.get("nodes", []))}
    src_nodes = {i: n.get("name") for i, n in enumerate(src.get("nodes", []))}
    dbin = bytearray(dbin)
    acc_map, bv_map = {}, {}

    def copy_accessor(idx):
        if idx in acc_map:
            return acc_map[idx]
        acc = json.loads(json.dumps(src["accessors"][idx]))
        bvi = acc.get("bufferView")
        if bvi is not None:
            if bvi not in bv_map:
                bv = json.loads(json.dumps(src["bufferViews"][bvi]))
                start = bv.get("byteOffset", 0)
                chunk = sbin[start:start + bv["byteLength"]]
                pad = (4 - (len(dbin) % 4)) % 4
                dbin.extend(b"\x00" * pad)
                bv["byteOffset"] = len(dbin)
                bv["buffer"] = 0
                dbin.extend(chunk)
                dst.setdefault("bufferViews", []).append(bv)
                bv_map[bvi] = len(dst["bufferViews"]) - 1
            acc["bufferView"] = bv_map[bvi]
        dst.setdefault("accessors", []).append(acc)
        acc_map[idx] = len(dst["accessors"]) - 1
        return acc_map[idx]

    new_samplers = []
    for samp in anim.get("samplers", []):
        new_samplers.append({
            "input": copy_accessor(samp["input"]),
            "output": copy_accessor(samp["output"]),
            "interpolation": samp.get("interpolation", "LINEAR"),
        })
    new_channels = []
    missing = 0
    for ch in anim.get("channels", []):
        node = ch.get("target", {}).get("node")
        name = src_nodes.get(node)
        if name not in dst_nodes:
            missing += 1
            continue
        new_channels.append({
            "sampler": ch["sampler"],
            "target": {"node": dst_nodes[name], "path": ch["target"]["path"]},
        })
    if len(new_channels) < 30:
        raise RuntimeError(f"{dst_path} only matched {len(new_channels)} channels (missing {missing})")
    dst.setdefault("animations", [])
    dst["animations"] = [a for a in dst["animations"] if a.get("name") != clip_name]
    dst["animations"].append({
        "name": clip_name,
        "samplers": new_samplers,
        "channels": new_channels,
    })
    write_glb(dst_path, dst, bytes(dbin))
    print("merged", clip_name, "into", os.path.basename(dst_path),
          "channels", len(new_channels), flush=True)


def pick_action(sit_name):
    names = [a.name for a in bpy.data.actions]
    print("actions", names, flush=True)
    for a in bpy.data.actions:
        if a.name == sit_name or a.name.startswith(sit_name + "_") or a.name.startswith(sit_name + "."):
            return a
    raise RuntimeError(f"no {sit_name} action in {names}")


def render_preview(arm, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    scene = bpy.context.scene
    keep = ("Jacket__1", "Pants__1", "Head__clean", "ShirtOpt__1", "Hair_cut", "Hands_Optimized")
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if any(any(k in (o.name or "") for k in keep) for o in meshes):
        for o in meshes:
            o.hide_render = not any(k in (o.name or "") for k in keep)
    head, hips = wpos(arm, "head"), wpos(arm, "pelvis")
    cam_data = bpy.data.cameras.new("cam")
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    target = (head + hips) * 0.5
    cam.location = target + Vector((1.35, -2.05, 0.55))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 480
    scene.render.resolution_y = 640
    scene.render.filepath = path
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.cameras.remove(cam_data)


def bake_target(key, glb_path, sit_name, frames, s_axes):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30
    bpy.ops.import_scene.gltf(filepath=glb_path)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    sit = pick_action(sit_name)
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = sit
    bpy.context.scene.frame_set(int(sit.frame_range[0]) + 2)
    bpy.context.view_layer.update()
    ordered = topo_names(arm)
    sit_local = capture_local(arm)
    j_face = facing_q(wpos(arm, "clavicle_l"), wpos(arm, "clavicle_r"))
    arm.animation_data.action = None
    j_axes = bind_local_axes(arm)
    # bind_local_axes cleared the pose; sit_local is reapplied per frame.
    rot_frames = []
    for frame in frames:
        apply_frame(arm, frame, sit_local, j_face, j_axes, s_axes)
        rots = {}
        for name in ordered:
            pb = arm.pose.bones[name]
            pb.rotation_mode = "QUATERNION"
            rots[name] = pb.rotation_quaternion.copy()
        rot_frames.append(rots)
    # Hands should sit above the shoulders for this take. Catch a retarget
    # that left him typing on the felt.
    apply_frame(arm, frames[len(frames) // 2], sit_local, j_face, j_axes, s_axes)
    shoulder_z = (wpos(arm, "clavicle_l").z + wpos(arm, "clavicle_r").z) * 0.5
    hand_z = (wpos(arm, "hand_l").z + wpos(arm, "hand_r").z) * 0.5
    print(f"{key} mid hand z {hand_z:.3f} shoulder z {shoulder_z:.3f}", flush=True)
    if hand_z < shoulder_z - 0.05:
        raise RuntimeError(f"{key} hands stayed below the shoulders")

    if PREVIEW:
        os.makedirs(PREVIEW, exist_ok=True)
        action = write_action(CLIP, ordered, sit_local, rot_frames)
        if arm.animation_data is None:
            arm.animation_data_create()
        arm.animation_data.action = action
        for idx in (1, len(frames) // 2, len(frames)):
            bpy.context.scene.frame_set(idx)
            bpy.context.view_layer.update()
            try:
                render_preview(arm, os.path.join(PREVIEW, f"{key}-{idx:03d}.png"))
            except Exception as exc:
                print(f"preview skipped: {exc}", flush=True)
        arm.animation_data.action = None
    else:
        action = write_action(CLIP, ordered, sit_local, rot_frames)

    for obj in list(bpy.data.objects):
        if obj.type != "ARMATURE":
            bpy.data.objects.remove(obj, do_unlink=True)
    if arm.animation_data is None:
        arm.animation_data_create()
    while arm.animation_data.nla_tracks:
        arm.animation_data.nla_tracks.remove(arm.animation_data.nla_tracks[0])
    arm.animation_data.action = None
    action.id_root = "OBJECT"
    track = arm.animation_data.nla_tracks.new()
    track.name = CLIP
    strip = track.strips.new(CLIP, 1, action)
    strip.name = CLIP
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    tmp = f"/tmp/{CLIP}-{key}.glb"
    bpy.ops.export_scene.gltf(
        filepath=tmp,
        export_format="GLB",
        use_selection=True,
        export_animations=True,
        export_animation_mode="NLA_TRACKS",
        export_optimize_animation_size=False,
        export_skins=False,
        export_morph=False,
        export_lights=False,
        export_cameras=False,
        export_yup=True,
    )
    print("exported", tmp, os.path.getsize(tmp), flush=True)
    return tmp


def main():
    if not FBX or not os.path.isfile(FBX):
        print("set YEEHAW_FBX to the recoil file", file=sys.stderr)
        sys.exit(1)
    frames = load_yeehaw(FBX)
    s_axes = source_bind_axes(frames[0])
    for key, glb, dests, sit_name in TARGETS:
        if ONLY and key != ONLY:
            continue
        print("baking", key, flush=True)
        tmp = bake_target(key, glb, sit_name, frames, s_axes)
        for dest in dests:
            merge_clip(dest, tmp, CLIP)


if __name__ == "__main__":
    main()
