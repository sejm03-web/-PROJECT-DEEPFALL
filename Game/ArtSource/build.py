"""A woman's build (0.12.3): the same skeleton but for narrower shoulders, and everything made for the men drawn in to her shape."""
import copy

import numpy as np

SPINE = -0.04
SHOULDER = 0.036  # how much closer in her arms begin
MARK = " F"

# Up the body (as modelled, before anyone is drawn out to full height): how wide she is, and how deep before and behind, against the men.
UP = (0.76, 0.86, 0.92, 0.985, 1.06, 1.15, 1.25, 1.33, 1.40, 1.45, 1.54, 1.60)
WIDE = (1.00, 1.00, 0.99, 0.94, 0.83, 0.77, 0.79, 0.80, 0.80, 0.74, 0.68, 0.88)
FRONT = (0.98, 0.95, 0.91, 0.85, 0.81, 0.79, 0.82, 0.83, 0.82, 0.79, 0.80, 0.94)
BACK = (1.00, 1.03, 1.00, 0.91, 0.82, 0.77, 0.76, 0.76, 0.79, 0.77, 0.76, 0.90)
# Out along the arm, and down the leg: how thick.
ARM = ((0.16, 0.76), (0.24, 0.73), (0.36, 0.74), (0.50, 0.79), (0.60, 0.82), (0.78, 0.86), (0.84, 0.90), (1.10, 0.90))
LEG = ((0.00, 0.88), (0.10, 0.86), (0.30, 0.87), (0.455, 0.88), (0.65, 0.98), (0.80, 1.01))


def step(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def drawn(points, bust=0.040):
    """Where each place on a man's body, or on what he wears, is on hers."""
    p = np.array(points, float)
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2] - SPINE
    side = np.where(p[:, 0] < 0, -1.0, 1.0)

    trunk = np.stack([x * np.interp(y, UP, WIDE), y, z * np.where(z > 0, np.interp(y, UP, FRONT), np.interp(y, UP, BACK))], 1)
    out = np.exp(-((trunk[:, 0] - 0.060) / 0.044) ** 2 - ((y - 1.268) / 0.048) ** 2) * step(z, 0.0, 0.06)
    trunk[:, 2] += bust * out

    thick = np.interp(x, *zip(*ARM))
    arm = np.stack([x - SHOULDER, 1.385 + (y - 1.385) * thick, -0.006 + (z + 0.006) * thick], 1)

    axis = np.interp(y, (0.0, 0.095, 0.455, 0.835), (0.114, 0.110, 0.106, 0.098))
    thick = np.interp(y, *zip(*LEG))
    leg = np.stack([axis + (x - axis) * thick, y, z * thick], 1)

    an_arm = (step(x, 0.13, 0.235) * step(y, 1.18, 1.30))[:, None]
    a_leg = (1 - step(y, 0.76, 0.88))[:, None]
    made = trunk * (1 - an_arm) + arm * an_arm
    made = made * (1 - a_leg) + leg * a_leg

    # A smaller head, on a shorter neck.
    head = step(y, 1.545, 1.60)[:, None]
    small = np.stack([x, y - 1.56, z - 0.015], 1) * 0.945 + (0, 1.546, 0.015)
    made = made * (1 - head) + small * head
    return np.stack([made[:, 0] * side, made[:, 1], made[:, 2] + SPINE], 1)


def trimmed(points):
    """Her breeches are cut closer down the thigh."""
    p = np.array(points, float)
    x, y = np.abs(p[:, 0]), p[:, 1]
    near = 1 - 0.13 * (1 - step(y, 0.60, 0.78))
    p[:, 0] = np.where(p[:, 0] < 0, -1, 1) * (0.100 + (x - 0.100) * near)
    p[:, 2] = SPINE + (p[:, 2] - SPINE) * near
    return p


def hers(piece, bust=0.040):
    """A copy of a piece, cut for her."""
    made = copy.deepcopy(piece)
    made.name += MARK
    made.points = drawn(trimmed(made.points) if piece.name == "Breeches" else made.points, bust).tolist()
    return made
