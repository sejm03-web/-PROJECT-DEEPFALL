"""The people who come to live in the cave as it is mended (0.18.7), and the Gambler behind the iron gate (0.18.6).

blender --background --factory-startup --python survivors.py -- - [names]
"""
import copy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import townsfolk as T  # noqa: E402
from townsfolk import *  # noqa: E402,F403


def like(number, of, **changes):
    """Someone made as one of the seven are, with a face, colouring and hair of their own."""
    new = copy.deepcopy(H.PEOPLE[of])
    new.pop("scars", None)
    face = dict(new.get("face", {}))
    face.update(changes.pop("face", {}))
    new.update(changes)
    new["face"] = face
    H.PEOPLE[number] = new


like(21, 12, old=0.15, muscle=0.6, weight=0.35, skin="Skin", hair="HairRed", hairs=H.RED, shade=0x5a2814, style="crop", beard="short", creases=[], face={"head/head-square": 0.1, "nose/nose-width2-incr": 0.0, "chin/chin-width-incr": 0.0})
like(22, 14, old=0.35, muscle=0.5, weight=0.5, skin="SkinOlive", hair="HairBlack", hairs=H.BLACK, shade=0x1a1614, creases=[], face={"cheek/cheek-bones-incr": 0.4})
like(23, 13, old=0.75, muscle=0.5, weight=0.55, skin="SkinPale", hair="HairGrey", hairs=T.WHITE, shade=0x857f77, beard="full", face={"head/head-round": 0.0, "nose/nose-hump-incr": 0.5})
like(24, 11, old=0.3, muscle=0.45, weight=0.45, skin="SkinDark", hair="HairBlack", hairs=H.BLACK, shade=0x1a1614, freckles=0.0, folk={"african": 0.85, "caucasian": 0.15}, iris=(0x5a3a22, 0x24140a), face={"head/head-square": 0.0, "chin/chin-width-incr": 0.0})
like(25, 15, old=0.45, muscle=0.5, weight=0.6, skin="Skin", hair="HairGrey", hairs=H.GREY, shade=0x4a4744, beard="full", folk={"asian": 0.8, "caucasian": 0.2}, face={"head/head-rectangular": 0.0, "nose/nose-hump-incr": 0.0})
like(26, 11, old=0.12, muscle=0.4, weight=0.35, skin="SkinPale", hair="HairGrey", hairs=T.WHITE, shade=0x857f77, freckles=0.2, face={"head/head-square": 0.0, "chin/chin-width-incr": 0.0, "head/head-oval": 0.4})
like(27, 16, old=0.25, muscle=0.7, weight=0.45, hair="HairBlack", hairs=H.BLACK, shade=0x1a1614, creases=[], face={"head/head-rectangular": 0.1})
like(28, 14, old=0.95, muscle=0.3, weight=0.7, skin="SkinOlive", face={"head/head-round": 0.4})
like(29, 15, old=0.55, muscle=0.4, weight=0.2, skin="SkinOlive", hair="HairGrey", hairs=H.GREY, shade=0x4a4744, beard="moustache", face={"cheek/cheek-volume-decr": 0.6})


def shirt(piece, cloth="Linen", legs="Cloth", boots=0.30):
    put(piece, worn("Shirt"))
    sleeves(piece, cloth, 0.20, 0.50, 0.012)
    G.trousers(piece, legs, 0.10, 0.009)
    G.boot(piece, "Leather", boots, 0.011)


def coat(piece, cloth="Cloth", legs="Leather", long=0.80):
    G.arming_coat(piece, cloth, long, 0.60, 0.014, 0.6)
    G.trousers(piece, legs, 0.10, 0.009)
    G.boot(piece, "Leather", 0.32, 0.011)
    A.belt(piece, 1.030, 0.026)


