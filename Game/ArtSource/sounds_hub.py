# The hub, the bag and the menus (0.14.5). Run by sounds.py.
def strike(i, by=1.0):
    """Hammer on hot steel, on an anvil."""
    return mix((blow(MS, i, 0.9, 0.95 * by, low=500), -15, 0), (piece('bing1', 0.7, 1.15 * by), -22, 0), (thump(105, 0.12), -18, 0))


save('AnvilWork', [mix((strike(i), -13, 0), (strike(i + 1, 1.04), -17, 0.34), (strike(i + 2, 0.98), -14, 0.68)) for i in range(3)], -14)
save('ArmourWork', [mix(*[(piece('metal_0' + str(1 + (i + k) % 3), 0.4, 1.1), -16, 0.3 * k) for k in range(3)], (piece('armor-light', 0.5, 1.0), -20, 0.1), (piece('chainmail2', 0.7, 1.1), -21, 0.5)) for i in range(3)], -15)
save('Grind', [mix(*[(piece('item_stone_01', 0.35, 1.0 + 0.08 * ((i + k) % 3), low=300, high=6000), -18 - (k % 2) * 3, 0.27 * k) for k in range(5)], (piece('stones_04', 0.35, 1.2), -23, 0.1)) for i in range(3)], -17)
save('Brew', [mix((cut(load('loop_bubbles_1' if i % 2 else 'loop_bubbles_02'), 1.7, 0.4 + 0.7 * i), -18, 0.1), (piece('bottle', 0.45, 1.0 + 0.06 * i), -20, 0), (piece('bfh1_glass_hit_01', 0.25, 0.9), -24, 0.05), (piece('bottle', 0.4, 1.1), -22, 1.35)) for i in range(3)], -17)
save('AreaBuilt', [room(mix((piece('stone_door', 1.6, 1.2), -15, 0), *[(piece('bfh1_wood_hit_0' + str(1 + k % 3), 0.3, 1.1), -15, 0.5 + 0.28 * k) for k in range(4)], (strike(i), -17, 1.75), (thump(60, 0.5), -14, 1.75), (piece('bong1', 2.0, 1.3), -20, 1.75)), 1.2, 0.3, 3500, i) for i in range(2)], -12)
save('TrophyTouch', [mix((piece('item_wood_01', 0.5, 1.2), -18, 0), (piece('metal-small' + str(i + 1), 0.45, 1.2), -21, 0.08)) for i in range(3)], -18)
save('RewardTaken', [mix((cut(load('open chest_0'), 1.6, 0.05), -17, 0), (piece('item_coins_04', 1.5, 1.0), -18, 0.5), (piece('bing1', 0.7, 1.4 + 0.1 * i), -24, 0.6)) for i in range(2)], -15)
save('Repair', [mix((piece('metal_0' + str(i + 1), 0.45, 1.0), -17, 0), (blow(MS, i, 0.4, 0.95, low=500), -20, 0.25), (piece('cloth', 0.3), -24, 0.1), (piece('metal_0' + str(1 + (i + 1) % 3), 0.4, 1.1), -18, 0.5)) for i in range(3)], -16)
save('Trade', [mix((piece(c, 0.9, 1.0), -16, 0), (piece('item_coins_0' + str(1 + i % 3), 0.5, 0.95), -21, 0.18)) for i, c in enumerate(('coin2', 'item_coins_04', 'coin', 'item_coins_02'))], -18)
save('Equip', [mix((piece('cloth-heavy', 0.4, 1.0 + 0.07 * i), -18, 0), (piece('armor-light', 0.45, 1.05), -19, 0.06), (piece('metal-small' + str(i + 1), 0.35, 1.1), -26, 0.18)) for i in range(3)], -19)
save('Unequip', [mix((piece('armor-light', 0.4, 1.15 + 0.06 * i), -19, 0), (piece('cloth', 0.4, 1.05), -19, 0.08)) for i in range(3)], -20)
save('UseItem', [mix((piece('cloth', 0.4, 1.0 + 0.05 * i), -18, 0), (piece('bottle', 0.4, 1.05), -22, 0.15), (piece('cloth-heavy', 0.35, 1.1), -20, 0.3)) for i in range(3)], -18)
save('PauseOpen', [mix((piece('book_01', 0.7, 1.1), -18, 0), (thump(88, 0.2), -24, 0))], -20)
save('PauseClose', [mix((piece('book_02', 0.6, 1.0), -18, 0), (thump(76, 0.2), -24, 0.1))], -20)


def bell(pitch, seconds, seed, bright=1.0):
    """Bronze: its partials, each dying at its own pace, a little out of true."""
    n = int(seconds * R)
    t = np.arange(n) / R
    g = np.random.default_rng(seed)
    d = np.zeros(n)
    for ratio, level, life in ((0.5, 0.7, 1.0), (1, 1, 0.8), (1.19, 0.7, 0.55), (1.5, 0.45, 0.45), (2, 0.8, 0.4), (2.51, 0.35, 0.25), (3.01, 0.3, 0.2), (4.2, 0.22, 0.12), (5.4, 0.15, 0.08)):
        for off in (-0.0009, 0.0011):
            d += level * (bright if ratio > 2 else 1) * np.sin(2 * np.pi * pitch * ratio * (1 + off) * t + g.uniform(0, 6)) * np.exp(-t * 5 / (seconds * life))
    return d * np.minimum(1, t / 0.002)


save('Bell', [room(mix((bell(92, 5.5, i), -13, 0), (piece('bong1', 2.0, 1.6), -20, 0), (thump(58, 0.3), -18, 0)), 2.0, 0.3, 2600, i) for i in range(2)], -9)
save('Chime', [mix((bell(311, 2.2, 5, 0.6), -16, 0), (bell(415, 2.4, 6, 0.6), -14, 0.28), (bell(466, 2.6, 7, 0.6), -13, 0.56))], -13)
save('ExtractTick', [mix((bell(196, 1.0, 8, 0.5), -17, 0), (piece('item_stone_02', 0.25, 1.2), -21, 0))], -16)
save('DangerRise', [room(mix((thump(40, 1.1, 0.6), -11, 0), (bell(73, 3.0, 9, 0.5), -16, 0), (band(load('qubodup-GhostMoan04.wav')[:int(2.6 * R)], 0, 1800), -19, 0.05)), 1.8, 0.35, 2000, 3)], -11)


# 0.18.7: water falling into the fountain, and further off into the chasm.
save_loop('WaterFall', ring(mix((load('sfx100v2_loop_water_02'), -18, 0), (load('sfx100v2_loop_water_01'), -22, 0)), 0.5), -22)
