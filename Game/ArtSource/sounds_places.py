# Traps, doors and the dungeon (0.14.4). Run by sounds.py. A warning is short and hard, and unlike anything else; a strike is heavy.
rock = [f'bfh1_rock_falling_0{n}' for n in range(1, 10)]
split = [f'bfh1_rock_breaking_0{n}' for n in (1, 2, 3)]
timber = [f'bfh1_wood_breaking_0{n}' for n in (1, 2, 3, 4)]


def grit(seconds, seed, low=600, high=5000):
    """Dust and small stones running."""
    n = int(seconds * R)
    return mix((crackle(seconds, 90, seed, low, high), -20, 0), (band(noise(seconds, seed), 300, 1800) * np.linspace(1, 0, n) ** 1.5, -27, 0))


def drag(seconds, by, seed):
    """Stone or iron hauled along: a grain of recordings laid end to end."""
    parts = [(piece('move_boulder_0', 0.6, by * (1 + 0.05 * (k % 3)), high=4500), -18, 0.42 * k) for k in range(max(1, int(seconds / 0.42)))]
    return cut(mix(*parts), seconds, fade=0.15)


save('PlateClick', [mix((piece('item_stone_0' + str(2 + i), 0.25, 1.1), -17, 0), (piece('metal_button_press' + str(1 + i % 2), 0.4, 1.0, low=250), -17, 0.05), (thump(150, 0.09), -19, 0.05)) for i in range(3)], -12)
save('DartShot', [mix((piece(['bfh1_wood_hit_01', 'bfh1_wood_hit_02', 'wood_02'][i], 0.18, 0.9), -17, 0), (whoosh(0.22, 1200, 7000, 0.25, 200 + i), -16, 0.015), (piece('metal_swing1', 0.35, 0.8, low=900), -24, 0.01)) for i in range(3)], -13)
save('DartHit', [mix((piece(smack[i], 0.16, 0.95), -17, 0), (piece('bfh1_wood_hit_0' + str(i + 1), 0.15, 0.8, low=500), -22, 0)) for i in range(3)], -14)
save('SpikesUp', [mix((blow(SK, i + 3, 0.7, 1.15, low=400, high=10000), -16, 0.02), (piece('blade_0' + str(i + 1), 0.4, 1.4, low=300), -17, 0), (thump(62, 0.28), -13, 0.04), (piece('bfh1_metal_hit_04', 0.4, 1.3), -18, 0.05)) for i in range(3)], -10)
save('BladePass', [mix((whoosh(0.75, 180, 1500, 0.5, 210 + i), -16, 0), (whoosh(0.7, 60, 260, 0.5, 220 + i), -18, 0), (piece('chain_0' + str(i % 3 + 1), 0.45, 1.5, high=3500), -31, 0.1), (piece('metal_swing1', 0.8, 1.5, low=500, high=5000), -26, 0.1)) for i in range(4)], -14)
save('VentHiss', [mix((band(noise(1.0, 230 + i), 1800, 8000) * np.linspace(0.15, 1, R) ** 1.5, -18, 0), (piece('clink' + str(2 + i % 2), 0.2, 1.3), -20, 0), (piece('sfx100v2_air_03', 0.27, 1.0), -22, 0)) for i in range(3)], -15)
save('VentBurst', [mix((piece(f, 1.3, by, high=8000), -14, 0), (thump(58, 0.4), -15, 0), (piece('flame_0', 0.45, 1.3), -18, 0)) for f, by in (('spell_fire_03', 1.2), ('spell_fire_04', 1.15), ('spell_fire_05', 1.2))], -12)
save('StoneCrack', [mix((piece(split[i], 0.5, 1.15, low=150), -15, 0), (piece('rock_break_0', 0.4, 0.9 + 0.1 * i), -17, 0.03), (grit(1.1, 240 + i), -24, 0.12)) for i in range(3)], -12)
save('StoneFall', [mix((drive(piece('boulder_drop_0', 0.6, 1.3 + 0.1 * i), 2), -11, 0), (thump(44, 0.6, 0.45), -9, 0), (piece('cave_in_-_starninjas_0', 1.8, 1.0, start=0.3 + 0.5 * i), -16, 0.03), (piece(rock[i], 0.8, 1.2), -20, 0.35), (grit(1.2, 250 + i), -27, 0.5)) for i in range(3)], -8)
save('FloorGive', [mix((piece(split[i], 0.8, 1.4), -13, 0), (piece('cave_in_-_starninjas_0', 2.2, 1.1, start=0.9 + 0.4 * i), -13, 0.05), (thump(50, 0.4), -12, 0), (thump(40, 0.5), -17, 0.75)) for i in range(3)], -10)
save('GateRise', [mix((drag(2.6, 1.3, i), -18, 0), *[(piece('chain_0' + str(1 + (k + i) % 3), 0.4, 1.25), -18, 0.1 + 0.3 * k) for k in range(8)], (piece('bfh1_metal_hit_02', 0.5, 1.5), -17, 0)) for i in range(2)], -14)
save('GateLock', [mix((blow(MN, i + 2, 0.8, 1.5, high=6000), -14, 0), (thump(58, 0.3), -14, 0), (piece('chain_03', 0.6, 1.3), -22, 0.05)) for i in range(3)], -12)
save('GrateDrop', [room(mix((blow(MK, i, 1.0, 1.4, high=7000), -13, 0.03), (piece('bfh1_metal_falling_01', 1.1, 1.3), -17, 0.1), (piece('lock_0' + str(i + 1), 0.3, 1.1), -16, 0), (thump(54, 0.35), -14, 0.03)), 1.2, 0.3, 3500, i) for i in range(3)], -10)
save('WallBreak', [mix((piece(split[i], 1.0, 1.3), -12, 0), (piece('boulder_drop_0', 0.6, 1.2), -14, 0.02), (piece('cave_in_-_starninjas_0', 1.9, 0.95, start=0.6 * i + 0.2), -14, 0.08), (thump(50, 0.45), -11, 0), (piece(rock[i + 4], 0.5, 1.1), -22, 0.6)) for i in range(3)], -9)
save('WallKnock', [mix((piece('bfh1_rock_hit_01', 0.13, 1.2), -17, 0), (thump(132 - 8 * i, 0.3, 0.9), -15, 0), (grit(0.5, 260 + i), -29, 0.04)) for i in range(3)], -13)
save('WoodBreak', [mix((piece(timber[i], 0.45, 1.3), -12, 0), (piece('bfh1_breaking_0' + str(1 + i % 3), 0.9, 1.1), -14, 0.01), (piece('bfh1_wood_falling_0' + str(1 + i % 2), 0.7, 1.1), -19, 0.25), (thump(70, 0.25), -14, 0)) for i in range(4)], -10)
save('Burst', [mix((piece(wet[i], 0.7, 1.5), -13, 0), (piece('slime_0' + str(3 + 3 * i), 0.6, 1.4), -14, 0.01), (thump(62, 0.3), -13, 0), (piece('splash_0' + str(3 + i), 0.8, 1.3, high=4500), -19, 0.05)) for i in range(3)], -10)
save('GroundSlam', [mix((thump(42, 0.7, 0.45), -9, 0), (drive(piece('boulder_drop_0', 0.6, 1.5), 2), -13, 0), (piece(split[i], 0.8, 1.6, high=5000), -15, 0.01), (grit(0.9, 270 + i), -25, 0.15)) for i in range(3)], -8)
save('LockWork', [mix(*[(piece(iron[(i + k) % 3], 0.25, 1.0 + 0.07 * k), -18, 0.42 * k) for k in range(3)], (piece('chain_02', 0.45, 1.1), -23, 0.2)) for i in range(2)], -15)
save('CageOpen', [mix((piece('sfx100v2_lock_open_01', 0.6, 1.15), -15, 0), (piece('chain_03', 0.9, 1.1), -19, 0.12), (piece('bfh1_metal_hit_0' + str(2 + i), 0.5, 1.6), -17, 0.35), (piece('door', 1.0, 1.35), -20, 0.3)) for i in range(2)], -13)
save('MimicSnap', [mix((piece('bfh1_wood_hit_03', 0.4, 1.3), -12, 0), (piece(timber[i], 0.3, 1.2), -15, 0), (piece('bite-small3', 0.5, 1.3), -15, 0.01), (thump(74, 0.22), -13, 0)) for i in range(3)], -9)
save('ShrineWake', [room(mix((band(load('qubodup-GhostMoan0' + str(3 - i) + '.wav')[:int(3.2 * R)], 0, 2500), -15, 0), (thump(36, 1.4, 0.7), -11, 0), (piece('spell_fire_03', 1.6, 1.7, high=2500), -17, 0.05), (piece('bong1', 2.0, 2.2), -18, 0)), 2.2, 0.4, 2200, i) for i in range(2)], -11)
save('Lever', [mix((piece('stone_rock_or_wood_moved', 0.45, 1.1 + 0.08 * i), -17, 0), (piece('metal_interaction1', 0.5, 1.3), -17, 0.12), (piece('bfh1_metal_hit_0' + str(3 + i), 0.35, 1.5), -17, 0.38), (thump(84, 0.15), -19, 0.38)) for i in range(3)], -13)
save('Splash', [mix((piece(s, 1.0, 1.2), -14, 0), (thump(78, 0.2), -20, 0)) for s in ('splash_01', 'splash_04', 'splash_05', 'splash_07', 'splash_11')], -14)
save('Wade', [piece(s, 0.6, 1.15, high=7000) for s in ('splash_02', 'splash_08', 'splash_13', 'splash_14', 'splash_12')], -18)
# A latch lifted, then a soft wooden lid: two short, plain recordings (0.14.8).
save('ContainerOpen', [mix((piece('lock_0' + str(i + 1), 0.16, 1.0, high=6000), -24, 0), (piece('item_wood_0' + str(i + 1), 0.4, 1.3, high=3500), -18, 0.13)) for i in range(3)], -19)
save('ContainerClose', [mix((piece('bfh1_wood_hit_0' + str(i + 1), 0.3, 1.25), -16, 0.08), (piece('sfx100v2_door_0' + str(1 + i), 0.4, 1.1), -19, 0), (piece(iron[i], 0.2, 1.1), -23, 0.14)) for i in range(3)], -17)


# A barrel's lid coming off: a single dull knock of wood (0.14.8).
save('BarrelOpen', [piece('bfh1_wood_hit_0' + str(i + 1), 0.45, 0.82, high=2600) for i in range(3)], -19)
