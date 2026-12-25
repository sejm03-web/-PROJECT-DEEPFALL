# The flintlock pistols: "Hard and heavy", approved by the owner on 25 December 2026. Run by sounds.py, after sounds_cutlass.py.
# Full, deep and hard, and not loud or crackly. The shot is one blow, over quickly: clean cannons and a dull thump for the weight,
# the first instant of a gun fired in the open for the hard front, and a real flintlock, smoothed, inside it. All of it is recorded.
FLINTLOCKS = (('gunantq_flintlock fire', 0.114), ('gunantq_flintlock rifle', 0.171))
OPEN_GUNS = (('l_23p.wav', 4.108), ('i_22p.wav', 6.99), ('t_27p.wav', 4.963), ('k_22p.wav', 0.828))
EMPTY_LOCK, BOLT, PRIMING = 'gunmech_cock and fire', 'equipment_clicks3', 'firesizz_fuse burning'


def take(name, start, seconds, by=1.0, low=60, high=14000, fade=None):
    """A stretch of a recording, slowed and filtered."""
    return band(deeper(cut(load(name), seconds * by, start, fade), by), low, high)


def points(d, *p):
    """Its loudness drawn as (time, level) points."""
    return d * np.interp(np.arange(len(d)) / R, [x[0] for x in p], [x[1] for x in p])


def burst(d, hold, quick, slow, share):
    """The shape of a shot: all at once, then rolling away. Old film squashed its shots flat."""
    t = np.maximum(0, np.arange(len(d)) / R - hold)
    return d * ((1 - share) * np.exp(-t / quick) + share * np.exp(-t / slow))


def smooth(d, much=0.85):
    """Old film flutters, which is heard as crackle: this evens out each hundredth of a second against its neighbours."""
    def env(w):
        return np.sqrt(np.convolve(d ** 2, np.hanning(w) / np.hanning(w).sum(), 'same')) + 1e-6
    return d * (env(int(0.05 * R)) / env(int(0.007 * R))) ** much


def flintlock(i, seconds, by, high, quick, slow, share):
    """The flintlock itself, without its hiss."""
    name, start = FLINTLOCKS[i % 2]
    return burst(band(smooth(take(name, start, seconds, by * (1.0, 0.93)[i % 2], 50, high)), 50, high), 0.02, quick, slow, share)


def front(i, seconds, by, low, high):
    name, start = OPEN_GUNS[i % 4]
    return take(name, start, seconds, by, low, high, seconds * 0.6)


def pistol_shot(i):
    d = mix((take('explosion_dull', 0.012, 0.26, 0.98 + 0.05 * (i % 3), 40, 1300), -8, 0), (burst(take('cannon_01', 0.076, 0.5, 1.35 + 0.07 * (i % 2), 55, 2200), 0.015, 0.06, 0.2, 0.22), -11, 0),
            (front(i, 0.055, 1.2, 110, 5500), -5.5, 0), (take('sfx100v2_wood_hit_01', 0.092, 0.14, 1.25, 80, 1800), -13, 0), (flintlock(i, 0.6, 1.25, 1700, 0.06, 0.2, 0.22), -17, 0),
            (points(take('nenadsimic', 0.0, 0.9, 1.0, 40, 420), (0, 0), (0.05, 1), (0.3, 0.45), (0.9, 0)), -23, 0.02))
    return band(drive(d, 1.25), 36, 5200)


save('PistolShot', [pistol_shot(i) for i in range(5)], -11)

