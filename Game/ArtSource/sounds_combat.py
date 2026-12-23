# Weapons and hits (0.14.2). Run by sounds.py.
SN, SK, NK = 'sabre norse sword blade on blade.wav', 'sabre katana blade on blade.wav', 'norse sword katana blade on blade.wav'
MN, MS, MK = 'mace norse sword blade.wav', 'mace sabre blade.wav', 'mace katana blade.wav'
HAFT, SPEAR, BLADEHAFT = 'axe spear haft on haft.wav', 'mace spear haft.wav', 'axe spear blade on haft.wav'

# ---- the air
save('BladeSwing', [mix((whoosh(0.34, 700, 5200, 0.5, i), -20, 0), (piece(s, 0.4, 1.12, low=900, high=11000), -25, 0.03)) for i, s in enumerate(['sword.2', 'sword.4', 'sword.6', 'sword.7', 'sword.10'])], -17)
save('BladeSwingHeavy', [mix((whoosh(0.46, 320, 3600, 0.55, 10 + i), -18, 0), (whoosh(0.4, 90, 420, 0.6, 20 + i), -20, 0.04), (piece(s, 0.5, 1.3, low=700, high=9000), -26, 0.06)) for i, s in enumerate(['sword.1', 'sword.5', 'sword.8', 'sword.9'])], -14)
save('Swing', [mix((whoosh(0.3, 260, 1900, 0.5, 30 + i), -19, 0), (piece('swing', 0.23, 1.2 + 0.08 * i), -23, 0.02)) for i in range(5)], -17)
save('SwingHeavy', [mix((whoosh(0.44, 150, 1200, 0.55, 40 + i), -17, 0), (whoosh(0.4, 60, 300, 0.6, 50 + i), -18, 0.03)) for i in range(4)], -14)
save('FistSwing', [mix((whoosh(0.2, 400, 2100, 0.5, 60 + i), -20, 0), (piece('cloth', 0.2, 0.9 + 0.1 * i, low=400), -28, 0.02)) for i in range(4)], -19)
save('Throw', [mix((whoosh(0.28, 300, 2600, 0.45, 70 + i), -19, 0), (piece('cloth-heavy', 0.25, 1 + 0.1 * i, low=300), -25, 0)) for i in range(4)], -18)

# ---- landing: a wet, dull body with a hard edge in front
wet = ['mud_01', 'mud_03', 'mud_09', 'mud_16', 'mud_18']
slick = ['slime_01', 'slime_04', 'slime_06', 'slime_09', 'slime_11']
smack = ['thwack-02', 'thwack-05', 'thwack-06', 'thwack-07', 'thwack-03']
save('BladeHit', [mix((piece(smack[i], 0.2, 1.1), -17, 0), (piece(wet[i], 0.3, 1.05, high=6500), -19, 0.008), (blow('dagger spear blade on haft.wav', i, 0.12, 1.0, low=1500), -24, 0), (thump(92, 0.14), -19, 0)) for i in range(5)], -13)
save('BladeHitHard', [mix((piece(smack[(i + 1) % 5], 0.3, 1.35), -15, 0), (piece(wet[i], 0.45, 1.25, high=6000), -17, 0.01), (piece(slick[i], 0.4, 1.15), -22, 0.05), (thump(66, 0.26), -14, 0), (blow(BLADEHAFT, i, 0.16, 1.15, low=900), -23, 0)) for i in range(4)], -10)
save('HitFlesh', [mix((piece(smack[i], 0.24, 1.3), -16, 0), (piece(wet[(i + 2) % 5], 0.28, 1.3, high=4000), -22, 0.01), (thump(84, 0.18), -17, 0)) for i in range(5)], -13)
save('HitHard', [mix((piece(smack[i], 0.34, 1.65), -14, 0), (piece('bfh1_hit_02', 0.4, 1.0, high=3500), -20, 0), (piece(wet[i], 0.35, 1.5, high=3500), -21, 0.02), (thump(58, 0.32), -12, 0)) for i in range(4)], -10)
save('PunchHit', [mix((piece(smack[i], 0.2, 1.12, high=4500), -17, 0), (thump(98, 0.12), -19, 0), (piece('cloth-heavy', 0.2, 1.1), -28, 0)) for i in range(5)], -15)
crack = ['bfh1_wood_breaking_03', 'bfh1_wood_breaking_04', 'bfh1_breaking_02', 'bfh1_breaking_03', 'bfh1_wood_breaking_01']
save('BoneHit', [mix((piece(crack[i], 0.22, 1.1, low=250, high=7500), -18, 0), (piece(bones[i], 0.1, 1.3), -20, 0.012), (piece(bones[i + 4], 0.1, 1.1), -26, 0.09), (thump(104, 0.11), -20, 0)) for i in range(5)], -13)
save('BoneHitHard', [mix((piece(crack[i], 0.4, 1.35, low=120, high=7000), -15, 0), (piece('skeleton2sfx_0', 0.45, 1.0, low=300, start=0.1 + 0.3 * i), -23, 0.07), (piece(bones[i], 0.12, 1.5), -19, 0.01), (thump(64, 0.24), -15, 0)) for i in range(4)], -10)
save('HitArmour', [mix((blow(MS, i, 0.5, 1.12, low=150, high=8500), -16, 0), (thump(88, 0.16), -18, 0), (piece('chainmail2', 0.25, 1.1), -29, 0.03)) for i in range(5)], -13)
save('HitArmourHard', [mix((blow(MN, i, 0.75, 1.3, low=100, high=8000), -14, 0), (thump(60, 0.3), -13, 0), (piece('bfh1_metal_hit_02', 0.5, 1.3), -21, 0), (piece('chainmail1', 0.3, 1.1), -28, 0.05)) for i in range(4)], -10)
save('HitWood', [mix((blow(HAFT, i, 0.3, 1.25, high=6500), -17, 0), (piece('bfh1_wood_hit_0' + str(i % 3 + 1), 0.28, 1.1), -18, 0), (thump(96, 0.14), -20, 0)) for i in range(5)], -13)
save('HitWall', [mix((piece('bfh1_rock_hit_01', 0.13, 1.0 + 0.1 * i), -18, 0), (blow(NK, i + 2, 0.25, 1.05, low=1200, high=9000), -21, 0), (piece('bfh1_rock_falling_0' + str(4 + i), 0.35, 1.0), -28, 0.05), (thump(100, 0.1), -22, 0)) for i in range(5)], -14)

