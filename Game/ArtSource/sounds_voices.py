# A voice for each kind of enemy (0.14.3). Run by sounds.py.
LEVEL = {'Idle': -18, 'Gloat': -14, 'Attack': -12, 'Hurt': -12, 'Notice': -11, 'Stagger': -12, 'Death': -11}


def part(name, i, seconds, by=1.0, low=0, high=22050):
    """One of the cries in a long recording, counted from its start."""
    when = sorted(hits(name, 0.3, 0.12))
    return piece(name, seconds, by, low, high, start=max(when[i % len(when)], 1e-4), fade=0.18)


def cry_of(spec, by, low=0, high=22050):
    """A name, or a (name, which cry, seconds) from a long recording, at the voice's own depth."""
    if isinstance(spec, tuple):
        return part(spec[0], spec[1], spec[2], by, low, high)
    return piece(spec, 2.6, by, low, high, fade=0.12)


def helm(d):
    """Shut inside a steel helm."""
    out_ = np.pad(d, (0, 3000))
    for delay, share in ((101, 0.55), (163, -0.4), (239, 0.3), (377, -0.2), (521, 0.15)):
        out_[delay:delay + len(d)] += share * d
    return out_ + 1.2 * band(out_, 350, 900, 0.2)


def gurgle(d, seed):
    """A throat full of water."""
    n = len(d)
    t = np.arange(n) / R
    g = np.random.default_rng(seed)
    wobble = band(g.normal(size=n), 4, 17, 0.3)
    wobble /= np.abs(wobble).max()
    wet_ = d * (0.55 + 0.75 * np.clip(wobble, -0.6, 1))
    bubble = piece(['burble_01', 'burble_02', 'bubble_01'][seed % 3], min(1.2, n / R), 1.2, high=3500)
    return mix((band(wet_, 0, 3200), -12, 0), (bubble, -20, 0.03), (piece('slime_0' + str(1 + seed % 6), 0.4, 1.3, high=3000), -23, 0.1))


def spectral(d, seconds, seed):
    """From nowhere: it swells in before it's heard, and hangs in the air."""
    swell = band(d[::-1], 200, 5000)[-int(0.35 * R):]
    swell = swell * np.linspace(0, 1, len(swell)) ** 2
    return room(mix((swell, -21, 0), (d, -13, len(swell) / R * 0.75)), seconds, 0.6, 4200, seed)


def voice(name, by, cries, change=None, low=70, high=11000, weight=0):
    """All the cries of one voice. weight: a second, deeper copy beneath, in dB against the first."""
    for moment, specs in cries.items():
        takes = []
        for i, spec in enumerate(specs):
            d = cry_of(spec, by * (1 + 0.035 * ((i * 2) % 3 - 1)), low, high)
            if weight:
                e = cry_of(spec, by * 1.5, low * 0.6, 1800)
                d = mix((d, -12, 0), (e, -12 + weight, 0))
            takes.append(change(d, i) if change else d)
        save(f'{name}_{moment}', takes, LEVEL[moment])


moans = [f'ZombieMoans - Track {n} - ZombieMoan{n - 4}' for n in (5, 6, 7)]
ghoul, darsy, trollish, roars, man = 'hungry-ghoul_0.ogg', 'darsycho__zombie-moans_0.ogg', 'troll-idle-noises_0.ogg', 'troll-roars_0.ogg', 'death pain grunts.wav'
growler = [f'monster.{n}' for n in range(1, 17)]
z = lambda *n: [f'zombie-{i}' for i in n]
shade = lambda *n: [f'shade{i}' for i in n]

# Withered dead people: a dry, tired throat.
voice('Hollow', 1.04, {
    'Idle': [moans[0], moans[1], moans[2], 'zombie-16', 'zombie-17'], 'Gloat': z(15, 22, 6), 'Attack': z(2, 8, 20, 23, 9),
    'Hurt': z(10, 11, 13, 14, 3), 'Notice': ['undead-4', 'zombie-21', 'zombie-18'], 'Stagger': z(12, 19, 4), 'Death': ['undead-1', 'undead-3', 'zombienoise2']}, weight=-7)
# Starving and quick: high, ragged, all teeth.
voice('Ravenous', 0.9, {
    'Idle': [(ghoul, 2, 1.6), (ghoul, 5, 1.6), (ghoul, 8, 1.4)], 'Gloat': ['eat_01', 'eat_04', 'eat_02'], 'Attack': ['monster.2', 'monster.3', 'monster.4', 'fastzombie1'],
    'Hurt': ['monster-5', 'monster.1', 'monster-13', 'hurt_01'], 'Notice': ['scream_01', 'monster.16', 'monster.9'], 'Stagger': ['monster.13', 'monster.14', 'monster.5'],
    'Death': ['monster.7', 'monster.11', (ghoul, 12, 1.7)]}, low=160)