# ---- the lock: iron and a sprung weight. It snaps as the trigger is pulled, FirearmSettings.fireDelay (0.12 seconds) before the shot.
iron_at = lambda start, seconds, by: take(EMPTY_LOCK, start, seconds, by, 140, 5200)
stock = lambda i, by=1.3: take('bfh1_wood_hit_01', 0.022, 0.07, by + 0.06 * (i % 2), 110, 1500)
burning = lambda i, start, seconds, by: take(PRIMING, start + i, seconds, by, 900, 11000)
spread = lambda i, n: 1 + 0.05 * (i // n)                     # a second time round the recordings, a little deeper


def misfire(i):
    """The priming burns out and the charge doesn't catch."""
    burn = smooth(band(burning(1.7 * i, 0.6, 0.55, 1.8), 350, 3200), 0.8)
    return mix((points(burn, (0, 0.7), (0.03, 1), (0.14, 0.45), (0.35, 0.14), (0.55, 0)), -19, 0), (points(flintlock(i, 0.3, 1.5, 700, 0.09, 0.28, 0.3), (0, 0.6), (0.3, 0)), -25, 0))


def cocked(i):
    """Drawn right back: two clicks, the second the heavier."""
    k = 1 + 0.04 * (i // 2)
    return mix((iron_at(2.375, 0.1, 1.5 * k), -19, 0), (iron_at(2.62, 0.12, 1.5 * k), -16, 0.13), (stock(i), -20, 0.135))


save('PistolLock', [mix((iron_at((1.548, 4.054)[i % 2], 0.11, 1.55 * spread(i, 2)), -17, 0), (stock(i), -19, 0),
                        (band(points(burning(i, 1.0, 0.115, 1.7), (0, 0), (0.04, 0.4), (0.115, 1)), 500, 3500), -33, 0.005)) for i in range(4)], -26)
save('PistolDry', [mix((iron_at((4.054, 1.548)[i % 2], 0.2, 1.45 * spread(i, 2)), -17, 0), (stock(i, 1.45), -17, 0)) for i in range(4)], -24)
save('PistolMisfire', [misfire(i) for i in range(3)], -25)
save('PistolHalfCock', [mix((iron_at(2.375, 0.1, 1.5 * (1 + 0.05 * i)), -17, 0), (stock(i, 1.5), -23, 0.004)) for i in range(3)], -27)
save('PistolCock', [cocked(i) for i in (1, 0, 2, 3)], -25)

# ---- the hands: sash, flask, ball and rod
save('PistolDraw', [band(mix((take('arrow-grab-from-quiver-01', 0.05, 0.24, 1.15 + 0.06 * (i // 2), 200, 7000), -21, 0.02), (take('sheath-squeeze-0' + '25'[i % 2], (0.2, 0.45)[i % 2], 0.2, 1.1, 250, 6500), -23, 0.05),
                             (take('cloth-pouch-shake-01', 0.14, 0.12, 1.0, 120, 5000), -23, 0.17)), 120, 4500) for i in range(3)], -23)
save('PistolPutAway', [band(mix((take('arrow-return-to-quiver-02', 0.12, 0.2, 1.1 + 0.07 * i, 200, 6500), -22, 0), (take('seax-sheathe-05', 0.1, 0.1, 1.0 + 0.05 * i, 90, 5000), -22, 0.11)), 90, 4000) for i in range(3)], -26)


def poured(i, seconds, by):
    """Real grains, slowed until they are as coarse as powder."""
    grains = np.concatenate([cut(load('adding_salt_01')[int(a * R):], b - a, 0, 0.03) for a, b in ((0.17, 0.47), (0.6, 0.96), (1.08, 1.61), (2.04, 2.93))])
    d = band(deeper(grains, by), 700, 9000)[int(0.21 * i * R):][:int(seconds * R)]
    d = points(d + 1.6 * band(d, 900, 1900), (0, 0), (0.05, 1), (seconds * 0.7, 0.8), (seconds, 0))
    return smooth(band(d, 500, 4200), 0.6)


touch = lambda i: mix((take('bfh1_wood_hit_01', 0.022, 0.05, 1.0, 200, 2500), -20, 0), (take(BOLT, (5.106, 8.632, 13.152)[i % 3], 0.04, 1.9, 300, 4000), -26, 0))
slid = lambda i, seconds, by: points(take('drawer-open-01', 0.05, seconds, by * (1 + 0.05 * i), 120, 1700), (0, 0.1), (seconds * 0.6, 1), (seconds, 0.2))


def rammed(i, last):
    """Wood pushed down on lead. The last knock is the one that is meant."""
    k = 1.14 if last else 1.0
    return mix((take('bfh1_wood_hit_02', 0.062, 0.2, (1.2 + 0.05 * (i % 3)) * k, 60, 1300), -15, 0), (take('thwack-05', 0.004, 0.16, (1.1 + 0.05 * (i // 3)) * k, 45, 700), -16 if last else -19, 0),
               (take('sfx100v2_wood_hit_02', 0.004, 0.18, 1.25 * k, 70, 1100), -19, 0.004), (take('seax-sheathe-04', 0.585, 0.08, 1.1, 60, 1600), -21, 0), (take('bfh1_wood_hit_03', 0.004, 0.07, 1.15, 250, 2600), -19, 0))


save('PistolPowder', [mix((touch(i), -25, 0), (poured(i, 0.72, 1.9), -25, 0.25)) for i in range(3)], -30)
save('PistolPrime', [mix((touch(i + 1), -26, 0), (poured(i + 1, 0.25, 1.6), -27, 0.09)) for i in range(3)], -32)
save('PistolBall', [take('seax-sheathe-05', 0.12, 0.12, 1.2 + 0.08 * i, 70, 1800) for i in range(3)], -26)
save('PistolRodOut', [mix((slid(i, 0.26, 1.0), -24, 0), (stock(i, 1.2), -27, 0.23)) for i in range(3)], -26)
save('PistolRodDown', [slid(i, 0.48, 1.35) for i in range(3)], -28)
save('PistolRam', [rammed(i, False) for i in range(5)], -18)
save('PistolRamLast', [rammed(i, True) for i in range(3)], -15.5)
save('PistolRodHome', [mix((slid(i, 0.1, 1.0), -26, 0), (take('sfx100v2_footstep_wood_03', 0.04, 0.09, 1.1 + 0.06 * i, 90, 2200), -22, 0.07)) for i in range(3)], -25)
save('PistolLoaded', [mix((take('sheath-squeeze-05', 0.45 + 0.12 * i, 0.16, 1.4, 150, 3000), -28, 0), (stock(i, 1.4 + 0.05 * i), -26, 0.03)) for i in range(3)], -28)