# ---- stopping a blow
save('BladeBlock', [mix((blow(n, i, 0.7, 1.05, low=200, high=11000), -15, 0), (thump(110, 0.1), -21, 0)) for i, n in enumerate([SN, SK, NK, SN, SK, NK])], -14)
save('Block', [mix((blow(n, i, 0.35, 1.2, high=6000), -16, 0), (thump(92, 0.16), -18, 0)) for i, n in enumerate([HAFT, SPEAR, HAFT, SPEAR, HAFT])], -13)
save('PerfectBlock', [room(mix((blow(n, 0, 1.0, 0.94, low=350), -13, 0), (piece('bing1', 0.7, 1.0 + 0.06 * i), -21, 0.004), (thump(72, 0.2), -17, 0)), 0.9, 0.3, 6500) for i, n in enumerate([NK, SN, SK])], -12)
save('GuardBreak', [mix((blow(MN, i, 0.7, 1.35, high=8000), -13, 0), (piece('bong1', 0.9, 1.0 + 0.1 * i, high=5000), -21, 0), (piece('bfh1_wood_breaking_03', 0.4, 1.3), -18, 0.02), (thump(52, 0.36), -12, 0)) for i in range(3)], -10)

# ---- going down
save('BodyFall', [mix((thump(70 + 4 * i, 0.26), -15, 0), (piece('cloth-heavy', 0.4, 1.3), -20, 0), (piece(smack[i], 0.25, 1.8, high=2500), -20, 0.01), (thump(84, 0.16), -21, 0.13 + 0.02 * i), (piece('cloth', 0.3, 1.2), -26, 0.15)) for i in range(5)], -16)
save('ArmourFall', [mix((thump(56 + 3 * i, 0.34), -14, 0), (piece('bfh1_metal_falling_0' + str(i + 1), 0.9, 1.35, high=7500), -17, 0.01), (piece('chainmail1', 0.5, 1.2), -21, 0.05), (thump(76, 0.2), -21, 0.18)) for i in range(4)], -13)
save('BoneFall', [mix(*[(piece(bones[(i + k * 3) % 10], 0.12, 1.1 + 0.07 * k), -18 - 1.6 * k, 0.07 * k + 0.02 * ((i + k) % 3)) for k in range(6)], (thump(88, 0.18), -21, 0)) for i in range(4)], -16)

