# The musket and the blunderbuss, approved by the owner on 25 December 2026 (version A of each). Run by sounds.py, after sounds_pistol.py,
# whose tools they use: the pistol leads, and each of these has a voice of its own beside it. All of it is recorded.
#   The musket carries: one hard crack over a deep blow, then two seconds of it going away.
#   The blunderbuss is wide: several shotguns a few thousandths of a second apart, over quickly, and a little of its lead after.
# Both are a step louder than the pistol, and deeper. Their locks are heavier, the blunderbuss's most of all.
RIFLE, AFAR = (1.032, 5.018, 9.154, 14.135), (('b_16p.wav', 0.606), ('w_24p.wav', 0.754), ('b_16p.wav', 5.971), ('w_24p.wav', 5.376))
SHOTGUNS = (('n_30p.wav', 1.696), ('k_22p.wav', 0.841), ('o_21p.wav', 0.430), ('h_21p.wav', 0.463), ('n_30p.wav', 4.960), ('k_22p.wav', 7.444), ('o_21p.wav', 3.464), ('h_21p.wav', 3.074))
SHOTGUNS_AFAR = (('n_26p.wav', 0.785), ('o_17p.wav', 0.693), ('n_26p.wav', 4.573), ('o_17p.wav', 3.707))


def fuller(d, low):
    """More of the weight and less of the box: the middle is what makes a gun sound small."""
    return d + low * band(d, 38, 210) - 0.4 * band(d, 330, 950)


def carried(d, *p):
    """A sound going away: its own dying is evened out first, so that it can be let go more slowly. Points are (time, dB)."""
    w = np.hanning(int(0.22 * R)); env = np.sqrt(np.convolve(d ** 2, w / w.sum(), 'same')); d = d / np.maximum(env, env.max() * 0.012)
    t = np.arange(len(d)) / R
    return d * 10 ** (np.interp(t, [x[0] for x in p], [x[1] for x in p]) / 20) * np.minimum(1, t / 0.05) * np.minimum(1, (len(d) / R - t) / 0.3)