# Drowned: the same dead, heard through water.
voice('Drowned', 1.2, {
    'Idle': [(darsy, 0, 1.8), (darsy, 1, 1.8), (darsy, 2, 1.8)], 'Gloat': z(5, 7, 1), 'Attack': z(24, 13, 9, 10), 'Hurt': z(3, 6, 11, 14),
    'Notice': [(darsy, 3, 1.1), 'undead-2', 'zombienoise1'], 'Stagger': z(12, 4, 22), 'Death': ['undead-2', (darsy, 6, 1.0), 'zombienoise3']}, change=gurgle, high=5000)
# Hulking: a great slow chest.
voice('Hulking', 1.18, {
    'Idle': [(trollish, 0, 1.6), (trollish, 3, 1.6), (trollish, 6, 1.5)], 'Gloat': ['giant3', 'ogre2', 'giant4'], 'Attack': ['giant1', 'giant2', 'giant5', 'ogre4'],
    'Hurt': ['ogre1', 'ogre3', 'ogre5', 'grunt_03'], 'Notice': [(roars, 0, 1.5), (roars, 1, 1.4), (roars, 3, 1.4)], 'Stagger': ['ogre2', 'giant3', 'troll_02'],
    'Death': [(roars, 2, 1.6), (roars, 4, 1.8), (roars, 5, 1.4)]}, low=45, high=7000, weight=-5)
# Living men. The gunman is the deeper of the two; the cutthroat is quick and sharp.
voice('Brigand', 1.07, {
    'Gloat': ['human_07', 'human_06', 'grunt_01'], 'Attack': [(man, 0, 0.6), (man, 3, 0.6), (man, 11, 0.6), (man, 16, 0.5)], 'Hurt': [(man, 5, 0.6), (man, 10, 0.6), (man, 12, 0.6), (man, 17, 0.6)],
    'Notice': ['human_03', 'human_02', 'human_05'], 'Stagger': [(man, 13, 0.8), (man, 14, 0.8), (man, 8, 0.8)], 'Death': [(man, 1, 1.6), (man, 6, 1.6), (man, 9, 1.6)]}, weight=-10)
voice('Cutthroat', 0.93, {
    'Gloat': ['human_01', 'human_08', 'human_04'], 'Attack': [(man, 11, 0.5), (man, 15, 0.5), (man, 0, 0.5), (man, 18, 0.5)], 'Hurt': [(man, 12, 0.5), (man, 4, 0.5), (man, 17, 0.5), (man, 10, 0.5)],
    'Notice': ['human_04', 'human_08', 'human_01'], 'Stagger': [(man, 8, 0.7), (man, 14, 0.7), (man, 5, 0.7)], 'Death': [(man, 2, 1.5), (man, 7, 1.5), (man, 15, 1.3)]}, low=130)
# A gaunt war dog.
voice('Hound', 1.22, {
    'Idle': ['dog-grumble', 'dog-growl', 'mnstr6', 'mnstr9'], 'Gloat': ['bite-small', 'bite-small2', 'dog-snarl'], 'Attack': ['dog-snarl', 'Dog Bark 2', 'Dog Bark 3', 'wolfman', 'Dog Bark'],
    'Hurt': [('Sad Dog.wav', 0, 0.45), ('dog 1.wav', 1, 0.5), 'hurt_04', 'barking_02'], 'Notice': [('dog 1.wav', 0, 1.0), ('dog.wav', 0, 1.0), ('dog 2.wav', 1, 1.0)],
    'Stagger': [('dog.wav', 2, 0.8), 'mnstr14', 'mnstr11'], 'Death': [('Sad Dog.wav', 0, 1.5), ('Sad Dog 1.wav', 0, 1.6), 'howl']}, weight=-8)
# Too many legs, and something wet inside.
voice('Crawler', 1.12, {
    'Idle': ['bug_01', 'bug_04', 'bug_10', 'misc_18'], 'Gloat': ['slime8', 'eat_03', 'spit_02'], 'Attack': ['spit_01', 'attack_02', 'attack_03', 'bug_08'],
    'Hurt': ['slime_04', 'bug_02', 'slime_01', 'alien_12'], 'Notice': ['alien_04', 'monster_01', 'alien_03'], 'Stagger': ['slime_05', 'monster_05', 'misc_13'],
    'Death': ['die_04', 'die_02', 'monster_19']}, change=lambda d, i: mix((d, -12, 0), (piece('slime' + str(1 + i), 0.4, 1.35), -18, 0.04)))