# ---- powder
iron = ['lock_01', 'lock_02', 'lock_03']
save('DryFire', [mix((piece(iron[i], 0.25, 0.95), -19, 0), (piece('clink' + str(i + 1), 0.2, 0.95, low=800), -25, 0.01)) for i in range(3)], -17)
save('ReloadCock', [mix((piece(iron[i], 0.35, 1.12), -18, 0), (piece('metal_interaction' + str(i % 2 + 1), 0.4, 1.0, low=300), -23, 0.05)) for i in range(3)], -16)
save('ReloadDone', [mix((piece('sfx100v2_lock_open_01', 0.5, 1.0 + 0.08 * i), -19, 0), (piece(iron[i], 0.25, 1.2), -20, 0.12)) for i in range(2)], -16)
save('ReloadPowder', [mix((band(noise(0.7, 80 + i), 2200, 8500) * np.repeat(np.abs(np.random.default_rng(i).normal(size=71)), 440)[:int(0.7 * R)] * np.hanning(int(0.7 * R)), -22, 0), (piece(sand[i], 0.35, 1.0, low=900), -26, 0.1), (piece('cloth', 0.3, 1.0), -30, 0)) for i in range(3)], -22)
save('ReloadPrime', [mix((piece(iron[i], 0.2, 0.85), -21, 0), (band(noise(0.35, 90 + i), 2800, 9000) * np.hanning(int(0.35 * R)), -26, 0.2), (piece(iron[(i + 1) % 3], 0.2, 1.0), -21, 0.62)) for i in range(3)], -20)
save('ReloadReturnRod', [mix((piece('blade_0' + str(i + 1), 0.35, 1.25, low=700, high=8000), -22, 0), (piece('item_wood_02', 0.25, 1.0), -20, 0.22)) for i in range(3)], -19)
save('DrawBlade', [mix((piece('sword-unsheathe' + n, 0.5, 1.05, low=400), -20, 0), (piece('cloth', 0.25, 1.1), -28, 0)) for n in ('', '2', '3', '5')], -18)
save('DrawGun', [mix((piece('metal_interaction' + str(i % 2 + 1), 0.4, 1.0 + 0.1 * i), -22, 0.05), (piece('armor-light', 0.4, 1.0 + 0.08 * i), -21, 0)) for i in range(3)], -19)
save('BrigandCock', [mix((piece(iron[i], 0.3, 1.15), -17, 0), (piece('clink' + str(i + 1), 0.2, 1.1), -24, 0.02), (piece(iron[(i + 1) % 3], 0.25, 1.05), -18, 0.16)) for i in range(3)], -15)
save('BrigandReady', [mix((piece('clink1_0', 0.3, 1.0), -17, 0), (piece('lock_02', 0.2, 0.9), -17, 0.0), (piece('clink3', 0.3, 0.94), -16, 0.11), (piece('lock_03', 0.2, 0.9), -17, 0.11), (piece('bing1', 0.5, 1.2), -26, 0.12))], -13)


def shot(crack_, body_, depth, tail, seconds, seed):
    """A black-powder shot: the lock, the crack, the weight behind it and the smoke rolling off down the hall."""
    n = int(seconds * R)
    t = np.arange(n) / R
    rumble = band(noise(seconds, seed), 45, 420) * np.exp(-t * tail)
    d = mix((crack_, -8, 0.012), (body_, -9, 0.012), (thump(depth, 0.42, 0.42), -6, 0.012), (rumble, -17, 0.03),
            (band(noise(0.5, seed + 1), 900, 5000) * np.exp(-np.arange(int(0.5 * R)) / R * 9), -21, 0.05), (piece('lock_03', 0.1), -24, 0))
    return room(drive(d, 2.2), 1.5, 0.2, 2600, seed)


if 'Gun library ready' in globals() or any('gunlib/x' in p.replace('\\', '/') for p in files.values()):
    exec(compile(open(os.path.join(here, 'sounds_guns.py'), encoding='utf-8').read(), 'sounds_guns', 'exec'), globals())

boom = ['cannon_02', 'cannon_01', 'cannon_04']
save('Explosion', [room(mix((drive(piece(boom[i], 1.4, 1.35, high=7000), 2.5), -8, 0), (piece('Chunky Explosion', 2.4, 1.0 + 0.1 * i, high=5000), -11, 0), (thump(46, 0.75, 0.4), -6, 0), (piece('NenadSimic', 3.0, 1.0, start=0.1 + 0.1 * i), -15, 0.05),
                         (piece('bfh1_rock_falling_03', 0.85, 1.3), -25, 0.45), (piece('bfh1_rock_falling_01', 0.9, 1.2), -26, 0.75 + 0.1 * i)), 1.8, 0.25, 2200, i) for i in range(3)], -7.5)


def crackle(seconds, rate, seed, low=1500, high=9000):
    g = np.random.default_rng(seed)
    d = np.zeros(int(seconds * R))
    for _ in range(int(seconds * rate)):
        i, k = g.integers(0, len(d) - 400), g.integers(40, 300)
        d[i:i + k] += g.normal(size=k) * np.exp(-np.arange(k) / (k / 5)) * g.exponential()
    return band(d, low, high)


fuse = mix((band(noise(2.6, 7), 3200, 9500) * (1 + 0.35 * np.sin(np.arange(int(2.6 * R)) / R * 41)), -22, 0), (crackle(2.6, 70, 8), -22, 0))
save_loop('FuseHiss', ring(fuse, 0.4), -20)
save('SmokePuff', [mix((piece('sfx100v2_air_01', 2.2, 1.5, high=5000), -18, 0.03), (piece('flame_0', 0.45, 1.1), -17, 0), (thump(74, 0.3), -17, 0), (piece('sfx100v2_air_02', 1.1, 1.3 + 0.1 * i, high=4000), -23, 0.3)) for i in range(3)], -15)
save('Smash', [mix((piece('bfh1_glass_breaking_0' + str(n), 0.8, 1.05, high=11000), -15, 0), (piece('bfh1_glass_falling_0' + str(i + 1), 0.7, 1.0), -22, 0.12), (thump(120, 0.1), -20, 0)) for i, n in enumerate((1, 3, 4, 6))], -13)

# ---- you
pain = sorted(hits('death pain grunts.wav', 0.3, 0.12))
def cry(i, seconds, by=1.0):
    return piece('death pain grunts.wav', seconds, by, low=90, start=max(pain[i], 1e-4))
