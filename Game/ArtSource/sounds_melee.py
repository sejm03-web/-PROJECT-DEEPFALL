# The dagger, club, war hammer and fists, approved by the owner on 25 December 2026. Run last by sounds.py; the tools are
# sounds_cutlass.py's. Only real recordings: no tones, no air made from noise, no voices.
#   Dagger, "Small bare blade": real daggers, quick and light, with a short ting. A backstab goes in to the hilt and comes out again.
#   Club, "Dead wood": a dull, close knock of timber. War hammer, "Dull iron": the deepest, its iron kept short.
#   Fists, "Bare knuckles": a dry, close smack.
# Every weapon has the cutlass's 22 sounds, by the same names (SoundChoice.Melee).
DAGGERS = ['dagger norse sword blade on blade.wav', 'dagger axe blade on blade.wav', 'dagger spear blade on blade.wav', 'dagger katana blade on blade.wav']
HAFT, SPEAR, BLADEHAFT, HAFTBLADE = 'axe spear haft on haft.wav', 'mace spear haft.wav', 'axe spear blade on haft.wav', 'axe sabre haft on blade.wav'
PULLED = ['knife-unsheathe-02', 'knife-unsheathe-04', 'knife-unsheathe-03']
WETS = ['mud_18', 'mud_16', 'mud_09']
KNOCK_ON = ['bfh1_wood_hit_01', 'bfh1_wood_hit_03', 'sfx100v2_wood_hit_02', 'sfx100v2_wood_hit_03']   # the hard face of the wood
WEIGHT = ['bfh1_wood_hit_02', 'sfx100v2_wood_hit_01']                                                  # what is behind it
HAMMERS = ['metal-hammer-hit-02', 'metal-hammer-hit-01']
BODIES = ['thwack-02', 'thwack-06', 'thwack-05', 'thwack-07']
CRACKS = ['bfh1_wood_breaking_03', 'bfh1_wood_breaking_04', 'bfh1_breaking_02', 'bfh1_breaking_03', 'bfh1_wood_breaking_01']
TAKES = dict(Draw=3, PutAway=3, Swing=7, SwingHeavy=5, Counter=4, Hit=7, HitHard=5, HitArmour=5, HitArmourHard=4, HitBone=5, HitBoneHard=4, HitWood=4, HitWall=4,
             Kill=4, KillBone=3, KillArmour=3, GuardUp=3, GuardFails=3, Block=7, BlockTired=4, GuardBreak=3, PerfectBlock=3, Backstab=4)

of = lambda names, i: names[i % len(names)]


def prompt(d):
    """Some recordings swell before they strike. Those begin just before their loudest moment, so none lands late."""
    e, w = envelope(d, 110)
    return early(d, 0.012, 0.004) if int(np.argmax(e)) * w > 0.02 * R else d