def musket_shot(i):
    name, start = AFAR[i % 4]
    away = smooth(take(name, start + 0.02, 2.1, 1.55 + 0.05 * (i // 4), 70, 1300), 0.7)
    d = mix((take('m_21p.wav', RIFLE[i % 4] - 0.004, 0.075, 1.15 + 0.05 * (i // 4), 120, 6500, 0.045), -0.5, 0), (take('explosion_dull', 0.012, 0.3, 1.15 + 0.05 * (i % 3), 40, 1300), -7, 0),
            (burst(take('cannon_01', 0.076, 0.75, 1.55 + 0.07 * (i % 2), 50, 2200), 0.015, 0.08, 0.3, 0.3), -11, 0), (take('sfx100v2_wood_hit_01', 0.092, 0.14, 1.3, 80, 1800), -14, 0),
            (burst(band(smooth(take('gunantq_musket shots', 0.026, 1.1, 1.2, 50, 1900)), 50, 1900), 0.02, 0.1, 0.4, 0.35), -15, 0),
            (carried(away, (0, 0), (0.12, 0), (0.6, -9), (1.1, -15), (1.7, -24), (2.1, -36)), -14, 0.02),
            (carried(take('nenadsimic', 0.0, 2.3, 1.0, 40, 380), (0, 0), (0.12, 0), (0.6, -7), (1.1, -13), (1.7, -22), (2.3, -34)), -17.5, 0.02))
    return band(drive(fuller(band(d, 46), 0.7), 1.6), 34, 6000)


def lead(i, seconds, by, low, high):
    """Loose lead: small stones, slowed until they are as heavy, several handfuls over one another."""
    out = np.zeros(int(seconds * R) + 1)
    for k, (n, a) in enumerate((('stones_02.ogg', 0.15), ('stones_01.ogg', 0.01), ('stones_03.ogg', 0.03), ('stones_02.ogg', 0.27))[i % 2:]):
        d, at_ = take(n, a, min(0.45, seconds * 0.8), by * (1 + 0.06 * k + 0.05 * (i // 2)), low, high), int((0.035 + 0.03 * ((i + k) % 3)) * k * R)
        d = d[:max(0, len(out) - at_)]
        if len(d):
            out[at_:at_ + len(d)] += d / (np.abs(d).max() + 1e-9) * 0.8 ** k
    return out


def blunderbuss_shot(i):
    fronts = [(take(SHOTGUNS[(i + k * 3) % 8][0], SHOTGUNS[(i + k * 3) % 8][1] - 0.004, 0.1, 1.35 + 0.05 * k, 65, 5000, 0.06), loud_, at_) for k, (loud_, at_) in enumerate(((-3, 0), (-4, 0.008), (-5, 0.017), (-6.5, 0.027)))]
    name, start = SHOTGUNS_AFAR[i % 4]
    d = mix(*fronts, (take('explosion_dull', 0.012, 0.36, 1.35 + 0.05 * (i % 3), 38, 1100), -8, 0), (burst(take('cannon_fire_0', 0.005, 1.0, 1.15, 48, 900), 0.06, 0.14, 0.3, 0.35), -11, 0.004),
            (burst(smooth(take(name, start, 1.0, 1.6, 90, 2800)), 0.09, 0.16, 0.3, 0.35), -6.5, 0.01))
    d = band(drive(fuller(band(d, 44), 0.85), 1.55), 32, 4800)
    return mix((d, 0, 0), (points(lead(i, 0.5, 1.3, 600, 3800), (0, 0.4), (0.06, 1), (0.25, 0.5), (0.5, 0)) * np.abs(d).max(), -25, 0.1))


save('MusketShot', [musket_shot(i) for i in range(5)], -9)
save('BlunderbussShot', [blunderbuss_shot(i) for i in range(5)], -9)

# ---- the locks: the pistol's iron, slower, with more wood and weight behind it. The lock falls 0.15 seconds before the shot.
for gun, by, high, wood in (('Musket', 1.95, 2900, 1.45), ('Blunderbuss', 2.4, 2300, 1.8)):
    more = lambda i: 1 + 0.035 * i
    iron = lambda i, start, seconds: take(EMPTY_LOCK, start, seconds, by * more(i), 90, high)
    bolt = lambda i, start, seconds, share: take('gunmech_cocking a rifle', start, seconds, by * share * more(i), 120, high)
    heavy = lambda i: take('bfh1_wood_hit_02', 0.062, 0.12, wood + 0.05 * i, 70, 900)
    save(gun + 'Lock', [mix((iron(i, (1.548, 4.054)[i % 2], 0.14), -16, 0), (heavy(i), -13, 0), (bolt(i, 1.115, 0.06, 0.8), -23, 0),
                            (band(points(burning(i, 1.0, 0.115, 1.7), (0, 0), (0.04, 0.4), (0.115, 1)), 500, 3500), -33, 0.01)) for i in range(3)], -24.5)
    save(gun + 'Dry', [mix((iron(i, (4.054, 1.548)[i % 2], 0.24), -16, 0), (heavy(i + 1), -11.5, 0), (bolt(i, 1.115, 0.08, 0.8), -22, 0)) for i in range(3)], -22.5)
    save(gun + 'HalfCock', [mix((iron(i, 2.375, 0.13), -17, 0), (heavy(i), -16, 0.004)) for i in range(3)], -25.5)
    save(gun + 'Cock', [mix((iron(i, 2.375, 0.12), -19, 0), (bolt(i, 0.59, 0.06, 0.75), -25, 0), (iron(i, 2.62, 0.16), -15, 0.17), (heavy(i), -12, 0.175)) for i in range(3)], -23.5)


def rammed_long(i, last, by, loose):
    """The rod landing. On a ball it is solid; loose lead packs down under it, and is heard to give."""
    k = by * (1.12 if last else 1.0)
    d = [(take('bfh1_wood_hit_02', 0.062, 0.24, (1.2 + 0.05 * (i % 3)) * k, 50, 1100), -14, 0), (take('thwack-05', 0.004, 0.18, (1.1 + 0.05 * (i // 3)) * k, 40, 650), -15 if last else -17, 0),
         (take('sfx100v2_wood_hit_02', 0.004, 0.2, 1.25 * k, 60, 950), -19, 0.004), (take('seax-sheathe-04', 0.585, 0.08, 1.2, 60, 1500), -22, 0)]
    return mix(*d, (lead(i, 0.2, 1.7, 350, 2200), -25 if last else -20, 0.008) if loose else (take('bfh1_wood_hit_03', 0.004, 0.08, 1.3, 200, 2000), -19, 0))


# ---- what is each gun's own: how it is packed, and how it comes up and goes away
save('MusketBall', [take('seax-sheathe-05', 0.12, 0.14, 1.35 + 0.08 * i, 60, 1500) for i in range(3)], -25)
save('BlunderbussLead', [mix((points(lead(i, 0.62, 2.0, 220, 1900), (0, 0.7), (0.1, 1), (0.4, 0.6), (0.62, 0)), -16, 0), (take('item_stone_01', 0.17, 0.3, 1.1 + 0.05 * i, 90, 900), -22, 0.05)) for i in range(4)], -25)
for gun, by, last_by, loose, up in (('Musket', 1.2, 1.2, False, 1.35), ('Blunderbuss', 1.05, 1.08, True, 1.6)):
    save(gun + 'Ram', [rammed_long(i, False, by, loose) for i in range(4)], -17.5)
    save(gun + 'RamLast', [rammed_long(i, True, last_by, loose) for i in range(3)], -15)
    save(gun + 'Draw', [band(mix((take('arrow-grab-from-quiver-01', 0.05, 0.3, up + 0.05 * i, 160, 6000), -21, 0), (take('sheath-squeeze-0' + '25'[i % 2], (0.2, 0.45)[i % 2], 0.24, up, 180, 5000), -21, 0.06),
                                 (take('bfh1_wood_hit_02', 0.062, 0.14, up * 1.25 + 0.06 * i, 70, 1000), -22, 0.24)), 80, 3800) for i in range(3)], -23)
    save(gun + 'PutAway', [band(mix((take('arrow-return-to-quiver-02', 0.12, 0.24, up + 0.06 * i, 150, 5500), -22, 0), (take('bfh1_wood_hit_02', 0.062, 0.14, up * 1.2 + 0.06 * i, 70, 900), -23, 0.15)), 70, 3400) for i in range(3)], -26)


def pushed(at_, seconds):
    """One hand's length of the long rod. It is deeper the further down the barrel it is (0 to 2)."""
    d = points(take('drawer-open-01', 0.05, min(0.42, seconds), 1.6 + 0.12 * at_, 80, 1300), (0, 0.15), (seconds * 0.55, 1), (seconds, 0.1))
    return mix((d, -20, 0), (take('bfh1_wood_hit_03', 0.004, 0.06, 1.5, 120, 1200), -30, 0))


def poured_long(i, seconds, by):
    """The pour is short on the recording, so a long one is two, the second already running as the first ends."""
    half = min(seconds, 0.72)
    d, out = poured(i, half, by), np.zeros(int(seconds * R))
    out[:len(d)] += d[:len(out)]
    if seconds > half:
        e = poured((i + 1) % 3, half, by * 1.05)[:len(out)]
        out[len(out) - len(e):] += e
    return points(out, (0, 0.6), (0.06, 1), (seconds * 0.8, 0.9), (seconds, 0))


def misfire_long(i):
    burn = smooth(band(burning(1.7 * i, 0.6, 0.7, 2.1), 280, 2900), 0.8)
    return mix((points(burn, (0, 0.7), (0.04, 1), (0.18, 0.45), (0.45, 0.14), (0.7, 0)), -19, 0), (points(flintlock(i, 0.35, 1.8, 600, 0.09, 0.28, 0.3), (0, 0.6), (0.35, 0)), -24, 0))


# ---- what both share: the flask, the pan and the long rod
save('LongGunMisfire', [misfire_long(i) for i in range(3)], -24.5)
save('LongGunPowder', [mix((touch(i), -25, 0), (poured_long(i, 1.0, 2.1), -25, 0.2)) for i in range(3)], -29.5)
save('LongGunPrime', [mix((touch(i + 1), -26, 0), (poured_long((i + 1) % 3, 0.6, 1.75), -27, 0.15)) for i in range(3)], -31.5)
save('LongGunRodOut', [mix((slid(i, 0.4, 1.35), -23, 0), (take('bfh1_wood_hit_01', 0.022, 0.07, 1.6 + 0.06 * i, 110, 1100), -28, 0.36)) for i in range(3)], -25.5)
save('LongGunRodDown', [pushed(at_, 0.3) for at_ in (0, 1, 0.5)], -26)
save('LongGunRodDownLast', [pushed(at_, 0.47) for at_ in (2, 2.4, 1.6)], -26)
save('LongGunRodBack', [pushed(at_, 0.34) for at_ in (1, 0, 0.5)], -27.5)
save('LongGunRodHome', [mix((slid(i, 0.1, 1.3), -26, 0), (take('sfx100v2_footstep_wood_03', 0.04, 0.12, 1.4 + 0.06 * i, 70, 1700), -21, 0.05)) for i in range(3)], -24)
