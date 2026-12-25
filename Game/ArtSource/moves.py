"""Movements drawn by hand, key by key: weapons drawn and put away. Tools/moves.ps1 runs it.

  set     makes ArtSource/Moves/<name>.blend for each movement below that hasn't one yet. It never touches one that exists,
          so a movement can be opened and changed in Blender, and stays as it was left.
  export  reads every .blend in ArtSource/Moves, works out the elbows, and writes Moves/moves.json for MoveBaker.

In a .blend: move and turn "Weapon" and "Left Hand" and key them; key "Body" turning about its Z; "fist" and "sure" are custom
properties of the left hand (how closed it is, and how far it has left its usual place). The marker "ready" is when the weapon can
be used. The arms only follow, to show whether a body could do it. The camera is the player's own view: numpad 0.
Blender's X, Y, Z are right, ahead and up; the game's are right, up and ahead."""
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import blows  # noqa: E402

FOLDER = os.path.join(HERE, "Moves")
D = math.pi / 180
# As WeaponVisual and MoveKind.
WEAPONS = {"cutlass": (4, "Cutlass")}
KINDS = {"draw": 0, "putaway": 1}
MOMENTS = 40

IDLE = ((0.300, -0.243, 0.459), (-0.206, 0.927, 0.314), (-0.047, -0.330, 0.943))
# Where the left hand holds the mouth of the scabbard, and a place out of the way for when it lets go.
MOUTH = ((-0.235, -0.62, 0.03), (0.15, 0.62, 0.77), (0.35, -0.72, 0.6))
APART = ((-0.27, -0.42, 0.2), (0.35, 0.6, -0.5), (0.15, -0.1, 0.98))

# Each movement: how many sixtieths of a second it lasts, when it is ready, and its keys:
# (sixtieth, hand, the way the blade points, the way its edge faces, trunk turned to the right, left hand, fist, sure)
MOVES = {
    "cutlass_draw": (31, 18, [
        # Gripped at the left hip, the trunk wound to the left behind it and the left hand on the scabbard.
        (0, (-0.13, -0.56, 0.17), (-0.12, -0.55, -0.83), (-0.88, -0.32, 0.33), -26, MOUTH, 0.95, 1.0),
        (3, (-0.105, -0.50, 0.24), (-0.12, -0.56, -0.82), (-0.86, -0.34, 0.36), -25, MOUTH, 0.95, 1.0),
        # Out along its own length, and the point clears the scabbard.
        (8, (0.035, -0.33, 0.47), (-0.50, -0.62, -0.42), (-0.60, -0.10, 0.75), -12, ((-0.25, -0.65, -0.01), MOUTH[1], MOUTH[2]), 0.95, 1.0),
        # The point swings up across the body from the left.
        (12, (0.20, -0.235, 0.52), (-0.88, 0.10, 0.36), (0.10, -0.62, 0.78), 2, ((-0.25, -0.60, 0.04), MOUTH[1], MOUTH[2]), 0.75, 0.9),
        # A little too far, as anything with weight goes, and back.
        (18, (0.325, -0.205, 0.475), (0.00, 0.965, 0.26), (0.03, -0.26, 0.965), 9, APART, 0.45, 0.35),
        (24, (0.308, -0.252, 0.452), (-0.235, 0.925, 0.30), (-0.055, -0.32, 0.945), 2, APART, 0.45, 0.0),
        (31, *IDLE, 0.9, APART, 0.45, 0.0)]),
    "cutlass_putaway": (9, 9, [
        (0, *IDLE, 0.9, APART, 0.45, 0.0),
        (4, (0.15, -0.35, 0.42), (-0.80, 0.16, 0.58), (0.12, -0.72, 0.68), -9, ((-0.25, -0.56, 0.08), MOUTH[1], MOUTH[2]), 0.6, 0.8),
        (7, (-0.05, -0.49, 0.34), (-0.48, -0.80, -0.36), (-0.55, -0.10, 0.80), -20, MOUTH, 0.85, 1.0),
        (9, (-0.12, -0.57, 0.22), (-0.20, -0.56, -0.80), (-0.85, -0.30, 0.40), -26, MOUTH, 0.95, 1.0)]),
}


def flip(v):
    """From the game's axes to Blender's, or back."""
    return np.array([v[0], v[2], v[1]], float)


def frame(along, up):
    """Blender's turn for something that points along one way, with its top another. Its own Y points along it and its Z up."""
    y = flip(along) / np.linalg.norm(along)
    z = flip(up)
    z = z - y * (z @ y)
    z = z / np.linalg.norm(z)
    return Matrix(np.stack([np.cross(y, z), y, z], -1).tolist()).to_quaternion()