def gown(piece, cloth="Cloth", seed=3):
    G.arming_coat(piece, cloth, 0.92, 0.45, 0.012, 0.0)
    robe(piece, cloth, ((1.050, 0.172, 0.136, 0.142), (0.90, 0.206, 0.164, 0.176), (0.60, 0.236, 0.200, 0.214), (0.30, 0.262, 0.230, 0.246), (0.10, 0.280, 0.250, 0.268)), folds=11, deep=0.05, ragged=0.05, seed=seed)
    G.boot(piece, "Leather", 0.20, 0.010)


def shawl(piece, cloth):
    A.throat(piece, cloth, ((1.530, 0.080, 0.072, 0.088), (1.485, 0.112, 0.100, 0.108), (1.445, 0.140, 0.112, 0.128)), 0.006)


def someone(name, number, wear, height, her=False, stoop=0, **size):
    build = (HerBuild if her else Build)({k: v for k, v in size.items()}, {"spine_04": 3 + stoop, "neck": 4 + stoop}, height)
    return lambda: person(name, number, wear, build, her=her)


def tam(p):
    shirt(p)
    strap(p, [(1.440, 58), (1.380, 38), (1.290, 14), (1.180, -14), (1.090, -44), (1.000, -76)], over=0.030, wide=0.015, guide="coat")


def iva(p):
    gown(p, "Cloth", 7)
    apron(p, "Linen", 1.36, 0.40, 56, "Linen", 0.03, 5, 40, 0.5)


def garrick(p):
    coat(p, "Wool", "Cloth")
    mantle(p, "Cloth")


def nell(p):
    gown(p, "RedWool", 5)
    shawl(p, "Linen")
    pouch(p, 60)


def corin(p):
    coat(p, "Cloth", "Leather", 0.72)
    apron(p, "Leather", 1.30, 0.55, 58, "Leather", 0.03, 4)


def wen(p):
    shirt(p, "Linen", "Leather", 0.38)
    shawl(p, "Wool")


def osric(p):
    coat(p, "Leather", "Cloth")
    pouch(p, -58)


def bettany(p):
    gown(p, "Wool", 9)
    shawl(p, "RedWool")


def gambler(p):
    G.arming_coat(p, "RedWool", 0.70, 0.60, 0.016, 1.0)
    A.skirt(p, "RedWool", 0.40, ((16, 170), (190, 344)), "Brass", 1.45, 0.006)
    G.trousers(p, "Cloth", 0.10, 0.009)
    G.boot(p, "Leather", 0.40, 0.012)
    wide_sleeves(p, "Linen", "Brass", 0.30, 0.5)
    A.throat(p, "Cloth", ((1.560, 0.070, 0.066, 0.084), (1.520, 0.086, 0.082, 0.092), (1.480, 0.094, 0.090, 0.098), (1.455, 0.090, 0.080, 0.094)), 0.007)
    A.belt(p, 1.030, 0.034)
    pouch(p, 52, 0.985, (0.07, 0.08, 0.045))
    pouch(p, -48, 0.985, (0.09, 0.09, 0.045), "Cloth")
    tricorne(HAT, "Leather", "Brass")


T.EVERYONE_HERE = {
    "Tam": someone("Tam", 21, tam, 1.78),
    "Iva": someone("Iva", 22, iva, 1.68, True),
    "Garrick": someone("Garrick", 23, garrick, 1.74, stoop=5),
    "Nell": someone("Nell", 24, nell, 1.70, True),
    "Corin": someone("Corin", 25, corin, 1.72, spine_01=(1.08, 1, 1.12), spine_02=(1.08, 1, 1.14)),
    "Wen": someone("Wen", 26, wen, 1.73, True),
    "Osric": someone("Osric", 27, osric, 1.86),
    "Bettany": someone("Bettany", 28, bettany, 1.60, True, stoop=7),
    "Gambler": someone("Gambler", 29, gambler, 1.83, spine_01=(0.94, 1, 0.94), spine_02=(0.94, 1, 0.94)),
}

if __name__ == "__main__" or any(a.endswith("survivors.py") for a in sys.argv):
    asked = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name in asked[1:] or list(T.EVERYONE_HERE):
        done, _ = write_person(*T.EVERYONE_HERE[name]())
        print("PEOPLE", name, [(p.name, len(p.faces)) for p in done])
