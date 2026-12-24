"""
How guns are held (0.15.1): the arm behind each gun at rest and at the eye, with every joint easy.

    blender -b --factory-startup -P gunhold.py

A person shooting stands side on and brings their head down to the gun, so the shoulders are nearer the eyes than when
they stand straight, the right one drawn back and the left one forward. That is what lets the forearm lie in line behind the
gun and the wrist stay straight. This finds how far each shoulder moves and where each elbow goes, and writes
Blows/Guns.txt, which BlowBaker puts into the game. The arm is the one in blows.py.
"""
import itertools
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.argv = sys.argv[:1]
import blows  # noqa: E402
from blows import D, Arm, basis, norm, over  # noqa: E402

# The way the fingers and thumb go on each kind of grip, and where the palm is: as HandHold.
PISTOL = (-.17, -.19, .97), (.08, .98, .20), (0, -.022, -.0435)
STOCK = (-.14, -.38, .91), (.03, .92, .39), (0, -.024, -.042)
# Under the wood, palm up, and slantwise across it as the forearm comes in from the side.
UNDER = (.74, .13, .66), (-.67, -.08, .74), (0, -.02, 0)

# Name, then for rest and for the eye: where the line of the gun starts, how it is turned, how far out it is held.
GUNS = {
    "Pistol": (PISTOL, 0.0, ((.20, -.17), -6, 4, .44), ((0, -.10), 0, 0, .50)),
    "Musket": (STOCK, .25, ((.15, -.23), -12, -8, .38), ((0, -.11), 0, 0, .36)),
    "Blunderbuss": (STOCK, .24, ((.15, -.23), -12, -8, .38), ((.01, -.13), 0, 0, .36)),
}


def arm(side, turn, hand, fingers, thumb, shift, clear):
    """The easiest elbow for a hand, with the shoulder moved."""
    f = norm(turn @ np.array(fingers))
    t = turn @ np.array(thumb)
    t = norm(t - f * (t @ f))
    swivel = np.arange(-110, 111, 2.5)
    many = (len(swivel), 3)
    neck = blows.NECK.copy()
    blows.NECK[:] = neck + np.array(shift)
    a = Arm(side, np.broadcast_to(hand, many), np.broadcast_to(t, many), np.broadcast_to(f, many), swivel, np.zeros(len(swivel)))
    blows.NECK[:] = neck
    cost = (a.flex / 30) ** 2 + ((a.aside - 5) / 18) ** 2 + (a.turned / 50) ** 2 + (a.rolled / 60) ** 2
    cost = cost + (a.over / .01) ** 2 + (over(a.opened, 145) / 8) ** 2 + (over(95 - a.opened, 0) / 15) ** 2
    # Nor may an elbow come up by the eyes, where its sleeve would fill the view.
    near = np.minimum(np.linalg.norm(a.elbow, axis=-1), np.linalg.norm(a.elbow * 0.65 + a.wrist * 0.35, axis=-1))
    cost = cost + (over(clear - near, 0) / 0.03) ** 2
    i = int(np.argmin(cost))
    return cost[i], swivel[i], f"at {np.round(a.elbow[i], 2)} elbow {a.opened[i]:.0f} flex {a.flex[i]:.0f} aside {a.aside[i]:.0f} turn {a.turned[i]:.0f}"


def best(side, turn, hand, hold, clear):
    ups = (0, .04, .08, .12, .16, .2, .24)
    backs = (-.22, -.18, -.14, -.1, -.05, 0) if side > 0 else (-.05, 0, .05, .1, .15)
    found = None
    for up, back, wide in itertools.product(ups, backs, (-.05, -.02, 0, .03)):
        shift = (side * wide, up, back)
        cost, swivel, said = arm(side, turn, hand + turn @ np.array(hold[2]), hold[0], hold[1], shift, clear)
        cost += up * 3 + abs(back) * 2 + abs(wide) * 5
        if found is None or cost < found[0]:
            found = cost, swivel, shift, said
    return found


lines = []
for name, (hold, support, *poses) in GUNS.items():
    for when, ((x, y), yaw, pitch, out) in zip(("idle", "guard"), poses):
        turn = np.stack([basis(yaw, pitch, 0.0)[i] for i in range(3)], -1)
        hand = np.array([x, y, 0.0]) + turn[:, 2] * out
        # A stock against the shoulder brings the elbow nearer than a pistol held out does.
        clear = 0.2 if support else 0.29
        right = best(1, turn, hand, hold, clear)
        left = best(-1, turn, hand + turn[:, 2] * support, UNDER, 0.2) if support else (0, 0.0, (0, 0, 0), "free")
        print(f"GUN {name} {when}: right {right[0]:.1f} swivel {right[1]:.0f} shift {right[2]} {right[3]} | left {left[0]:.1f} swivel {left[1]:.0f} shift {left[2]} {left[3]}")
        numbers = [*hand, yaw, pitch, out, support, right[1], left[1], *right[2], *left[2]]
        lines.append(f"{when} {name} " + " ".join(f"{v:.4f}" for v in numbers))
open(os.environ.get("GUNS") or os.path.join(HERE, "Blows", "Guns.txt"), "w", newline="\n").write("\n".join(lines) + "\n")
