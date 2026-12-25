"""Movements drawn by hand, key by key: weapons drawn and put away, drinking, and bombs lit and thrown. Tools/moves.ps1 runs it.

  set     makes ArtSource/Moves/<name>.blend for each movement below that hasn't one yet. It never touches one that exists,
          so a movement can be opened and changed in Blender, and stays as it was left.
  export  reads every .blend in ArtSource/Moves, works out the elbows, and writes Moves/moves.json for MoveBaker.

In a .blend: move and turn "Weapon" and "Left Hand" and key them; key "Body" turning about its Z; "fist" and "sure" are custom
properties of the left hand (how closed it is, and how far it has left its usual place), and "stance" of the body: how far the
shoulders are set for holding a gun, 0 to 1. The marker "ready" is when the weapon can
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
WEAPONS = {"cutlass": (4, "Cutlass"), "pistol": (2, "Pistol"), "hammer": (5, "WarHammer")}
# How a hand lies on a pistol: the way of its fingers and its thumb, and where its palm is. As gunhold.py.
PISTOL = np.array([-.17, -.19, .97]), np.array([.08, .98, .20]), np.array([0, -.022, -.0435])
KINDS = {"draw": 0, "putaway": 1, "drink": 2, "light": 3, "throw": 4}
MOMENTS = 40

IDLE = ((0.300, -0.243, 0.459), (-0.206, 0.927, 0.314), (-0.047, -0.330, 0.943))
# Where the left hand holds the mouth of the scabbard, and a place out of the way for when it lets go.
MOUTH = ((-0.235, -0.62, 0.03), (0.15, 0.62, 0.77), (0.35, -0.72, 0.6))
# A pistol at rest, as Blows/Guns.txt.
AIMED = ((0.1541, -0.2007, 0.4365), (-0.1043, -0.0698, 0.9921), (0.0073, -0.9976, -0.0694))
APART = ((-0.27, -0.42, 0.2), (0.35, 0.6, -0.5), (0.15, -0.1, 0.98))
# The war hammer at rest, as Blows/WarHammer.txt, and the left hand coming up to its haft.
HEAVED = ((0.1261, -0.2014, 0.4712), (0.2457, 0.9502, 0.1916), (-0.1979, -0.1444, 0.9695))
CATCH = ((0.20, 0.95, 0.10), (0.80, -0.20, 0.55))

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
    # Slung over the right shoulder with its head down the back: too long for a belt. The trunk and the arm heave it up and over,
    # its head falls on past where it is wanted, the left hand catches the haft, and the two of them take the weight and lift.
    "hammer_draw": (39, 26, [
        (0, (0.280, -0.065, 0.030), (-0.24, -0.10, -0.965), (0.00, 0.99, -0.10), 24, ((-0.25, -0.42, 0.22), (0.35, 0.80, 0.30), (0.25, -0.10, 0.95)), 0.45, 1.0),
        (4, (0.258, -0.045, 0.120), (0.00, 0.20, -0.98), (0.00, 0.98, 0.20), 24, ((-0.21, -0.39, 0.25), (0.35, 0.85, 0.25), (0.40, -0.10, 0.90)), 0.4, 1.0),
        (10, (0.195, -0.015, 0.315), (0.17, 0.86, -0.48), (-0.06, 0.50, 0.86), 15, ((-0.04, -0.315, 0.335), *CATCH), 0.3, 1.0),
        (15, (0.150, -0.105, 0.425), (0.23, 0.965, 0.12), (-0.14, -0.10, 0.985), 5, ((0.070, -0.240, 0.390), *CATCH), 0.35, 0.8),
        (20, (0.118, -0.215, 0.475), (0.26, 0.83, 0.49), (-0.17, -0.47, 0.865), -4, ((0.085, -0.300, 0.420), *CATCH), 0.9, 0.15),
        # The weight arrives in both hands, and the knees give.
        (26, (0.112, -0.272, 0.470), (0.255, 0.865, 0.43), (-0.17, -0.40, 0.90), -5, ((0.085, -0.360, 0.410), *CATCH), 1.0, 0.0),
        (33, (0.124, -0.196, 0.470), (0.244, 0.957, 0.155), (-0.18, -0.115, 0.977), 0.5, ((0.085, -0.310, 0.440), *CATCH), 1.0, 0.0),
        (39, *HEAVED, 0, ((0.085, -0.310, 0.440), *CATCH), 1.0, 0.0)]),
    "hammer_putaway": (13, 13, [
        (0, *HEAVED, 0, ((0.0966, -0.3154, 0.448), *CATCH), 1.0, 0.0),
        # Both hands start it up, and the left lets go.
        (4, (0.150, -0.150, 0.420), (0.20, 0.975, -0.09), (-0.12, 0.11, 0.985), 6, ((0.065, -0.310, 0.432), *CATCH), 0.55, 0.9),
        (8, (0.222, -0.020, 0.235), (0.11, 0.52, -0.85), (-0.03, 0.85, 0.52), 18, ((-0.045, -0.345, 0.370), (0.30, 0.90, 0.20), (0.55, -0.15, 0.80)), 0.4, 1.0),
        # It is still on its way down as the next weapon comes up.
        (12, (0.284, -0.065, 0.022), (-0.26, -0.10, -0.96), (0.00, 0.99, -0.10), 24, ((-0.116, -0.368, 0.333), (0.35, 0.80, 0.30), (0.25, -0.10, 0.95)), 0.45, 1.0),
        (13, (0.290, -0.066, 0.015), (-0.28, -0.10, -0.955), (0.00, 0.99, -0.10), 24, ((-0.120, -0.370, 0.330), (0.35, 0.80, 0.30), (0.25, -0.10, 0.95)), 0.45, 1.0)]),
    # Stuck slantwise through the sash, its muzzle to the left hip and its butt out to the right, where the hand falls on it with
    # an easy wrist. The last number is the stance.
    "pistol_draw": (31, 18, [
        (0, (0.085, -0.53, 0.22), (-0.67, -0.70, 0.24), (0.62, -0.36, 0.69), -14, APART, 0.45, 0.0, 0.0),
        (3, (0.105, -0.495, 0.245), (-0.66, -0.69, 0.30), (0.60, -0.42, 0.68), -13, APART, 0.45, 0.0, 0.05),
        # Up and out along its own length, and the muzzle comes round after the hand.
        (8, (0.155, -0.345, 0.355), (-0.52, -0.47, 0.71), (0.38, -0.86, -0.28), -5, APART, 0.45, 0.0, 0.4),
        (12, (0.162, -0.236, 0.43), (-0.25, -0.15, 0.957), (0.12, -0.985, -0.12), 2, APART, 0.45, 0.0, 0.8),
        # Its weight carries the muzzle a little high, and it settles.
        (18, (0.158, -0.183, 0.446), (-0.085, 0.055, 0.995), (0.03, -0.998, 0.055), 3, APART, 0.45, 0.0, 1.0),
        (24, (0.1545, -0.2055, 0.4345), (-0.107, -0.088, 0.990), (0.006, -0.996, -0.088), 0.5, APART, 0.45, 0.0, 1.0),
        (31, *AIMED, 0, APART, 0.45, 0.0, 1.0)]),
    "pistol_putaway": (9, 9, [
        (0, *AIMED, 0, APART, 0.45, 0.0, 1.0),
        (4, (0.15, -0.32, 0.37), (-0.46, -0.43, 0.777), (0.30, -0.89, -0.32), -6, APART, 0.45, 0.0, 0.5),
        (7, (0.11, -0.47, 0.27), (-0.65, -0.67, 0.36), (0.58, -0.56, 0.59), -12, APART, 0.45, 0.0, 0.1),
        (9, (0.085, -0.53, 0.22), (-0.67, -0.70, 0.24), (0.62, -0.36, 0.69), -14, APART, 0.45, 0.0, 0.0)]),
}


# The left hand's own movements: how many sixtieths of a second each lasts, the markers in it, what is in the hand, and its keys:
# (sixtieth, left hand, its thumb's way, its fingers' way, fist, sure, how far the thumb is out to the cork, trunk turned to the right, elbow out from hanging)
POUCH = ((-0.24, -0.52, 0.20), (0.20, 0.95, 0.10), (0.30, -0.10, 0.90))
HANDS = {
    # Up from the belt, the thumb worked under the cork until it gives, up to the lips, three long swallows with the bottle
    # tipped further for each, and the empty bottle let go. It heals the most, so it takes the longest.
    "potion_drink": (185, {"taken": 18, "cork": 56, "drunk": 141, "let go": 166}, "bottle", [
        (0, *POUCH, 0.5, 0.0, 0.0, 0, 0),
        (18, *POUCH, 1.0, 1.0, 0.0, 2, -5),
        (38, (-0.105, -0.195, 0.345), (0.16, 0.95, -0.22), (0.85, -0.02, 1.0), 1.0, 1.0, 0.75, 3, -24),
        # The thumb leans on it, harder and harder, and the bottle dips before it gives.
        (45, (-0.099, -0.190, 0.348), (0.18, 0.95, -0.21), (0.85, 0.0, 1.0), 1.0, 1.0, 1.0, 3, -26),
        (54, (-0.086, -0.180, 0.353), (0.23, 0.95, -0.20), (0.85, 0.0, 1.0), 1.0, 1.0, 1.0, 3, -28),
        (57, (-0.101, -0.197, 0.345), (0.04, 0.98, -0.16), (0.85, 0.0, 1.0), 1.0, 1.0, 1.0, 1, -28),
        (66, (-0.090, -0.174, 0.335), (0.10, 0.97, -0.22), (0.85, 0.06, 0.96), 1.0, 1.0, 0.1, 0, -28),
        (79, (-0.036, -0.112, 0.240), (0.22, 0.52, -0.82), (1.00, 0.45, 0.50), 1.0, 1.0, 0.0, -3, -30),
        (87, (-0.021, -0.084, 0.187), (0.25, -0.10, -0.97), (1.10, 0.72, 0.18), 1.0, 1.0, 0.0, -4, -32),
        # The first swallow.
        (95, (-0.021, -0.078, 0.186), (0.25, -0.22, -0.95), (1.10, 0.76, 0.14), 1.0, 1.0, 0.0, -4, -34),
        (105, (-0.021, -0.086, 0.187), (0.25, -0.16, -0.96), (1.10, 0.74, 0.16), 1.0, 1.0, 0.0, -4, -32),
        # The second.
        (117, (-0.021, -0.077, 0.186), (0.25, -0.32, -0.92), (1.10, 0.78, 0.12), 1.0, 1.0, 0.0, -5, -35),
        (127, (-0.021, -0.085, 0.187), (0.25, -0.26, -0.94), (1.10, 0.76, 0.14), 1.0, 1.0, 0.0, -5, -33),
        # The third, and the last of it shaken down.
        (138, (-0.021, -0.074, 0.186), (0.25, -0.42, -0.88), (1.10, 0.81, 0.09), 1.0, 1.0, 0.0, -5, -37),
        (150, (-0.045, -0.100, 0.215), (0.22, 0.10, -0.97), (1.05, 0.60, 0.30), 1.0, 1.0, 0.0, -2, -30),
        (162, (-0.160, -0.205, 0.315), (0.02, 0.92, -0.38), (0.75, 0.05, 0.95), 1.0, 1.0, 0.0, 2, -22),
        # Thrown aside with a turn of the wrist.
        (167, (-0.225, -0.270, 0.325), (-0.18, 0.95, -0.12), (0.55, -0.10, 1.00), 0.35, 1.0, 0.0, 3, -14),
        (174, (-0.255, -0.350, 0.290), (0.00, 0.97, 0.00), (0.40, -0.15, 0.95), 0.3, 0.75, 0.0, 1, -4),
        (185, (-0.250, -0.420, 0.260), (0.20, 0.95, 0.10), (0.30, -0.10, 0.90), 0.45, 0.0, 0.0, 0, 0)]),
    # Down for it, the fuse across to the match burning at the belt, and up behind the head as it catches.
    "bomb_light": (21, {"taken": 5, "lit": 8}, "bomb", [
        (0, (-0.230, -0.360, 0.260), (0.25, 0.90, 0.20), (0.10, 0.10, 1.00), 0.6, 0.0, 0.0, 0, 0),
        (4, (-0.220, -0.385, 0.250), (0.40, 0.75, 0.40), (0.20, 0.00, 1.00), 1.0, 1.0, 0.0, 3, 0),
        (8, (-0.165, -0.330, 0.285), (0.72, 0.45, 0.42), (0.35, 0.10, 1.00), 1.0, 1.0, 0.0, 5, -8),
        (13, (-0.225, -0.130, 0.375), (0.42, 0.86, -0.05), (0.15, 0.55, 1.20), 1.0, 1.0, 0.0, -5, -28),
        (18, (-0.262, 0.040, 0.335), (0.34, 0.76, -0.45), (0.10, 1.05, 1.50), 1.0, 1.0, 0.0, -15, -46),
        (21, (-0.268, 0.052, 0.318), (0.34, 0.72, -0.55), (0.10, 1.15, 1.45), 1.0, 1.0, 0.0, -17, -48)]),
    # The trunk goes first, the arm after it like a whip, then across the body and down with its own weight.
    "bomb_throw": (30, {}, "bomb", [
        (0, (-0.268, 0.052, 0.318), (0.34, 0.72, -0.55), (0.10, 1.15, 1.45), 0.7, 1.0, 0.0, -17, -48),
        (3, (-0.190, 0.092, 0.460), (0.38, 0.84, -0.25), (0.10, 0.75, 1.55), 0.15, 1.0, 0.0, -2, -42),
        (6, (-0.070, 0.030, 0.615), (0.55, 0.83, -0.02), (0.10, 0.10, 1.60), 0.05, 1.0, 0.0, 12, -28),
        (11, (0.035, -0.130, 0.565), (0.90, 0.38, -0.20), (0.20, -0.22, 1.30), 0.2, 1.0, 0.0, 18, -12),
        (17, (0.060, -0.270, 0.450), (0.92, 0.25, -0.25), (0.25, -0.08, 1.20), 0.36, 0.9, 0.0, 15, -6),
        (23, (-0.030, -0.350, 0.380), (0.75, 0.60, -0.20), (0.20, -0.05, 1.10), 0.4, 0.5, 0.0, 7, 0),
        (30, (-0.120, -0.380, 0.330), (0.40, 0.85, 0.20), (0.15, -0.30, 1.00), 0.45, 0.0, 0.0, 0, 0)]),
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


def set_up_hand(name):
    """One of the left hand alone. Its markers are the moments things happen; "out" is how far the thumb is off to the cork."""
    length, marks, thing, keys = HANDS[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 60
    scene.frame_start, scene.frame_end = 0, length
    for mark, at in marks.items():
        scene.timeline_markers.new(mark, frame=at)
    left = box("Left Hand", [((0, -0.03, 0), (0.035, 0.1, 0.08)), ((0, 0.0, 0.055), (0.025, 0.03, 0.05))], (0.8, 0.55, 0.42))
    held = box("Held", [((0, 0.0, 0.01), (0.07, 0.07, 0.07)), ((0, 0.0, 0.065), (0.025, 0.025, 0.05))], (0.5, 0.1, 0.1) if thing == "bottle" else (0.2, 0.2, 0.22))
    held.parent, held.location = left, (0.03, 0.03, 0.0)
    body = box("Body", [((0, -0.13, -0.5), (0.32, 0.18, 0.5))], (0.3, 0.22, 0.18))
    body.rotation_mode = "XYZ"
    eye = bpy.data.objects.new("Eyes", bpy.data.cameras.new("Eyes"))
    scene.collection.objects.link(eye)
    eye.rotation_euler = (math.pi / 2, 0, 0)
    eye.data.sensor_fit, eye.data.angle, eye.data.clip_start = "VERTICAL", 75 * D, 0.02
    scene.camera = eye
    last = None
    for at, place, thumb, fingers, fist, sure, out, trunk, elbow in keys:
        left.location = flip(place)
        turn = frame(fingers, thumb)
        if last is not None and turn.dot(last) < 0:
            turn.negate()
        last = turn.copy()
        left.rotation_quaternion = turn
        left.keyframe_insert("location", frame=at)
        left.keyframe_insert("rotation_quaternion", frame=at)
        left["fist"], left["sure"], left["out"], left["elbow"] = float(fist), float(sure), float(out), float(elbow)
        for each in ("fist", "sure", "out", "elbow"):
            left.keyframe_insert(f'["{each}"]', frame=at)
        body.rotation_euler = (0, 0, -trunk * D)
        body.keyframe_insert("rotation_euler", frame=at)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(FOLDER, name + ".blend"), compress=True)
    print(f"MOVES {name}: set up")


def set_up(name):
    length, ready, keys = MOVES[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 60
    scene.frame_start, scene.frame_end = 0, length
    scene.timeline_markers.new("ready", frame=ready)

    gun = name.startswith("pistol")
    tip = 0.32 if gun else json.load(open(os.path.join(HERE, "Blows", "paths.json")))[WEAPONS[name.split("_")[0]][1]]["tip"]
    weapon = box("Weapon", [((0, 0.17, 0.035), (0.028, 0.32, 0.03)), ((0, -0.02, -0.02), (0.028, 0.045, 0.1)), ((0.02, 0.03, 0.04), (0.015, 0.05, 0.03))], (0.45, 0.32, 0.2)) if gun else box("Weapon", [((0, 0, 0), (0.03, 0.12, 0.035)), ((0, 0.07, 0), (0.1, 0.015, 0.1)), ((0, 0.07 + (tip - 0.07) / 2, 0), (0.008, tip - 0.07, 0.04)), ((0, tip * 0.6, -0.022), (0.004, tip * 0.75, 0.008))], (0.6, 0.62, 0.68))
    left = box("Left Hand", [((0, -0.03, 0), (0.035, 0.1, 0.08)), ((0, 0.0, 0.055), (0.025, 0.03, 0.05))], (0.8, 0.55, 0.42))
    body = box("Body", [((0, -0.13, -0.5), (0.32, 0.18, 0.5))], (0.3, 0.22, 0.18))
    body.rotation_mode = "XYZ"
    left["fist"], left["sure"], body["stance"] = 0.5, 0.0, 0.0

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
    for at, hand, along, edge, trunk, (place, thumb, fingers), fist, sure, *stance in keys:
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
        left["fist"], left["sure"], body["stance"] = fist, sure, float(stance[0]) if stance else 0.0
        body.keyframe_insert('["stance"]', frame=at)
        left.keyframe_insert('["fist"]', frame=at)
        left.keyframe_insert('["sure"]', frame=at)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(FOLDER, name + ".blend"), compress=True)
    print(f"MOVES {name}: set up")


# ------------------------------------------------------------ Reading them back

def easiest(hand, m, trunk, ends, gun, shift, hold="Cutlass"):
    """The way the elbow is best held all the way through: no joint strained, and never swinging about."""
    held = np.arange(-90, 91, 5.0)
    n = len(hand)
    turn, slant = blows.LOCK[hold][0] * D, blows.LOCK[hold][2] * D
    along, fingers = m[:, :, 2], -m[:, :, 1]
    fingers = fingers * math.cos(turn) + np.cross(along, fingers) * math.sin(turn)
    many = lambda v: np.repeat(v[:, None], len(held), 1)
    thumb, lie = along * math.cos(slant) - fingers * math.sin(slant), fingers * math.cos(slant) + along * math.sin(slant)
    if gun:
        lie = blows.norm(m @ PISTOL[0])
        thumb = blows.flat(m @ PISTOL[1], lie)
        thumb, hand = blows.norm(thumb), hand + m @ PISTOL[2]
    # The shoulder comes up and back behind a gun.
    neck = blows.NECK
    blows.NECK = neck + shift[:, None]
    arm = blows.Arm(1, many(hand), many(thumb), many(lie), np.broadcast_to(held, (n, len(held))), many(trunk))
    blows.NECK = neck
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


def read_hand(name):
    """A movement of the left hand alone, a moment for every sixtieth of a second."""
    scene = bpy.context.scene
    left, body = bpy.data.objects["Left Hand"], bpy.data.objects["Body"]
    begin, length = scene.frame_start, scene.frame_end - scene.frame_start
    share = lambda v: min(1.0, max(0.0, float(v)))
    moments = []
    for i in range(length + 1):
        scene.frame_set(begin + i)
        hand = left.matrix_world.to_3x3().normalized()
        moment = dict(left=flip(left.matrix_world.translation), leftThumb=flip(hand.col[2]), leftAlong=flip(hand.col[1]), leftFist=share(left["fist"]), leftSure=share(left["sure"]),
                      leftThumbOut=share(left["out"]), leftElbow=float(left["elbow"]), trunk=-body.matrix_world.to_euler().z / D)
        moments.append({k: dict(zip("xyz", (round(float(q), 4) for q in v))) if np.ndim(v) else round(float(v), 4) for k, v in moment.items()})
    marks = [round((m.frame - begin) / length, 4) for m in sorted(scene.timeline_markers, key=lambda m: m.frame)]
    at = np.array([[m["left"][k] for k in "xyz"] for m in moments])
    fast = np.linalg.norm(np.diff(at, axis=0), axis=1) * 60
    print(f"MOVES {name}: marks {marks}, fastest {fast.max():.1f} m/s at {fast.argmax()}")
    return dict(weapon=0, kind=KINDS[name.split("_")[1]], ready=1.0, marks=marks, moments=moments)


def export():
    out = []
    for file in sorted(f for f in os.listdir(FOLDER) if f.endswith(".blend")):
        name = file[:-6]
        kind = name.split("_")
        if KINDS[kind[1]] >= KINDS["drink"]:
            bpy.ops.wm.open_mainfile(filepath=os.path.join(FOLDER, file))
            out.append(read_hand(name))
            continue
        visual, solved = WEAPONS[kind[0]]
        bpy.ops.wm.open_mainfile(filepath=os.path.join(FOLDER, file))
        scene = bpy.context.scene
        weapon, left, body = (bpy.data.objects[n] for n in ("Weapon", "Left Hand", "Body"))
        begin, length = scene.frame_start, scene.frame_end - scene.frame_start
        hands, turns, trunks, stances, moments = [], [], [], [], []
        for i in range(MOMENTS + 1):
            at = begin + length * i / MOMENTS
            scene.frame_set(int(at), subframe=at - int(at))
            now = weapon.matrix_world.to_3x3().normalized()
            m = np.stack([flip(now.col[0]), flip(now.col[2]), flip(now.col[1])], -1)
            hands.append(flip(weapon.matrix_world.translation))
            turns.append(m)
            trunks.append(-body.matrix_world.to_euler().z / D)
            stances.append(min(1, max(0, body.get("stance", 0.0))))
            hand = left.matrix_world.to_3x3().normalized()
            moments.append(dict(left=flip(left.matrix_world.translation), leftThumb=flip(hand.col[2]), leftAlong=flip(hand.col[1]), leftFist=left["fist"], leftSure=min(1, max(0, left["sure"]))))
        gun = solved == "Pistol"
        rest = next(l for l in open(os.path.join(HERE, "Blows", "Guns.txt" if gun else solved + ".txt")) if l.startswith("idle " + solved if gun else "idle")).split()
        swivel, shift = (float(rest[9]), np.array([float(q) for q in rest[11:14]])) if gun else (float(rest[9]), np.zeros(3))
        elbow, joints = easiest(np.array(hands), np.array(turns), np.array(trunks), {MOMENTS if kind[1] == "draw" else 0: swivel}, gun, np.array(stances)[:, None] * shift, "Cutlass" if gun else solved)
        for i, moment in enumerate(moments):
            q = blows.quaternion(turns[i])
            moment.update(hand=hands[i], turn=q, trunk=trunks[i], elbow=elbow[i], stance=stances[i])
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
        for each in HANDS:
            if not os.path.exists(os.path.join(FOLDER, each + ".blend")):
                set_up_hand(each)
    if "export" in asked:
        export()