# ------------------------------------------------------------ Setting one up

def box(name, parts, colour):
    """A thing made of plain boxes: (centre, size) each."""
    verts, faces = [], []
    for c, s in parts:
        n = len(verts)
        verts += [tuple(c[k] + s[k] / 2 * sign[k] for k in range(3)) for sign in [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]]
        faces += [tuple(n + q for q in f) for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3))]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    paint = bpy.data.materials.new(name)
    paint.diffuse_color = (*colour, 1)
    mesh.materials.append(paint)
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(thing)
    thing.rotation_mode = "QUATERNION"
    return thing


def set_up(name):
    length, ready, keys = MOVES[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 60
    scene.frame_start, scene.frame_end = 0, length
    scene.timeline_markers.new("ready", frame=ready)

    tip = json.load(open(os.path.join(HERE, "Blows", "paths.json")))[WEAPONS[name.split("_")[0]][1]]["tip"]
    weapon = box("Weapon", [((0, 0, 0), (0.03, 0.12, 0.035)), ((0, 0.07, 0), (0.1, 0.015, 0.1)), ((0, 0.07 + (tip - 0.07) / 2, 0), (0.008, tip - 0.07, 0.04)), ((0, tip * 0.6, -0.022), (0.004, tip * 0.75, 0.008))], (0.6, 0.62, 0.68))
    left = box("Left Hand", [((0, -0.03, 0), (0.035, 0.1, 0.08)), ((0, 0.0, 0.055), (0.025, 0.03, 0.05))], (0.8, 0.55, 0.42))
    body = box("Body", [((0, -0.13, -0.5), (0.32, 0.18, 0.5))], (0.3, 0.22, 0.18))
    body.rotation_mode = "XYZ"
    left["fist"], left["sure"] = 0.5, 0.0

    # Arms that only follow the hands.
    bones = bpy.data.objects.new("Arms", bpy.data.armatures.new("Arms"))
    scene.collection.objects.link(bones)
    bones.parent = body
    bpy.context.view_layer.objects.active = bones
    bpy.ops.object.mode_set(mode="EDIT")
    for side, at in ((1, blows.SHOULDER_R), (-1, blows.SHOULDER_L)):
        shoulder = Vector((at[0], blows.NECK[2] + at[1], blows.NECK[1]))
        elbow = shoulder + Vector((side * 0.09, -0.08, -1)).normalized() * blows.UPPER
        upper = bones.data.edit_bones.new(f"Upper {side}")
        upper.head, upper.tail = shoulder, elbow
        fore = bones.data.edit_bones.new(f"Fore {side}")
        fore.head, fore.tail, fore.parent, fore.use_connect = elbow, elbow + Vector((0, 1, 0.1)).normalized() * (blows.FORE + 0.02), upper, True
    bpy.ops.object.mode_set(mode="OBJECT")
    for side, hand in ((1, weapon), (-1, left)):
        follow = bones.pose.bones[f"Fore {side}"].constraints.new("IK")
        follow.target, follow.chain_count = hand, 2
    bones.show_in_front = True

    eye = bpy.data.objects.new("Eyes", bpy.data.cameras.new("Eyes"))
    scene.collection.objects.link(eye)
    eye.rotation_euler = (math.pi / 2, 0, 0)
    eye.data.sensor_fit, eye.data.angle, eye.data.clip_start = "VERTICAL", 75 * D, 0.02
    scene.camera = eye

    last = {}
    for at, hand, along, edge, trunk, (place, thumb, fingers), fist, sure in keys:
        weapon.location, left.location = flip(hand), flip(place)
        for thing, turn in ((weapon, frame(along, [-q for q in edge])), (left, frame(fingers, thumb))):
            if thing in last and turn.dot(last[thing]) < 0:
                turn.negate()
            last[thing] = turn.copy()
            thing.rotation_quaternion = turn
            thing.keyframe_insert("location", frame=at)
            thing.keyframe_insert("rotation_quaternion", frame=at)
        body.rotation_euler = (0, 0, -trunk * D)
        body.keyframe_insert("rotation_euler", frame=at)
        left["fist"], left["sure"] = fist, sure
        left.keyframe_insert('["fist"]', frame=at)
        left.keyframe_insert('["sure"]', frame=at)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(FOLDER, name + ".blend"), compress=True)
    print(f"MOVES {name}: set up")


# ------------------------------------------------------------ Reading them back