# Old bones that remember a voice.
voice('Warden', 1.25, {
    'Idle': shade(8, 9, 7), 'Gloat': shade(1, 2, 3), 'Attack': shade(4, 5, 14, 15), 'Hurt': shade(1, 3, 14, 2), 'Notice': shade(6, 10, 13), 'Stagger': shade(11, 15, 5), 'Death': shade(12, 9, 8)},
      change=lambda d, i: room(mix((d, -12, 0), (piece(str(i % 10), 0.12, 1.2), -20, 0.02), (piece(str((i + 3) % 10), 0.12, 1.4), -23, 0.14)), 0.5, 0.25, 3000, i), low=55, weight=-5)
# A big man, long dead, inside a steel helm.
voice('Knight', 1.24, {
    'Idle': ['snore_02', 'breath', 'ghostbreath'], 'Gloat': ['grunt_06', 'giant4', 'monster_20'], 'Attack': ['ogre4', 'giant1', 'mnstr10', 'mnstr13'], 'Hurt': ['ogre1', 'ogre5', 'mnstr2', 'mnstr3'],
    'Notice': [(roars, 1, 1.2), 'giant2', (roars, 3, 1.2)], 'Stagger': ['mnstr5', 'giant5', 'ogre3'], 'Death': [(roars, 4, 1.7), (roars, 0, 1.6), 'mnstr14']}, change=lambda d, i: helm(d), low=50, high=6000, weight=-6)
# The Abbot fills his own hall.
voice('Abbot', 1.34, {
    'Idle': [(trollish, 1, 2.0), (trollish, 4, 1.8), (trollish, 9, 1.8)], 'Gloat': ['monster_20', 'mnstr14', 'shade8'], 'Attack': ['mnstr9', 'roar_05', 'roar_06', 'mnstr7'], 'Hurt': ['mnstr1', 'mnstr4', 'giant3', 'grunt_01'],
    'Notice': [(roars, 0, 1.6), (roars, 3, 1.6), (roars, 2, 1.6)], 'Stagger': ['mnstr5', 'mnstr9', 'giant2'], 'Death': [(roars, 4, 2.0), (roars, 2, 1.8), (roars, 5, 1.4)]},
      change=lambda d, i: room(d, 1.6, 0.3, 2400, 30 + i), low=40, high=7000, weight=-4)
# A chest that breathes: timber creaking round a wet mouth.
voice('Mimic', 1.15, {
    'Idle': ['snore', 'breath_02', 'mnstr8'], 'Gloat': ['eat_01', 'eat_04', 'burp_01'], 'Attack': ['Monster-1', 'Monster-3', 'Monster-5', 'monster-13'], 'Hurt': ['Monster-7', 'monster-17', 'Monster-8', 'monster-10'],
    'Notice': ['Monster-2', 'monster_17', 'monster.8'], 'Stagger': ['monster-14', 'monster_13', 'monster-11'], 'Death': ['monster_19', 'monster.7', 'monster.8']},
      change=lambda d, i: mix((d, -12, 0), (piece('bfh1_wood_breaking_0' + str(1 + i % 4), 0.35, 1.5, low=120, high=4500), -17, 0.0), (piece('bfh1_wood_hit_0' + str(1 + i % 3), 0.2, 1.4), -20, min(len(d) / R * 0.7, 0.5))), weight=-8)
# The Wraith: a cold voice from nowhere in particular.
voice('Wraith', 0.86, {
    'Idle': [('qubodup-GhostMoan02.wav', 0, 2.4), ('qubodup-GhostMoan03.wav', 0, 2.4), ('ghostbreath.flac', 0, 2.2)], 'Gloat': shade(7, 11, 13), 'Attack': shade(10, 12, 6, 5), 'Hurt': shade(1, 14, 15, 3),
    'Notice': ['ghost', 'scream_02', ('qubodup-GhostMoan05.wav', 0, 1.6)], 'Stagger': shade(8, 9, 12), 'Death': ['scream_02', ('qubodup-GhostMoan01.wav', 0, 2.4), 'ghost']},
      change=lambda d, i: spectral(d, 1.4, 60 + i), low=140, high=8000)