v = lambda i: varied(i, 4, 0.05)       # a second time round four recordings, a little deeper
pair = lambda i: varied(i, 2, 0.045)   # and round two
clink = lambda i, seconds, by=1.0, low=700, high=12000: blow(of(DAGGERS, i), i // 4 + i % 3, seconds, by, low, high)
gore = lambda i, s, by, high=3800: piece(of(WETS, i), s, by, high=high)
chip = lambda i, by: piece('bfh1_wood_hit_0' + str(i % 3 + 1), 0.08, by, 500, 9000)
body = lambda i, s, by, low=60, high=4500: prompt(piece(of(BODIES, i), s, by * v(i), low, high))
wood = lambda i, s, by, low=90, high=3200: piece(of(KNOCK_ON, i), s, by * v(i), low, high)
timber = lambda i, s, by, low=45, high=1100: (prompt if i > 1 else (lambda d: d))(piece(of(WEIGHT, i), s, by * pair(i), low, high))
tock = lambda i, s, by=0.9975: blow(HAFT, i, s, by, 500, 5000)
rustle = lambda i, s, by, low=300, high=4500: piece('cloth', s, by + 0.06 * (i % 3), low, high)
heavy_cloth = lambda i, s, by, low=130, high=3000: piece('cloth-heavy', s, by + 0.04 * (i % 3), low, high)
leather_ = lambda i, s, by: creak((8, 5, 11)[i % 3], s, by)
tired_hand = lambda i, s, by: creak((11, 14, 9, 13)[i % 4], s, by)
giving = lambda i, s, by: creak((12, 13, 9)[i % 3], s, by)
stone = lambda i: piece('item_stone_0' + str(i % 4 + 1), 0.14, 1.0 + 0.04 * i, 300, 8000)


def snap(n, seconds, by, low, high):
    """Beginning just before its loudest moment, so the crack comes with the blow."""
    return cut(early(piece(n, 0.5, by, low, high), 0.006, 0.004), seconds, fade=seconds * 0.5)


cracked = lambda i, s, by, low, high: snap(of(CRACKS, i), s, by, low, high)


def out_again(i, seconds, by):
    """The blade coming free: a short pull of steel, swelling to its end."""
    return swell(piece(of(PULLED, i), seconds, by, 900, 11000), (0, 0.15), (seconds * 0.75, 1), (seconds - 0.005, 0))


def iron_(i, seconds, by, low=110, high=2600):
    """A real hammer's blow, its ring drawn in to this length."""
    d = piece(of(HAMMERS, i), seconds * 0.7, by * pair(i), low, high)
    return d * np.cos(np.linspace(0, np.pi / 2, len(d))) ** 1.5


def sung(i, by):
    """The enemy's steel left singing, whatever stopped it, for as long as the counter can be made (CounterRules.Window)."""
    return swell(twang((17, 9, 11)[i % 3], 0.95, by), (0, 1), (0.6, 0.8), (0.8, 0), (0.95, 0))


def begun(d):
    """From silence, so that no take starts with a tick."""
    d[:44] *= np.linspace(0, 1, 44)
    return d


def weapon(name, louder, levels={}, **sounds):
    usual = dict(Draw=-21, PutAway=-26, Swing=-20, SwingHeavy=-17.5, Counter=-17.5, Hit=-14.5, HitHard=-12.5, HitArmour=-14.5, HitArmourHard=-12.5, HitBone=-14.5, HitBoneHard=-12.5,
                 HitWood=-14.5, HitWall=-15.5, Kill=-12.5, KillBone=-12.5, KillArmour=-12.5, GuardUp=-31, GuardFails=-28, Block=-15.5, BlockTired=-15.5, GuardBreak=-12.5, PerfectBlock=-14)
    for part, make in sounds.items():
        save(name + part, [lambda i=i, make=make: begun(mix(*make(i))) for i in range(TAKES[part])], levels[part] if part in levels else usual[part] + louder)


def swish(i, n, seconds, by, low, high, peak, *fade):
    d = early(piece(STEEL_AIR[(i + n) % 5], seconds, by * varied(i, 5, 0.05), low, high), peak, 0.02 if n != 1 else 0.03)
    return swell(d, *fade) if fade else d


weapon('Dagger', 0, dict(Draw=-22, PutAway=-27, Swing=-21.5, SwingHeavy=-19, Counter=-19, Hit=-16.5, HitHard=-14.5, HitArmour=-16.5, HitArmourHard=-14.5, HitBone=-16.5, HitBoneHard=-14.5, HitWood=-16.5,
                         HitWall=-17.5, Kill=-14.5, KillBone=-14.5, KillArmour=-14.5, GuardUp=-32.5, Block=-17.5, BlockTired=-17.5, GuardFails=-29.5, GuardBreak=-14.5, PerfectBlock=-15, Backstab=-13.5),
       Draw=lambda i: ((swell(along_wood((2, 3, 4)[i], 0.15, 0.92, 700, 11000, (0.06, 0.12, 0.09)[i]), (0, 0.2), (0.1, 1), (0.15, 0.3)), -23, 0.04), (early(piece(of(PULLED, i), 0.2, 0.98, 600), 0.14, 0.02), -21, 0), (sing(A(i), 0.32, 0.9, 0.02, 0.12), -25, 0.14)),
       PutAway=lambda i: ((piece('knife-sheathe-0' + '513'[i], 0.19, 0.98, 500, 10000), -21, 0), (piece('seax-sheathe-01', 0.09, 0.95, 150, 6000), -25, 0.13)),
       Swing=lambda i: ((swish(i, 0, 0.22, 1.0, 900, 12000, 0.05), -19, 0), (lash(i, 0.05, 0.17, 0.78, 600, 7000), -25, 0), (sing(K(i), 0.2, 0.85, 0.02, 0.08), -29, 0.03)),
       SwingHeavy=lambda i: ((swish(i, 1, 0.32, 1.2, 600, 10500, 0.07, (0, 1), (0.09, 1), (0.17, 0.3), (0.3, 0)), -18, 0), (lash(i + 2, 0.065, 0.26, 0.95, 350, 5500), -22, 0), (sing(A(i + 1), 0.32, 0.95, 0.04, 0.12), -27, 0.03)),
       Counter=lambda i: ((swish(i, 2, 0.27, 1.08, 700, 11000, 0.06, (0, 1), (0.075, 1), (0.14, 0.3), (0.26, 0)), -18, 0), (lash(i, 0.055, 0.22, 0.86, 450, 6000), -22, 0), (sing(A(i + 2), 0.28, 0.9, 0.03, 0.1), -26, 0.03)),
       Hit=lambda i: ((piece(of(CUTS, i), 0.12, 0.95 * v(i), 180), -17, 0), (piece(of(FLESH, i), 0.11, 0.95 * v(i), 200, 7000), -18, 0), (clink(i, 0.05, 1.0, 1800), -27, 0), (twang(K(i), 0.2, 0.88), -21, 0.003)),
       HitHard=lambda i: ((piece(of(CUTS, i + 1), 0.16, 1.05 * v(i), 140), -15, 0), (piece(of(FLESH, i + 1), 0.16, 1.12 * v(i), 150, 6000), -15, 0), (gore(i, 0.16, 1.1, 4500), -24, 0.03), (twang(A(i), 0.32, 0.95), -19, 0.003)),
       # In to the hilt, and out again: no other blow has two halves.
       Backstab=lambda i: ((piece(of(CUTS, i), 0.2, 1.2 * v(i), 90), -16, 0), (piece(of(FLESH, i + 2), 0.2, 1.4 * v(i), 90, 4800), -13, 0), (gore(i, 0.22, 1.25, 4200), -21, 0.04), (out_again(i, 0.2, 1.05), -22, 0.17), (twang((17, 9, 11, 6)[i], 0.55, 0.95), -19, 0.345)),
       HitArmour=lambda i: ((clink(i, 0.22, 1.05, 450), -15, 0), (blow('mace dagger blade.wav', i, 0.16, 1.05, 300, 9000), -18, 0), (piece('sword-thermos-scrape-0' + str(i % 4 + 1), 0.12, 0.9, 900, 9000), -25, 0.02), (twang(K(i), 0.26, 0.9), -22, 0.004)),
       HitArmourHard=lambda i: ((clink(i + 1, 0.28, 1.18, 350), -15, 0), (blow('mace dagger blade.wav', i + 2, 0.22, 1.2, 220, 8500), -16, 0), (piece('sword-thermos-scrape-0' + str(i % 4 + 1), 0.18, 1.0, 800, 9000), -24, 0.02), (twang(A(i), 0.36, 0.98), -21, 0.004)),
       HitBone=lambda i: ((cracked(i, 0.12, 0.88, 400, 9000), -16, 0), (chip(i, 0.95), -21, 0.02), (twang(K(i + 1), 0.2, 0.88), -21, 0.003)),
       HitBoneHard=lambda i: ((cracked(i, 0.18, 1.05, 280, 8000), -15, 0), (chip(i + 1, 1.05), -20, 0.035), (twang(A(i), 0.32, 0.95), -19, 0.003)),
       HitWood=lambda i: ((prompt(piece('bfh1_wood_hit_0' + str(i % 3 + 1), 0.16, 0.85 * v(i), 220, 7000)), -16, 0), (clink(i, 0.05, 1.0, 1500), -24, 0), (twang(K(i), 0.22, 0.95), -20, 0.003)),
       HitWall=lambda i: ((clink(i, 0.22, 0.98, 500), -15, 0), (stone(i), -20, 0), (piece('sword-thermos-scrape-0' + str(i % 4 + 1), 0.13, 0.95, 800, 9000), -23, 0.02), (twang(K(i), 0.28, 0.9), -21, 0.004)),
       Kill=lambda i: ((piece(of(CUTS, i), 0.2, 1.12, 110), -15, 0), (piece(of(FLESH, i + 2), 0.2, 1.25, 110, 5500), -14.5, 0), (gore(i, 0.2, 1.15, 4200), -23, 0.08), (twang((17, 9, 6, 11)[i], 0.65, 1.0), -18, 0.003)),
       KillBone=lambda i: ((cracked(i + 2, 0.24, 1.15, 220, 7500), -14, 0), (chip(i, 1.05), -19, 0.04), (chip(i + 1, 1.15), -22, 0.11), (twang((17, 9, 6)[i], 0.65, 1.0), -18, 0.003)),
       KillArmour=lambda i: ((clink(i + 2, 0.3, 1.2, 300), -15, 0), (blow('mace dagger blade.wav', i + 3, 0.26, 1.25, 200, 8000), -15, 0), (piece(of(FLESH, i), 0.18, 1.2, 120, 5000), -17, 0.012), (twang((9, 17, 11)[i], 0.65, 1.02), -18, 0.004)),
       GuardUp=lambda i: ((leather_(i, 0.1, 0.9), -29, 0), (twang(K(i), 0.13, 0.88), -30, 0.05)),
       GuardFails=lambda i: ((giving(i, 0.17, 0.95), -27, 0), (piece('sword-thermos-scrape-04', 0.17, 0.95 + 0.05 * i, 800, 9000), -29, 0.03)),
       Block=lambda i: ((clink(i, 0.24, 1.0, 400), -15, 0), (struck(K(i), 0.25, 0.92 * v(i), 500), -19, 0), (twang(K(i), 0.34, 0.9 * v(i)), -20, 0.006)),
       BlockTired=lambda i: ((clink(i, 0.1, 1.1, 350, 8000), -15, 0), (clink(i + 1, 0.07, 1.1, 600, 8000), -19, 0.045), (clink(i + 2, 0.07, 1.15, 600, 8000), -21, 0.095), (tired_hand(i, 0.16, 1.0), -26, 0.03)),
       GuardBreak=lambda i: ((clink(i, 0.3, 1.15, 250), -13, 0), (blow('mace dagger blade.wav', i + 1, 0.3, 1.15, 180, 9000), -15, 0.006), (struck((35, 36, 18)[i], 0.35, 1.0, 400), -18, 0.01), (piece('sword-thermos-scrape-04', 0.22, 1.0, 600, 8000), -23, 0.05)),
       PerfectBlock=lambda i: ((clink(i, 0.3, 0.95, 400), -15, 0), (struck((17, 9, 11)[i], 0.5, 0.86, 400), -15, 0), (sung(i, 0.86), -18, 0.008)))

weapon('Club', 0,
       Draw=lambda i: ((piece(('seax-unsheathe-01', 'seax-unsheathe-03')[i % 2], 0.26, 1.15, 120, 4200), -22, 0), (wood(i, 0.1, 0.95, 120, 2400), -24, 0.2), (leather_(i, 0.14, 1.2), -28, 0.18)),
       PutAway=lambda i: ((creak((5, 8, 11)[i], 0.2, 1.2), -25, 0), (wood(i + 1, 0.09, 1.045, 100, 2000), -24, 0.13)),
       Swing=lambda i: ((lash(i, 0.1, 0.32, 1.425 * varied(i, 6, 0.07), 130, 2600), -19, 0), (lash(i + 3, 0.12, 0.3, 1.995, 70, 900), -22, 0)),
       SwingHeavy=lambda i: ((lash(i + 2, 0.12, 0.44, 1.7575, 90, 2000), -17, 0), (lash(i, 0.14, 0.42, 2.375, 55, 700), -19, 0)),
       Counter=lambda i: ((lash(i + 1, 0.1, 0.36, 1.5675, 110, 2300), -17, 0), (lash(i + 4, 0.12, 0.34, 2.185, 60, 800), -20, 0)),
       Hit=lambda i: ((body(i, 0.18, 1.235), -16, 0), (wood(i, 0.14, 0.95), -13.5, 0), (tock(i, 0.06), -21, 0), (timber(i, 0.18, 0.95), -21.5, 0)),
       HitHard=lambda i: ((body(i + 1, 0.26, 1.5675, 50, 3800), -14, 0), (wood(i + 1, 0.18, 1.14), -14.5, 0), (timber(i, 0.28, 1.0925), -17.5, 0), (tock(i + 1, 0.08, 1.147), -20, 0), (cracked(i, 0.1, 1.3, 300, 5000), -26, 0.004)),
       HitArmour=lambda i: ((wood(i, 0.18, 0.95, 100, 4000), -13.5, 0), (blow(SPEAR, i, 0.16, 1.1875, 300, 5500), -18, 0), (piece('bfh1_metal_hit_04', 0.24, 1.14 * v(i), 90, 4200), -18, 0.002), (timber(i, 0.2, 0.9975), -21.5, 0)),
       HitArmourHard=lambda i: ((wood(i + 1, 0.22, 1.12, 90, 3800), -13.5, 0), (blow(SPEAR, i + 1, 0.2, 1.35, 250, 5000), -17, 0), (piece('bfh1_metal_hit_04', 0.3, 1.35 * v(i), 80, 4000), -16, 0.002), (timber(i, 0.28, 1.15), -17, 0)),
       HitBone=lambda i: ((cracked(i, 0.16, 1.064, 250, 6500), -16, 0), (wood(i, 0.14, 0.95), -14.5, 0), (timber(i, 0.18, 0.95), -21.5, 0), (chip(i, 1.2), -23, 0.05)),
       HitBoneHard=lambda i: ((cracked(i, 0.24, 1.25, 200, 6000), -14, 0), (wood(i + 1, 0.18, 1.12), -15, 0), (timber(i, 0.26, 1.08), -18, 0), (chip(i, 1.25), -21, 0.05), (chip(i + 1, 1.35), -24, 0.1)),
       HitWood=lambda i: ((wood(i, 0.18, 0.95, 100, 4000), -14, 0), (tock(i, 0.12), -17, 0), (timber(i, 0.22, 1.05), -17, 0)),
       HitWall=lambda i: ((wood(i, 0.13, 0.9, 120, 4500), -14, 0), (tock(i + 2, 0.08), -19, 0), (stone(i), -20, 0)),
       Kill=lambda i: ((body(i + 2, 0.3, 1.6625, 45, 3600), -14, 0), (cracked(i + 1, 0.24, 1.2825, 200, 5500), -17, 0.004), (timber(i, 0.32, 1.1875), -16, 0), (gore(i, 0.22, 1.3), -23, 0.09)),
       KillBone=lambda i: ((cracked(i + 1, 0.32, 1.4, 150, 5500), -13.5, 0), (wood(i, 0.2, 1.15), -16, 0), (timber(i, 0.32, 1.1875), -16, 0), (chip(i, 1.3), -20, 0.06), (chip(i + 1, 1.4), -22, 0.13)),
       KillArmour=lambda i: ((wood(i + 2, 0.24, 1.18, 80, 3600), -14.5, 0), (piece('bfh1_metal_hit_04', 0.34, 1.45, 70, 3800), -15.5, 0.002), (body(i, 0.28, 1.6, 45, 3400), -16, 0.01), (timber(i, 0.32, 1.1875), -16, 0)),
       GuardUp=lambda i: ((leather_(i, 0.13, 1.2), -29, 0), (wood(i, 0.07, 1.14, 120, 1800), -30, 0.07)),
       GuardFails=lambda i: ((giving(i, 0.22, 1.2), -27, 0), (wood(i, 0.08, 1.33, 90, 1500), -29, 0.14)),
       Block=lambda i: ((blow((BLADEHAFT, HAFT)[i % 2], i, 0.24, 1.14, 250, 6000), -16, 0), (wood(i, 0.18, 0.95), -13.5, 0), (timber(i, 0.2, 0.95), -20.5, 0)),
       BlockTired=lambda i: ((wood(i, 0.14, 1.1875, 90, 2400), -15, 0), (blow(HAFT, i, 0.1, 1.425, 250, 3500), -19, 0.06), (blow(HAFT, i + 1, 0.1, 1.52, 250, 3200), -21, 0.13), (tired_hand(i, 0.22, 1.1), -25, 0.03)),
       GuardBreak=lambda i: ((cracked(i, 0.34, 1.33, 150, 5500), -14, 0), (timber(i, 0.34, 1.235), -13, 0), (blow(HAFT, i, 0.26, 1.425, 200, 5000), -17, 0.01)),
       PerfectBlock=lambda i: ((blow(HAFT, i, 0.26, 0.95, 300, 7000), -14, 0), (wood(i, 0.18, 0.9025), -13.5, 0), (timber(i, 0.2, 0.95), -20.5, 0), (sung(i, 1.45), -23, 0.008)))

fall = lambda i, s, by, high=900: piece('bfh1_hit_02', s, by + 0.05 * (i % 3), 35, high)
weapon('Hammer', 1,
       Draw=lambda i: ((creak((5, 8, 11)[i], 0.24, 1.35), -23, 0), (iron_(i, 0.18, 1.5, 120, 1500), -27, 0.2), (wood(i, 0.1, 1.35, 90, 1600), -23, 0.27)),
       PutAway=lambda i: ((leather_(i, 0.22, 1.35), -25, 0), (iron_(i + 1, 0.16, 1.6, 100, 1300), -27, 0.18)),
       Swing=lambda i: ((lash(i, 0.12, 0.42, 2.1 * varied(i, 6, 0.06), 80, 1700), -18, 0), (lash(i + 3, 0.14, 0.42, 2.9, 45, 600), -19, 0)),
       SwingHeavy=lambda i: ((lash(i + 2, 0.14, 0.54, 2.5, 65, 1400), -17, 0), (lash(i, 0.16, 0.54, 3.4, 40, 450), -17, 0)),
       Counter=lambda i: ((lash(i + 1, 0.12, 0.46, 2.25, 75, 1600), -17, 0), (lash(i + 4, 0.14, 0.46, 3.1, 45, 520), -18, 0)),
       Hit=lambda i: ((body(i, 0.26, 2.1, 38, 2200), -15, 0), (fall(i, 0.26, 1.12), -13.5, 0), (iron_(i, 0.2, 1.6, 90, 2000), -23, 0)),
       HitHard=lambda i: ((body(i + 1, 0.34, 2.2, 38, 2600), -13, 0), (fall(i, 0.4, 1.3), -13, 0), (iron_(i, 0.32, 1.65, 90, 2300), -21, 0), (gore(i, 0.24, 1.5), -24, 0.05)),
       # It goes through plate: the clang gives way under the blow.
       HitArmour=lambda i: ((iron_(i, 0.34, 1.2, 120, 4200), -15.5, 0), (piece('bfh1_metal_hit_05', 0.3, 1.25 * pair(i), 50, 3500), -14, 0), (piece('bfh1_metal_hit_03', 0.24, 1.35 * pair(i), 150, 5000), -20, 0.03), (timber(i, 0.26, 1.35, 38, 800), -16, 0)),
       HitArmourHard=lambda i: ((iron_(i + 1, 0.42, 1.4, 100, 3800), -15.5, 0), (piece('bfh1_metal_hit_05', 0.36, 1.45 * pair(i), 40, 3200), -13, 0), (piece('bfh1_metal_hit_03', 0.3, 1.55 * pair(i), 130, 4500), -21, 0.035), (prompt(fall(i, 0.36, 1.3)), -15, 0)),
       HitBone=lambda i: ((cracked(i, 0.24, 1.4, 150, 5500), -15, 0), (timber(i, 0.28, 1.4, 38, 800), -14, 0), (iron_(i, 0.2, 1.45), -24, 0), (chip(i, 1.4), -23, 0.07)),
       HitBoneHard=lambda i: ((cracked(i + 1, 0.32, 1.6, 130, 5000), -14, 0), (prompt(fall(i, 0.36, 1.25)), -13, 0), (iron_(i, 0.28, 1.6), -23, 0), (chip(i, 1.45), -25, 0.07), (chip(i + 1, 1.55), -27, 0.14)),
       HitWood=lambda i: ((prompt(wood(i, 0.22, 1.35, 70, 2800)), -14, 0), (prompt(timber(i, 0.3, 1.35, 38, 900)), -13, 0), (iron_(i, 0.18, 1.5), -22, 0)),
       HitWall=lambda i: ((iron_(i, 0.3, 1.15, 130, 4500), -15, 0), (stone(i), -17, 0), (prompt(timber(i, 0.24, 1.3, 40, 800)), -15, 0), (piece('bfh1_rock_falling_0' + str(4 + i % 4), 0.35, 1.0), -27, 0.06)),
       Kill=lambda i: ((body(i + 2, 0.4, 2.35, 35, 2500), -13, 0), (fall(i, 0.45, 1.45, 800), -13, 0), (cracked(i + 1, 0.3, 1.6, 120, 4500), -17, 0.006), (iron_(i, 0.4, 1.8, 80, 2000), -22, 0), (gore(i, 0.26, 1.5), -22, 0.1)),
       KillBone=lambda i: ((cracked(i, 0.4, 1.75, 110, 4800), -13, 0), (fall(i, 0.45, 1.45, 800), -13, 0), (iron_(i, 0.36, 1.75, 80, 2000), -22, 0), (chip(i, 1.5), -20, 0.08), (chip(i + 1, 1.6), -22, 0.16)),
       KillArmour=lambda i: ((iron_(i, 0.46, 1.5, 90, 3600), -16, 0), (piece('bfh1_metal_hit_05', 0.42, 1.6 * pair(i), 36, 3000), -13, 0), (piece('bfh1_metal_hit_03', 0.34, 1.7 * pair(i), 120, 4200), -21, 0.045), (prompt(fall(i, 0.45, 1.45, 800)), -13.5, 0), (piece('chainmail2', 0.3, 1.2 + 0.08 * i, 180, 5000), -25, 0.12)),
       GuardUp=lambda i: ((leather_(i, 0.16, 1.35), -29, 0), (iron_(i, 0.12, 1.6, 110, 1300), -34, 0.1)),
       GuardFails=lambda i: ((giving(i, 0.24, 1.35), -27, 0), (iron_(i, 0.14, 1.8, 90, 1100), -32, 0.16)),
       Block=lambda i: ((blow(HAFTBLADE, i, 0.26, 1.45, 200, 5000), -17, 0), (iron_(i, 0.3, 1.3, 120, 3600), -17.5, 0), (timber(i, 0.24, 1.25, 40, 900), -16, 0)),
       BlockTired=lambda i: ((iron_(i, 0.16, 1.55, 100, 2000), -17.5, 0), (timber(i, 0.2, 1.4, 40, 800), -16, 0), (wood(i, 0.1, 1.6, 80, 1700), -19, 0.07), (wood(i + 1, 0.1, 1.7, 80, 1500), -21, 0.15), (tired_hand(i, 0.24, 1.25), -25, 0.03)),
       GuardBreak=lambda i: ((iron_(i, 0.4, 1.6, 90, 3000), -15.5, 0), (fall(i, 0.4, 1.4), -13, 0), (blow(HAFTBLADE, i, 0.3, 1.6, 180, 4500), -17, 0.01), (creak(13, 0.24, 1.3), -25, 0.06)),
       PerfectBlock=lambda i: ((blow(HAFTBLADE, i, 0.28, 1.25, 250, 6000), -15, 0), (iron_(i, 0.34, 1.05, 150, 4500), -16.5, 0), (timber(i, 0.24, 1.2, 40, 900), -17, 0), (sung(i, 1.65), -23, 0.008)))

plate = lambda i, s, by: piece('bfh1_metal_hit_04', s, by * v(i), 120, 2400)
knuckle = lambda i, s=0.035, by=0.75, low=500, high=5000: wood(i, s, by, low, high)
weapon('Fists', -2,
       Draw=lambda i: ((rustle(i, 0.18, 0.92), -23, 0), (creak((5, 8, 11)[i], 0.12, 0.95), -26, 0.09)),
       PutAway=lambda i: ((rustle(i + 1, 0.16, 1.0, 250, 3500), -26, 0),),
       Swing=lambda i: ((early(rustle(i, 0.16, 0.85), 0.045, 0.02), -21, 0), (lash(i, 0.045, 0.15, 0.95 * varied(i, 6, 0.06), 350, 3600), -22, 0)),
       SwingHeavy=lambda i: ((early(piece('cloth-heavy', 0.24, 0.95 + 0.03 * i, 150, 3000), 0.07, 0.03), -20, 0), (lash(i + 2, 0.065, 0.24, 1.25, 220, 2800), -20, 0)),
       Counter=lambda i: ((early(rustle(i, 0.18, 0.95), 0.05, 0.02), -20, 0), (lash(i + 1, 0.05, 0.19, 1.05, 300, 3400), -20, 0)),
       Hit=lambda i: ((body(i, 0.11, 0.98, 100, 5500), -15, 0), (knuckle(i), -24, 0), (rustle(i, 0.1, 0.9), -28, 0.01)),
       HitHard=lambda i: ((body(i + 1, 0.18, 1.28, 70, 4500), -14, 0), (timber(i, 0.14, 0.95, 60, 700), -20, 0), (knuckle(i, 0.04, 0.85, 400, 4500), -23, 0), (gore(i, 0.12, 1.05), -26, 0.02)),
       HitArmour=lambda i: ((body(i, 0.09, 0.9, 120, 4000), -16, 0), (plate(i, 0.16, 0.95), -20, 0.002), (knuckle(i, 0.03, 0.7, 700), -23, 0)),
       HitArmourHard=lambda i: ((body(i + 1, 0.14, 1.15, 90, 3800), -15, 0), (plate(i, 0.22, 1.1), -18, 0.002), (knuckle(i, 0.04, 0.8, 600), -23, 0), (timber(i, 0.14, 0.95, 60, 700), -21, 0)),
       HitBone=lambda i: ((body(i, 0.1, 0.95, 100, 5000), -16, 0), (cracked(i, 0.07, 0.85, 500, 8000), -21, 0.002)),
       HitBoneHard=lambda i: ((body(i + 1, 0.15, 1.2, 80, 4500), -15, 0), (cracked(i, 0.11, 0.98, 350, 7000), -18, 0.002), (chip(i, 1.0), -25, 0.04)),
       HitWood=lambda i: ((body(i, 0.1, 0.95, 120, 4000), -16, 0), (wood(i, 0.12, 0.92, 120, 3000), -18, 0)),
       HitWall=lambda i: ((body(i, 0.08, 0.88, 150, 4500), -15, 0), (knuckle(i, 0.03, 0.7, 700), -21, 0), (rustle(i, 0.1, 0.9), -27, 0.01)),
       Kill=lambda i: ((body(i + 2, 0.22, 1.4, 60, 4200), -14, 0), (timber(i, 0.18, 1.05, 50, 700), -18, 0), (cracked(i + 1, 0.12, 1.05, 300, 6500), -21, 0.004), (gore(i, 0.18, 1.15), -23, 0.05)),
       KillBone=lambda i: ((body(i + 2, 0.2, 1.35, 60, 4200), -15, 0), (cracked(i + 1, 0.18, 1.15, 250, 6500), -16, 0.002), (timber(i, 0.18, 1.05, 50, 700), -19, 0), (chip(i, 1.1), -22, 0.06)),
       KillArmour=lambda i: ((body(i, 0.2, 1.35, 60, 4000), -14, 0), (plate(i, 0.26, 1.2), -17, 0.002), (timber(i, 0.18, 1.05, 50, 700), -18, 0)),
       GuardUp=lambda i: ((rustle(i, 0.14, 0.9), -29, 0), (leather_(i, 0.1, 1.0), -31, 0.04)),
       GuardFails=lambda i: ((heavy_cloth(i, 0.22, 1.05, 130, 2800), -27, 0), (giving(i, 0.16, 1.05), -29, 0.04)),
       Block=lambda i: ((body(i + 1, 0.13, 1.1, 90, 3200), -16, 0), (heavy_cloth(i, 0.16, 0.9, 150, 3500), -24, 0), (leather_(i, 0.1, 0.95), -26, 0.01)),
       BlockTired=lambda i: ((body(i + 1, 0.16, 1.35, 70, 2400), -16, 0), (body(i + 2, 0.08, 1.2, 90, 2200), -21, 0.08), (heavy_cloth(i, 0.24, 1.05), -23, 0.02)),
       GuardBreak=lambda i: ((body(i, 0.24, 1.6, 50, 3500), -13, 0), (timber(i, 0.22, 1.15, 45, 700), -17, 0), (heavy_cloth(i, 0.26, 1.1), -22, 0.03)),
       # Slapped aside with the hand; the blade that was turned is what rings.
       PerfectBlock=lambda i: ((body(i, 0.08, 0.8, 150, 6500), -15, 0), (rustle(i, 0.12, 0.85), -25, 0), (sung(i, 1.2), -21, 0.008)))