def easiest(hand, m, trunk, ends):
    """The way the elbow is best held all the way through: no joint strained, and never swinging about."""
    held = np.arange(-90, 91, 5.0)
    n = len(hand)
    slant = blows.LOCK["Cutlass"][2] * D
    along, fingers = m[:, :, 2], -m[:, :, 1]
    many = lambda v: np.repeat(v[:, None], len(held), 1)
    arm = blows.Arm(1, many(hand), many(along * math.cos(slant) - fingers * math.sin(slant)), many(fingers * math.cos(slant) + along * math.sin(slant)), np.broadcast_to(held, (n, len(held))), many(trunk))
    cost = sum(q * q for q in blows.comfort(arm, 0.1))
    for i, swivel in ends.items():
        cost = cost + (np.arange(n)[:, None] == i) * ((held - swivel) / 3) ** 2
    total, back = cost[0], []
    for i in range(1, n):
        way = total[None] + ((held[:, None] - held[None]) / 6) ** 2 * 0.5
        back.append(way.argmin(1))
        total = cost[i] + way.min(1)
    path = [int(total.argmin())]
    for step in reversed(back):
        path.append(int(step[path[-1]]))
    path = path[::-1]
    soft = np.convolve(np.pad(held[path], 3, "edge"), np.ones(7) / 7, "valid")
    joints = {k: getattr(arm, k)[np.arange(n), path] for k in ("opened", "flex", "aside", "turned", "rolled", "over")}
    return soft, joints


def export():
    out = []
    for file in sorted(f for f in os.listdir(FOLDER) if f.endswith(".blend")):
        name = file[:-6]
        kind = name.split("_")
        visual, solved = WEAPONS[kind[0]]
        bpy.ops.wm.open_mainfile(filepath=os.path.join(FOLDER, file))
        scene = bpy.context.scene
        weapon, left, body = (bpy.data.objects[n] for n in ("Weapon", "Left Hand", "Body"))
        begin, length = scene.frame_start, scene.frame_end - scene.frame_start
        hands, turns, trunks, moments = [], [], [], []
        for i in range(MOMENTS + 1):
            at = begin + length * i / MOMENTS
            scene.frame_set(int(at), subframe=at - int(at))
            now = weapon.matrix_world.to_3x3().normalized()
            m = np.stack([flip(now.col[0]), flip(now.col[2]), flip(now.col[1])], -1)
            hands.append(flip(weapon.matrix_world.translation))
            turns.append(m)
            trunks.append(-body.matrix_world.to_euler().z / D)
            hand = left.matrix_world.to_3x3().normalized()
            moments.append(dict(left=flip(left.matrix_world.translation), leftThumb=flip(hand.col[2]), leftAlong=flip(hand.col[1]), leftFist=left["fist"], leftSure=min(1, max(0, left["sure"]))))
        rest = next(l for l in open(os.path.join(HERE, "Blows", solved + ".txt")) if l.startswith("idle")).split()
        elbow, joints = easiest(np.array(hands), np.array(turns), np.array(trunks), {MOMENTS if kind[1] == "draw" else 0: float(rest[9])})
        for i, moment in enumerate(moments):
            q = blows.quaternion(turns[i])
            moment.update(hand=hands[i], turn=q, trunk=trunks[i], elbow=elbow[i])
            for k, v in moment.items():
                moment[k] = dict(zip("xyzw", (round(float(q), 4) for q in v))) if np.ndim(v) else round(float(v), 4)
        ready = next((k.frame for k in scene.timeline_markers if k.name == "ready"), scene.frame_end)
        out.append(dict(weapon=visual, kind=KINDS[kind[1]], ready=round((ready - begin) / length, 4), moments=moments))
        print(f"MOVES {name}: " + ", ".join(f"{k} {v.min():.0f} to {v.max():.0f}" for k, v in joints.items() if k != "over") + f", elbow {elbow.min():.0f} to {elbow.max():.0f}, out of reach by {joints['over'].max() * 100:.1f} cm")
        for i in range(0, MOMENTS + 1, 4):
            print(f"   {i / MOMENTS:4.2f} hand {np.round(hands[i], 2)} blade {np.round(turns[i][:, 2], 2)} trunk {trunks[i]:4.0f} | " + " ".join(f"{k} {v[i]:4.0f}" for k, v in joints.items() if k != "over"))
    with open(os.path.join(FOLDER, "moves.json"), "w", newline="\n") as f:
        json.dump(dict(moves=out), f)
    print(f"MOVES exported: {len(out)}")


if __name__ == "__main__":
    asked = sys.argv[sys.argv.index("--") + 1:]
    os.makedirs(FOLDER, exist_ok=True)
    if "set" in asked:
        for each in MOVES:
            if not os.path.exists(os.path.join(FOLDER, each + ".blend")):
                set_up(each)
    if "export" in asked:
        export()
