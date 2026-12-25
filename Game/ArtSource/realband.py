"""Tavern songs for the hideout (0.19.x) in which every sound is a recording of a real instrument, hand or boot. Only two
things are worked out in code: the playing (which take of a note, how hard, exactly when) and the echo of the room they sit in.

Run:  blender -b --factory-startup -P realband.py -- <folder> <recordings> [names]
The recordings are all CC0, and live outside the project in DeepfallAudioSources/music:
  guitar       Spanish classical guitar, by Roberto, FreePats
  vcsl         folk harp, strumstick, frame drum, tambourine: Versilian Community Sample Library, by Versilian Studios
  vsco2        cello section and solo violin: VSCO 2 Community Edition, by Versilian Studios
  doublebass, zither, lyre, body (stomps and claps)    D. Smolken and Karoryfer Samples, at github.com/sfzinstruments
Plucked strings and drums lead, because a single plucked note is a whole performance; bowed ones only hold long notes behind.
"""
import glob, os, re, sys, wave
import numpy as np
import aud
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import theme
from theme import R, band, heard, level, rms

out, MUSIC = theme.out, theme.NOTES
theme.NOTES = os.path.join(MUSIC, 'vsco2')
rng = np.random.default_rng(1225)
STEPS = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def key(note):
    return STEPS[note[0]] + note.count('#') - note[1:].count('b') + 12 * (int(note[-1]) + 1)


# ---------------------------------------------------------------- the recordings
# Folder, which files, how far the names are from the true octave, and the marks for soft, middling and hard playing.
KINDS = {'guitar': ('guitar/*/samples', '', 1, ('',)), 'zither': ('zither', '_mel_', 1, ('',)), 'lyre': ('lyre', '_finger_', 1, ('',)),
         'harp': ('vcsl/harp', 'Normal', 2, ('_v2', '_v3')), 'stick': ('vcsl/strumstick', '_Main_', 2, ('_vl1', '_vl2', '_vl3')),
         'bass': ('doublebass', 'pizz_', 1, ('_p[a-d]$', '_m[a-d]$', '_f[a-d]$')), 'violin': ('vsco2/violin', '_p$', 1, ('',)), 'cello': ('vsco2/cello', '_v1_1', 2, ('',))}
BOWED = {'violin', 'cello'}
SHELF, LOADED, LAST = {}, {}, {}


def shelf(kind):
    if kind not in SHELF:
        folder, only, octave, layers = KINDS[kind]
        SHELF[kind] = [[] for _ in layers]
        for path in sorted(glob.glob(os.path.join(MUSIC, folder, '*.*'))):
            name = os.path.splitext(os.path.basename(path))[0]
            if path.endswith(('.wav', '.flac')) and re.search(only, name):
                step, bend, number = re.search(r'(?<![A-Za-z])([A-Ga-g])([#b]?)(\d)(?!\d)', name).groups()
                at = STEPS[step.upper()] + (bend == '#') - (bend == 'b') + 12 * (int(number) + octave)
                for i, layer in enumerate(layers):
                    if re.search(layer, name):
                        SHELF[kind][i].append((at, path))
    return SHELF[kind]


def load(path, at, bowed):
    """A recording from just before it speaks, at an even loudness, and how fast to play it to be in tune."""
    if path not in LOADED:
        s = aud.Sound(path)
        rate, d = int(s.specs[0]), s.data().astype(float)
        if d.shape[1] == 1:
            d = np.repeat(d, 2, 1)
        w = rate // 200
        e = np.sqrt(np.array([np.mean(d[i:i + w] ** 2) for i in range(0, min(len(d), 3 * rate) - w, w)]))
        d = d[max(0, int(np.argmax(e > e.max() * (0.3 if bowed else 0.06))) - 1) * w:]
        a, b = (0.2, 1.6) if bowed else (0, 0.35)
        size = np.sqrt(np.mean(d[int(a * rate):int(b * rate)] ** 2))
        part, n, want = d[int(a * rate):int((6 if bowed else 1.2) * rate)].mean(1), 1 << 19, 440 * 2 ** ((at - 69) / 12)
        f, tries = np.abs(np.fft.rfft(part * np.hanning(len(part)), n)), want * 2 ** (np.arange(-45, 46) / 1200)
        score = sum(np.sqrt(f[np.minimum((tries * k * n / rate).round().astype(int), len(f) - 1)]) for k in range(1, 7))
        score = np.convolve(np.pad(score, 6, 'edge'), np.hanning(15)[1:-1], 'valid')
        LOADED[path] = d / size * 0.1, rate / R * want / tries[score.argmax()]
    return LOADED[path]


def choose(kind, at, hard):
    """A take at this pitch and strength, never the one just used: if there's only one, a neighbour's is borrowed."""
    layers = shelf(kind)
    layer = layers[min(len(layers) - 1, int(np.clip(hard + rng.normal(0, 0.05), 0, 0.999) * len(layers)))]
    away = sorted({abs(a - at) for a, _ in layer})
    assert away[0] <= 2, f'{kind} has nothing near {at}'
    pool = [(a, p) for a, p in layer if abs(a - at) == away[0]]
    if len(pool) < 2 and kind not in BOWED:
        pool += [(a, p) for a, p in layer if away[0] < abs(a - at) <= 2]
    fresh = [t for t in pool if t[1] != LAST.get((kind, at))] or pool
    a, path = fresh[rng.integers(len(fresh))]
    LAST[kind, at] = path
    return a, path


def sound(kind, at, seconds, hard, let=0.09):
    a, path = choose(kind, at, hard)
    d, by = load(path, a, kind in BOWED)
    by *= 2 ** ((at - a + rng.normal(0, 0.015)) / 12)
    x = np.arange(int((seconds + let) * R)) * by
    x = x[x < len(d) - 2]
    d = d[:int(x[-1]) + 3]
    d = np.stack([np.interp(x, np.arange(len(d)), d[:, c]) for c in (0, 1)], 1)
    # A softer touch is a duller one.
    dull = 0.38 * (1 - min(1, hard)) if kind not in BOWED else 0
    d[1:] = (1 - dull) * d[1:] + dull * d[:-1]
    t, end = np.arange(len(d)) / R, len(d) / R
    d *= np.clip((end - t) / let, 0, 1)[:, None]
    if kind in BOWED:
        d *= (np.minimum(1, t / 0.18) * (0.8 + 0.3 * np.sin(np.pi * np.clip(t / end, 0, 1))))[:, None]
    return d * hard


HITS = {}


def hit(folder, only, hard):
    """A take of a drum, a boot or a pair of hands, never the same one twice running."""
    if (folder, only) not in HITS:
        HITS[folder, only] = []
        for path in sorted(glob.glob(os.path.join(MUSIC, folder, '*.wav'))):
            if re.search(only, os.path.basename(path)):
                s = aud.Sound(path)
                rate, d = int(s.specs[0]), s.data().astype(float)
                d = d if d.shape[1] == 2 else np.repeat(d, 2, 1)
                loud = np.abs(d).max(1)
                d = d[max(0, int(np.argmax(loud > loud.max() * 0.06)) - 60):][:int(1.3 * rate)]
                x = np.arange(0, len(d) - 1, rate / R)
                d = np.stack([np.interp(x, np.arange(len(d)), d[:, c]) for c in (0, 1)], 1)
                d[-4000:] *= np.linspace(1, 0, min(4000, len(d)))[:, None]
                HITS[folder, only].append(d / np.abs(d).max())
    takes = HITS[folder, only]
    fresh = [i for i in range(len(takes)) if i != LAST.get((folder, only))] or [0]
    LAST[folder, only] = fresh[rng.integers(len(fresh))]
    return takes[LAST[folder, only]] * hard


# ---------------------------------------------------------------- the room
ROOM, EARS = np.array([8.6, 6.3, 3.1]), np.array([[4.15, 1.5, 1.6], [4.45, 1.5, 1.6]])
HALL, HALL_EARS, NEARER = np.array([15.4, 11.3, 6.2]), np.array([[7.35, 3.8, 1.6], [7.65, 3.8, 1.6]]), np.array([3.2, 2.3, 0])
# Who sits where (metres), how loud they are beside the tune (dB), the band they're kept to, and how late they tend to play.
SEATS = {'lead': ((3.7, 3.0, 1.1), 0, 70, 9000, -0.004), 'guitar': ((5.3, 3.2, 1.1), -6, 70, 8000, 0.0), 'zither': ((2.6, 3.6, 1.0), -4, 150, 7500, 0.003),
         'lyre': ((6.3, 3.6, 1.1), -7, 150, 9000, 0.004), 'stick': ((6.0, 2.8, 1.1), -9, 120, 7000, 0.002), 'harp': ((1.9, 4.4, 1.2), -9, 100, 9000, 0.0),
         'bass': ((4.5, 4.6, 1.0), -5, 35, 3500, 0.006), 'frame': ((3.2, 4.4, 1.0), -7, 45, 9000, 0.001), 'tamb': ((3.0, 4.3, 1.3), -19, 500, 13000, 0.003),
         'boots': ((5.0, 5.0, 0.1), -12, 58, 5000, 0.008), 'hands': ((6.6, 5.0, 1.3), -13, 150, 9000, 0.006), 'violin': ((6.9, 4.4, 1.5), -11, 190, 5000, 0.0),
         'cello': ((1.6, 5.2, 0.9), -12, 60, 2200, 0.0), 'mugs': ((5.6, 4.0, 0.8), -17, 200, 6000, 0.005),
         'song': ((2.4, 4.0, 0.9), -5, 60, 3600, 0.0), 'organ': ((4.6, 6.0, 2.6), -15, 60, 2600, 0.0)}


def echoes(seat, hall=False):
    """How a wooden room answers from this seat: every bounce off walls, floor and ceiling for nearly half a second."""
    r = np.random.default_rng(int(sum(seat) * 1000))
    where, ears, keeps, long = (HALL, HALL_EARS, (0.935, 0.93, 0.88), 1.9) if hall else (ROOM, EARS, (0.86, 0.84, 0.68), 0.5)
    seat = np.array(seat) + (NEARER if hall else 0)
    reach, n = long * 0.92 * 343, int(long * R)
    counts = [np.arange(-int(reach / (2 * s)) - 1, int(reach / (2 * s)) + 2) for s in where]
    m = np.stack(np.meshgrid(*counts, indexing='ij'), -1).reshape(-1, 3)
    total = np.zeros((3, 2, n))
    for flip in np.ndindex(2, 2, 2):
        flip = np.array(flip)
        at = (1 - 2 * flip) * np.array(seat) + 2 * m * where
        bounces = np.abs(2 * m - flip).sum(1)
        # Real walls aren't true, so each image is a little out of place.
        at = at + r.normal(0, 0.05, at.shape) * np.minimum(bounces, 3)[:, None]
        for ear in (0, 1):
            far = np.sqrt(((at - ears[ear]) ** 2).sum(1))
            i = (far / 343 * R).astype(int)
            ok = i < n
            for b, keep in enumerate(keeps):
                np.add.at(total[b, ear], i[ok], (keep ** bounces[ok] / np.maximum(far[ok], 0.5)) * np.where(r.random(ok.sum()) < 0.12, -1, 1))
    low, mid, high = (band(total[b].T, *edges, 0.6) for b, edges in enumerate(((25, 500), (500, 3200), (3200, 18000))))
    fade = np.clip((n - np.arange(n)) / ((0.4 if hall else 0.06) * R), 0, 1)[:, None]
    return (low + mid + high) * fade


# ---------------------------------------------------------------- the band
CHORDS = {'G': 'G2 B2 D3 G3 B3 G4', 'C': 'C3 E3 G3 C4 E4 G4', 'D': 'D3 A3 D4 F#4 A4', 'Em': 'E2 B2 E3 G3 B3 E4', 'Am': 'A2 E3 A3 C4 E4', 'A': 'A2 E3 A3 C#4 E4', 'Bm': 'B2 F#3 B3 D4 F#4'}
HARP = {'G': 'G3 B3 D4 G4 B4', 'C': 'G3 C4 E4 G4 C5', 'D': 'A3 D4 F#4 A4 D5', 'Em': 'G3 B3 E4 G4 B4', 'Am': 'A3 C4 E4 A4 C5', 'A': 'A3 C#4 E4 A4 C#5', 'Bm': 'F#3 B3 D4 F#4 B4'}
STICK = {'G': 'D3 G3 B3 D4', 'C': 'E3 G3 C4 E4', 'D': 'D3 A3 D4 F#4', 'A': 'E3 A3 C#4 E4', 'Em': 'E3 B3 E4 G4', 'Bm': 'F#3 B3 D4 F#4', 'Am': 'E3 A3 C4 E4'}
BASS = {'G': 'G1 D2', 'C': 'C2 G1', 'D': 'D2 A1', 'A': 'A1 E2', 'Em': 'E2 B1', 'Bm': 'B1 F#2', 'Am': 'A1 E2'}
# What a guitarist's right hand does in a bar of three: when, which strings, how hard.
PICKS = (((0, (0,), 0.85), (1, (2, 3, 4), 0.5), (2, (2, 3, 4), 0.44)),
         ((0, (0,), 0.85), (1, (2, 3, 4), 0.52), (2, (3, 4), 0.42), (2.5, (2,), 0.32)),
         ((0, (0,), 0.82), (0.5, (2,), 0.36), (1, (3,), 0.44), (1.5, (4,), 0.46), (2, (3,), 0.4), (2.5, (2,), 0.34)),
         ((0, (0, 4), 0.85), (1, (2, 3), 0.46), (2, (1,), 0.52), (2.5, (2, 3), 0.36)))


class Song:
    def __init__(self, bars, speed, scale, bar=3, step=0.5, loop=0, lean=None, tail=2.5, hall=False):
        self.bar, self.step, self.per, self.loop, self.tail, self.hall = bar, step, round(bar / step), loop, tail, hall
        rng.bit_generator.state = np.random.default_rng(1225).bit_generator.state
        LAST.clear()
        beats = bars * bar
        # The time breathes: a slow drift, a little weight at the end of each line, and a push into the chorus.
        drift = np.interp(np.arange(beats), np.arange(0, beats + 3 * bar, 3 * bar), np.clip(rng.normal(0, 0.012, len(np.arange(0, beats + 3 * bar, 3 * bar))), -0.022, 0.022))
        each = 60 / speed * (1 + drift)
        for line in range(2, bars, 8) if lean is None else ():
            each[min(beats - 1, (line + 8) * bar - 1)] *= 1.05
        for beat, much in (lean or {}).items():
            each[beat] *= much
        if loop:
            # Exactly this long, and joined end to beginning: whatever still rings at the end rings on over the start.
            self.clock = np.concatenate([[0], np.cumsum(each)]) * loop / each.sum()
        else:
            if lean is None:
                each[beats - 3:] *= (1.02, 1.06, 1.1)
            self.clock = np.concatenate([[0.05], 0.05 + np.cumsum(each)])
        self.beats = beats
        need = int((self.clock[-1] + (tail + 0.1)) * R)
        self.n = min(m for m in (2 ** a * 3 ** b * 5 ** c for a in range(4, 22) for b in range(9) for c in range(6)) if m >= need)
        self.n = round(loop * R) if loop else self.n
        self.seats, self.scale = {}, {key(n + '4') % 12 for n in scale.split()}

    def at(self, beat):
        if self.loop and beat > self.beats:
            return self.loop + self.at(beat - self.beats)
        # In a waltz the second beat comes a hair early.
        early = 0.011 if self.bar == 3 and abs(beat % 3 - 1) < 0.01 else 0
        return float(np.interp(beat, np.arange(self.beats + 1), self.clock)) + max(0, beat - self.beats) * 0.4 - early

    def put(self, who, d, when, loose=0.006):
        into = self.seats.setdefault(who, np.zeros((self.n, 2)))
        when += SEATS[who][4] + np.clip(rng.normal(0, loose), -0.02, 0.02)
        if self.loop:
            i = int(when * R) % self.n
            into[i:i + len(d)] += d[:self.n - i]
            into[:max(0, len(d) - (self.n - i))] += d[self.n - i:]
            return
        i = int(max(0, when) * R)
        d = d[:self.n - i]
        into[i:i + len(d)] += d

    def note(self, who, kind, at, beat, beats, hard, ring=0.03, late=0.0, let=0.09, loose=0.006):
        self.put(who, sound(kind, at, self.at(beat + beats) - self.at(beat) + ring, hard, let), self.at(beat) + late, loose)

    def tune(self, who, kind, text, bar, hard=0.8, octave=0, graces=0.2, shiver=False, ring=None):
        """A tune, six half beats to the bar: the first beat leans, the phrase swells and falls, and long notes ring. With 'shiver',
        long notes are picked over and over, quickly, as a mandolin player does."""
        marks = text.replace('|', ' ').split()
        for i, name in enumerate(marks):
            if name in '-.':
                continue
            count = 1
            while i + count < len(marks) and marks[i + count] == '-':
                count += 1
            beat, at = bar * self.bar + i * self.step, key(name) + 12 * octave
            much = hard * (1.12 if i % self.per == 0 else 0.96 if i % (3 if self.step == 1 else 2) == 0 else 0.82) * (0.92, 1.0, 1.08, 0.97)[i // self.per % 4] * rng.uniform(0.9, 1.07)
            if count >= 2 and kind not in BOWED and rng.random() < graces:
                near = next(at + s for s in ((1, 2, 3) if rng.random() < 0.5 else (-1, -2, -3)) if (at + s) % 12 in self.scale)
                # No grace note where the instrument has no string for it.
                if all(min(abs(a - near) for a, _ in layer) <= 2 for layer in shelf(kind)):
                    self.put(who, sound(kind, near, 0.05, much * 0.6, 0.03), self.at(beat) - 0.062, 0.004)
            long = self.at(beat + count * self.step) - self.at(beat)
            if shiver and long > 0.45:
                when, k = 0.0, 0
                while when < long - 0.05:
                    swell = 0.62 + 0.2 * np.sin(np.pi * when / long) if k else 1.0
                    self.put(who, sound(kind, at, 0.13, min(1.0, much * swell * rng.uniform(0.88, 1.06) * (1 if k % 2 == 0 else 0.86)), 0.05), self.at(beat) + when, 0.003)
                    when, k = when + 0.086 * rng.uniform(0.93, 1.07), k + 1
                continue
            self.note(who, kind, at, beat, count * self.step, min(1.1, much), ring if ring is not None else 0.25 if count >= 4 else 0.05, let=0.3 if kind in BOWED else 0.12 if ring is None else 0.6)

    def strings(self, who, kind, notes, beat, beats, hard, roll, up=False):
        """Several strings at a stroke, a few thousandths of a second apart."""
        gap = roll * rng.uniform(0.7, 1.4)
        for i, at in enumerate(reversed(notes) if up else notes):
            self.note(who, kind, at, beat, beats, hard * rng.uniform(0.82, 1.05) * (1 - 0.04 * i), 0.02, i * gap, 0.11, 0.0025)

    def bow(self, who, kind, text, bar, step=0.5, hard=0.8, ease=0.5, let=0.9):
        """Long bowed or blown notes, each running under the start of the next. 'step' is how many beats a mark lasts."""
        marks = text.replace('|', ' ').split()
        for i, name in enumerate(marks):
            if name in '-.':
                continue
            count = 1
            while i + count < len(marks) and marks[i + count] == '-':
                count += 1
            beat = bar * self.bar + i * step
            self.put(who, theme.held(kind, name, self.at(beat + count * step) - self.at(beat), hard * rng.uniform(0.93, 1.05), ease, let), self.at(beat) - ease * 0.3)

    def harp_rolls(self, *chords, hard=0.5):
        for chord, bar in chords:
            for k, n in enumerate(DARK[chord].split()):
                self.note('harp', 'harp', key(n), bar * self.bar, 5, hard * (0.8 + 0.05 * k), 0.6, k * 0.085, 0.8)

    def guitar(self, chords, bar, hard=0.75, busy=0.4):
        for i, chord in enumerate(chords.split()):
            notes = [key(n) for n in CHORDS[chord].split()]
            pick = PICKS[3 if i % 8 == 7 else 2 if rng.random() < busy else rng.integers(2)]
            for beat, strings, much in pick:
                these = [notes[min(s, len(notes) - 1)] for s in strings]
                self.strings('guitar', 'guitar', these, (bar + i) * 3 + beat, 3 - beat if beat == 0 else 0.95, much * hard, 0.007)

    def strums(self, chords, bar, hard=0.6):
        for i, chord in enumerate(chords.split()):
            notes, at = [key(n) for n in STICK[chord].split()], (bar + i) * 3
            self.strings('stick', 'stick', notes, at + 1, 0.9, hard * rng.uniform(0.9, 1.05), 0.012)
            self.strings('stick', 'stick', notes[1:], at + 2, 0.45 if i % 2 else 0.9, hard * 0.86, 0.011)
            if i % 2:
                self.strings('stick', 'stick', notes[1:], at + 2.5, 0.45, hard * 0.6, 0.009, True)

    def harp(self, chords, bar, hard=0.6, flow=True):
        for i, chord in enumerate(chords.split()):
            notes, at = [key(n) for n in HARP[chord].split()], (bar + i) * self.bar
            if i % 4 == 0:
                for k, n in enumerate(notes):
                    self.note('harp', 'harp', n, at, 2.8, hard * (0.7 + 0.08 * k), 0.4, k * 0.055, 0.3)
            elif flow:
                for k, s in enumerate((0, 2, 3, 4, 3, 2)):
                    if k == 0 or rng.random() < 0.82:
                        self.note('harp', 'harp', notes[s], at + k / 2, 1.4, hard * (0.75 if k == 0 else 0.5) * rng.uniform(0.85, 1.1), 0.25, let=0.3)

    def bass(self, chords, bar, hard=0.7):
        chords = chords.split()
        for i, chord in enumerate(chords):
            roots, at = [key(n) for n in BASS[chord].split()], (bar + i) * 3
            low = roots[i % 2] if i and chords[i - 1] == chord else roots[0]
            walk = i % 4 == 3 and i + 1 < len(chords)
            self.note('bass', 'bass', low, at, 1.7 if walk else 2.5, hard * rng.uniform(0.9, 1.08), let=0.14)
            if walk:
                # Two steps up or down into the next chord.
                to = key(BASS[chords[i + 1]].split()[0])
                way = -1 if to > low else 1
                step = next(s for s in (2, 1, 3) if (to + way * s) % 12 in self.scale)
                self.note('bass', 'bass', to + way * step, at + 2, 0.9, hard * 0.75, let=0.1)

    def drums(self, chords, bar, hard=0.7, boots=0.0, tamb=0.0, claps=''):
        for i in range(len(chords.split())):
            at, swell = (bar + i) * 3, hard * (0.92, 1.0, 1.05, 0.98)[i % 4]
            big = 'DrumL_Hit_v3' if hard > 0.6 else 'DrumL_Hit_v2'
            self.put('frame', hit('vcsl/frame', big, swell * rng.uniform(0.88, 1.05)), self.at(at))
            for beat, much in ((1, 0.4), (2, 0.34)) + (((2.5, 0.2),) if i % 2 else ()) + (((1.5, 0.18),) if i % 8 == 6 else ()):
                self.put('frame', hit('vcsl/frame', 'DrumS_Hit_v3|DrumS_HitMuted_v3' if hard > 0.6 else 'DrumS_Hit_v2|DrumS_HitMuted_v2', swell * much * rng.uniform(0.8, 1.15)), self.at(at + beat))
            if i % 8 == 7:
                for beat, much in ((1.5, 0.3), (2, 0.42), (2.5, 0.5)):
                    self.put('frame', hit('vcsl/frame', 'DrumL_HitMuted_v3', swell * much), self.at(at + beat))
            for beat, much in ((1, 1.0), (2, 0.8)) if tamb else ():
                self.put('tamb', hit('vcsl/tambourine', 'Hit_v2|Shake', tamb * much * rng.uniform(0.75, 1.1)), self.at(at + beat))
            if boots:
                # Four people, each a little out.
                for _ in range(4):
                    self.put('boots', hit('body', '^stomp_._vl2|halfstomp_._vl2', boots * rng.uniform(0.6, 1.0)), self.at(at), 0.013)
            if str(i % 8 + 1) in claps:
                for beat in (1, 2):
                    for _ in range(5):
                        self.put('hands', hit('body', 'handclap_vl2|fingerclap_vl2', rng.uniform(0.6, 1.0)), self.at(at + beat), 0.012)

    def last(self, chord, bar):
        """Everyone lands together, and lets it ring."""
        at, long = bar * self.bar, 2 * self.bar
        self.strings('guitar', 'guitar', [key(n) for n in CHORDS[chord].split()], at, long, 0.8, 0.02)
        self.strings('stick', 'stick', [key(n) for n in STICK[chord].split()], at, long, 0.6, 0.017)
        for k, n in enumerate(HARP[chord].split()):
            self.note('harp', 'harp', key(n), at, long, 0.6, 0.4, 0.03 + k * 0.05, 0.4)
        self.note('bass', 'bass', key(BASS[chord].split()[0]), at, long - 1, 0.85, let=0.3)
        self.put('frame', hit('vcsl/frame', 'DrumL_Hit_v3', 0.9), self.at(at))
        for _ in range(5):
            self.put('boots', hit('body', '^stomp_._vl2', rng.uniform(0.7, 1.0)), self.at(at), 0.012)

    def finish(self, name, tweak=None):
        near, room = np.zeros((self.n, 2)), np.zeros((self.n, 2))
        for who, d in self.seats.items():
            seat, db, low, high, _ = SEATS[who]
            d = band(d, low, high)
            d *= 10 ** ((db + (tweak or {}).get(who, 0)) / 20) / heard(d)
            # A microphone near each player, and a pair across the room that hears them all.
            a = np.clip((seat[0] - 4.3) / 4.3, -0.8, 0.8) * 0.75
            turn = (a + 1) * np.pi / 4
            near += (d * 0.45 + d.mean(1, keepdims=True) * 0.55) * np.array([np.cos(turn), np.sin(turn)]) * 1.414
            f = np.fft.rfft(d.mean(1))
            wet = echoes(seat, self.hall)
            room += np.stack([np.fft.irfft(f * np.fft.rfft(wet[:, ear], self.n), self.n) for ear in (0, 1)], 1)
            self.seats[who] = d
        room *= np.sqrt((near ** 2).mean() / (room ** 2).mean())
        d = band(near * 0.8 + room * (0.6 if self.hall else 0.5), 32, 15000)
        m = int(self.tail * 0.64 * R)
        end = self.n if self.loop else min(self.n, int((self.clock[-1] + self.tail) * R))
        d = d[:end]
        if not self.loop:
            d[-m:] *= (np.linspace(1, 0, m) ** 1.5)[:, None]
        # The peaks are rounded off a little, as tape would.
        d = level(d, -20)
        d = level(np.tanh(d / 0.7) * 0.7, -21)
        with wave.open(os.path.join(out, name + '.wav'), 'wb') as file:
            file.setparams((2, 2, R, 0, 'NONE', 'none'))
            file.writeframes((d * 32767).astype('<i2').tobytes())
        if self.loop:
            aud.Sound.buffer(np.ascontiguousarray(d.astype(np.float32)), R).write(os.path.join(out, name + '.ogg'), R, aud.CHANNELS_STEREO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 160000)
            print(f'JOIN {name} {np.abs(d[0] - d[-1]).max():.4f}, where neighbours differ by up to {np.abs(np.diff(d[:4000], axis=0)).max():.4f}')
        if os.environ.get('PARTS'):
            for who, p in self.seats.items():
                p = p[:end].mean(1)
                print(f'PART {who:7s}', ' '.join(f'{20 * np.log10(np.sqrt(np.mean(c ** 2)) + 1e-4):4.0f}' for c in np.array_split(p, 10)), f' peak {np.abs(p).max():.1f}')
        print(f'MADE {name:26s} {len(d) / R:5.1f}s  loud {rms(d):6.1f}  peak {20 * np.log10(np.abs(d).max()):5.1f}  sixths {" ".join(f"{rms(p):.0f}" for p in np.array_split(d, 6))}')


# How a rowdier band drives each kind of bar: three beats, four beats, or a jig's six quick ones. When, what, how hard.
RHYTHMS = {
    3: dict(picks=(((0, (0,), 0.9), (1, (1, 2, 3, 4), 0.6), (2, (1, 2, 3, 4), 0.54)), ((0, (0,), 0.9), (1, (1, 2, 3, 4), 0.6), (2, (2, 3, 4), 0.5), (2.5, (3, 4), 0.36))),
            strums=((0, 0.45, False), (1, 1.0, False), (2, 0.86, False), (2.5, 0.55, True)), bass=((0, 0, 2.4),), big=((0, 1.0),), small=((1, 0.46), (2, 0.4), (2.5, 0.2)),
            boots=(0,), claps=(1, 2), tamb=((1, 1.0), (2, 0.8), (2.5, 0.45)), mugs=((0, 1.0), (1, 0.7), (2, 0.8))),
    4: dict(picks=(((0, (0,), 0.9), (1, (1, 2, 3, 4), 0.62), (2, (1,), 0.74), (3, (1, 2, 3, 4), 0.6)), ((0, (0,), 0.9), (1, (1, 2, 3, 4), 0.62), (1.5, (3, 4), 0.32), (2, (1,), 0.74), (3, (1, 2, 3, 4), 0.6), (3.5, (3, 4), 0.36))),
            strums=((1, 1.0, False), (1.5, 0.5, True), (3, 1.0, False), (3.5, 0.6, True)), bass=((0, 0, 1.6), (2, 1, 1.6)), big=((0, 1.0), (2, 0.74)), small=((1, 0.5), (1.5, 0.18), (3, 0.52), (3.5, 0.24)),
            boots=(0, 2), claps=(1, 3), tamb=((0.5, 0.4), (1, 1.0), (2.5, 0.4), (3, 1.0)), mugs=((0, 1.0), (1, 0.8), (2, 1.0))),
    6: dict(picks=(((0, (0,), 0.9), (2, (1, 2, 3, 4), 0.52), (3, (1,), 0.74), (5, (1, 2, 3, 4), 0.5)), ((0, (0,), 0.9), (1, (3,), 0.3), (2, (2, 3, 4), 0.5), (3, (1,), 0.74), (4, (3,), 0.32), (5, (2, 3, 4), 0.5))),
            strums=((0, 0.8, False), (2, 0.55, True), (3, 1.0, False), (5, 0.6, True)), bass=((0, 0, 2.5), (3, 1, 2.3)), big=((0, 1.0), (3, 0.7)), small=((2, 0.36), (3, 0.3), (5, 0.42), (4, 0.15)),
            boots=(0, 3), claps=(3,), tamb=((0, 0.5), (2, 0.6), (3, 1.0), (5, 0.6)), mugs=((0, 1.0), (3, 1.0)))}


class Rowdy(Song):
    """The same players with a few drinks in them."""

    def drive(self, chords, bar, hard=0.8, strum=0.7, boots=0.7, claps='', tamb=0.0, mugs=''):
        chords, r = chords.split(), RHYTHMS[self.bar]
        for i, chord in enumerate(chords):
            at, swell = (bar + i) * self.bar, hard * (0.94, 1.0, 1.05, 1.0)[i % 4]
            notes, high, roots = [key(n) for n in CHORDS[chord].split()], [key(n) for n in STICK[chord].split()], [key(n) for n in BASS[chord].split()]
            for beat, strings, much in r['picks'][rng.integers(len(r['picks']))]:
                self.strings('guitar', 'guitar', [notes[min(s, len(notes) - 1)] for s in strings], at + beat, 0.9 * (2 if self.bar == 6 else 1), min(1, much * swell * 1.1), 0.007)
            for beat, much, up in r['strums'] if strum else ():
                self.strings('stick', 'stick', high[1:] if up else high, at + beat, 0.5 * (2 if self.bar == 6 else 1), min(1, strum * much * rng.uniform(0.9, 1.06)), 0.01, up)
            turn = i % 4 == 3 and i + 1 < len(chords)
            for beat, which, long in r['bass']:
                if len(r['bass']) == 1:
                    which = i % 2 if i and chords[i - 1] == chord else 0
                self.note('bass', 'bass', roots[which], at + beat, long * (0.7 if turn else 1), min(1, swell * (1 if beat == 0 else 0.86) * rng.uniform(0.92, 1.06)), let=0.12)
            if turn:
                to, last = key(BASS[chords[i + 1]].split()[0]), roots[r['bass'][-1][1]]
                way = -1 if to > last else 1
                self.note('bass', 'bass', to + way * next(s for s in (2, 1, 3) if (to + way * s) % 12 in self.scale), at + self.bar - 1, 0.9, swell * 0.8, let=0.08)
            for beat, much in r['big']:
                self.put('frame', hit('vcsl/frame', 'DrumL_Hit_v3', swell * much * rng.uniform(0.9, 1.05)), self.at(at + beat))
            for beat, much in r['small']:
                self.put('frame', hit('vcsl/frame', 'DrumS_Hit_v3|DrumS_HitMuted_v3', swell * much * rng.uniform(0.8, 1.15)), self.at(at + beat))
            if i % 8 == 7:
                for k in range(4):
                    self.put('frame', hit('vcsl/frame', 'DrumL_HitMuted_v3', swell * (0.28 + 0.09 * k)), self.at(at + self.bar - (4 - k) * self.step))
            for beat, much in r['tamb'] if tamb else ():
                self.put('tamb', hit('vcsl/tambourine', 'Hit_v2|Shake', tamb * much * rng.uniform(0.75, 1.1)), self.at(at + beat))
            for beat in r['boots'] if boots else ():
                for _ in range(5):
                    self.put('boots', hit('body', '^stomp_._vl2|halfstomp_._vl2', boots * rng.uniform(0.6, 1.0)), self.at(at + beat), 0.012)
            if claps == 'all' or str(i % 8 + 1) in claps:
                for beat in r['claps']:
                    for _ in range(6):
                        self.put('hands', hit('body', 'handclap_vl2|fingerclap_vl2', rng.uniform(0.6, 1.0)), self.at(at + beat), 0.011)
            if str(i % 8 + 1) in mugs:
                # Tankards on the table.
                for beat, much in r['mugs']:
                    for _ in range(2):
                        self.put('mugs', hit('vcsl/woodblock', 'click_f|click3_vl2', much * rng.uniform(0.6, 1.0)), self.at(at + beat), 0.01)


    def hush(self, chords, bar, hard=0.5):
        """The band sits down: picked strings, a long bass note and a soft hand on the drum."""
        chords = chords.split()
        for i, chord in enumerate(chords):
            at, notes = (bar + i) * self.bar, [key(n) for n in CHORDS[chord].split()]
            for beat, string, much in HUSH[self.bar]:
                self.note('guitar', 'guitar', notes[min(string, len(notes) - 1)], at + beat, 1.2, hard * much * rng.uniform(0.9, 1.08), 0.2, let=0.2)
            root = BASS[chord].split()[1 if i and chords[i - 1] == chord else 0]
            self.note('bass', 'bass', key(root), at, self.bar * 0.85, hard * 0.9, let=0.2)
            self.put('frame', hit('vcsl/frame', 'DrumL_Hit_v2', hard * 0.8), self.at(at))
            self.put('frame', hit('vcsl/frame', 'DrumS_Hit_v2', hard * 0.4), self.at(at + self.bar - 1))

    def crowd(self, bar, bars, hard):
        """The room starts up again before the band does."""
        for i in range(bars):
            for beat in RHYTHMS[self.bar]['boots']:
                for _ in range(5):
                    self.put('boots', hit('body', '^stomp_._vl2|halfstomp_._vl2', hard * (i + 1) / bars * rng.uniform(0.6, 1.0)), self.at((bar + i) * self.bar + beat), 0.013)
            for beat in RHYTHMS[self.bar]['claps'] if i >= bars / 2 else ():
                for _ in range(6):
                    self.put('hands', hit('body', 'handclap_vl2|fingerclap_vl2', hard * rng.uniform(0.6, 1.0)), self.at((bar + i) * self.bar + beat), 0.012)


HUSH = {3: ((0, 0, 0.95), (0.5, 2, 0.5), (1, 3, 0.6), (1.5, 4, 0.62), (2, 3, 0.55), (2.5, 2, 0.45)),
        4: ((0, 0, 0.95), (1, 2, 0.55), (1.5, 3, 0.5), (2, 4, 0.65), (3, 3, 0.5), (3.5, 2, 0.45))}
LOUD = {'boots': 3, 'hands': 3, 'stick': 2, 'violin': 1}


def last_orders_livelier():
    """The same tune, nearer closing time: quicker, with the boots going from the first bar and the whole room by the chorus."""
    verse = ('D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - C5 - A4 - | F#4 - - - A4 - | B4 - A4 - B4 - | G4 - - - D4 - |'
             'D4 - G4 A4 B4 - | D5 - - C5 B4 - | C5 - B4 - C5 D5 | E5 - - - - - | D5 E5 D5 C5 A4 - | F#4 - G4 - A4 - | G4 - - - B4 - | G4 - - - - -')
    chorus = ('E5 - - - - - | G5 - E5 - C5 - | D5 - - - - - | B4 - - - D5 - | C5 - B4 - C5 - | A4 - - - D5 - | B4 - A4 - B4 - | D5 - - - - - |'
              'E5 - - - F#5 - | G5 - E5 - C5 - | D5 - - C5 B4 - | G4 - - - B4 - | C5 - B4 - A4 - | F#4 - G4 - A4 - | G4 - - - B4 - | G4 - - - - -')
    under = ('C5 - - - - - | E5 - C5 - G4 - | B4 - - - - - | G4 - - - B4 - | A4 - G4 - A4 - | F#4 - - - F#4 - | G4 - F#4 - G4 - | B4 - - - - - |'
             'C5 - - - C5 - | E5 - C5 - G4 - | B4 - - A4 G4 - | E4 - - - G4 - | A4 - G4 - E4 - | D4 - D4 - F#4 - | D4 - - - G4 - | D4 - - - - -')
    s = Rowdy(34, 180, 'G A B C D E F#')
    s.drive('G G', 0, 0.75, 0.6, 0.8, 'all')
    s.drive('G G C C D D G G', 2, 0.72, 0.55, 0.6, mugs='48')
    s.drive('G G C C D D G G', 10, 0.8, 0.65, 0.7, '48', 0.7)
    s.drive('C C G G D D G G C C G Em Am D G', 18, 0.95, 0.85, 1.0, 'all', 1.0, '48')
    s.tune('lead', 'guitar', verse, 2, 0.88)
    s.tune('zither', 'zither', '|'.join(verse.split('|')[8:]), 10, 0.62, 1)
    s.harp('G G C C D D G G', 10, 0.55, False)
    s.tune('lead', 'guitar', chorus, 18, 0.98)
    s.tune('zither', 'zither', chorus, 18, 0.9, shiver=True)
    s.tune('lyre', 'lyre', under, 18, 0.85, graces=0.1)
    s.harp('C C G G D D G G C C G Em Am D G', 18, 0.65, False)
    s.tune('violin', 'violin', 'E5 - - - - - | - - - - - - | D5 - - - - - | B4 - - - - - | C5 - - - - - | A4 - - - - - | B4 - - - - - | - - - - - -', 26, 0.8)
    s.last('G', 33)
    s.finish('F4_Last_Orders_Livelier', LOUD)


VERSE = ('D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - C5 - A4 - | F#4 - - - A4 - | B4 - A4 - B4 - | G4 - - - D4 -',
         'D4 - G4 A4 B4 - | D5 - - C5 B4 - | C5 - B4 - C5 D5 | E5 - - - - - | D5 E5 D5 C5 A4 - | F#4 - G4 - A4 - | G4 - - - B4 - | G4 - - - - -',
         'D4 - G4 A4 B4 - | D5 - - C5 B4 - | C5 D5 C5 B4 C5 - | E5 - - - - - | D5 - C5 B4 A4 - | F#4 - - G4 A4 - | B4 C5 B4 A4 B4 - | G4 - - - D4 -')


def tavern_1():
    """Last Orders, finished: 110 bars in 110 seconds, joined end to beginning."""
    chorus = ('E5 - - - - - | G5 - E5 - C5 - | D5 - - - - - | B4 - - - D5 - | C5 - B4 - C5 - | A4 - - - D5 - | B4 - A4 - B4 - | D5 - - - - - |'
              'E5 - - - F#5 - | G5 - E5 - C5 - | D5 - - C5 B4 - | G4 - - - B4 - | C5 - B4 - A4 - | F#4 - G4 - A4 - | G4 - - - B4 - | G4 - - - - -')
    under = ('C5 - - - - - | E5 - C5 - G4 - | B4 - - - - - | G4 - - - B4 - | A4 - G4 - A4 - | F#4 - - - F#4 - | G4 - F#4 - G4 - | B4 - - - - - |'
             'C5 - - - C5 - | E5 - C5 - G4 - | B4 - - A4 G4 - | E4 - - - G4 - | A4 - G4 - E4 - | D4 - D4 - F#4 - | D4 - - - G4 - | D4 - - - - -')
    bows = ('E5 - - - - - | - - - - - - | D5 - - - - - | - - - - - - | A4 - - - - - | - - - - - - | B4 - - - - - | - - - - - - |'
            'E5 - - - - - | - - - - - - | D5 - - - - - | B4 - - - - - | C5 - - - - - | A4 - - - - - | B4 - - - - - | - - - - - -')
    middle = ('E4 - G4 - B4 - | B4 - - - A4 - | G4 - C5 - E5 - | D5 - - - B4 - | C5 - B4 - A4 - | B4 - - - G4 - | A4 - G4 - F#4 - | A4 - - - - - |'
              'E4 - G4 - B4 - | E5 - - - D5 - | C5 - D5 - E5 - | D5 - - - B4 - | C5 - D5 - C5 - | A4 - - - F#4 - | G4 - A4 - B4 - | D5 - - - - -')
    run = 'B4 - D5 - G5 - | D5 - B4 - G4 - | C5 - E5 - G5 - | E5 - - - C5 - | B4 - E5 - G5 - | E5 - C5 - A4 - | D5 - C5 - A4 - | F#4 - A4 - D5 -'
    said, sung, soft = 'G G C C D D G G', 'C C G G D D G G C C G Em Am D G G', 'Em Em C G Am Em D D Em Em C G Am D G D'
    s = Rowdy(110, 180, 'G A B C D E F#', loop=110)
    s.drive('G G', 0, 0.75, 0.6, 0.8, 'all')
    s.drive(said, 2, 0.72, 0.55, 0.6, mugs='48')
    s.drive(said, 10, 0.8, 0.65, 0.7, '48', 0.7)
    s.tune('lead', 'guitar', VERSE[0] + ' | ' + VERSE[1], 2, 0.88)
    s.tune('zither', 'zither', VERSE[1], 10, 0.62, 1)
    s.harp(said, 10, 0.55, False)
    for bar, much in ((18, 0.94), (58, 0.93), (90, 1.0)):
        s.drive(sung, bar, much, 0.85 * much, much, 'all', 0.95 * much, '48')
        s.tune('lead', 'guitar', chorus, bar, 0.98)
        s.tune('zither', 'zither', chorus, bar, 0.9 * much, shiver=True)
        s.tune('lyre', 'lyre', under, bar, 0.85, graces=0.1)
        s.harp(sung, bar, 0.65, False)
        s.tune('violin', 'violin', bows if bar > 50 else '|'.join(bows.split('|')[8:]), bar if bar > 50 else bar + 8, 0.8)
    # A turn for the zither, then the second verse on the lyre.
    s.drive('G G C C Em Am D D', 34, 0.85, 0.75, 0.8, '48', 0.8)
    s.tune('lead', 'zither', run, 34, 0.85)
    s.tune('zither', 'guitar', run, 34, 0.7, graces=0)
    s.drive(said, 42, 0.72, 0.5, 0.55, mugs='48')
    s.drive(said, 50, 0.82, 0.65, 0.7, '48', 0.7)
    s.tune('lead', 'lyre', VERSE[2], 42, 0.85)
    s.tune('lead', 'guitar', VERSE[1], 50, 0.9)
    s.tune('zither', 'zither', VERSE[1], 50, 0.65, 1)
    s.harp(said, 42, 0.55, False)
    s.harp(said, 50, 0.55, False)
    # Everyone sits down for a while, until the boots start again.
    s.hush(soft, 74, 0.52)
    s.tune('lead', 'guitar', middle, 74, 0.62)
    s.harp(soft, 74, 0.55)
    s.bow('cello', 'cello', 'E3 | E3 | C3 | G2 | A2 | D3 | G2 | D3', 82, 3, 0.6)
    s.crowd(86, 4, 0.7)
    s.tune('harp', 'harp', chorus, 90, 0.7, 0, 0)
    s.drive('G D G G', 106, 0.85, 0.6, 0.9, 'all')
    s.tune('lead', 'guitar', 'B4 - D5 - B4 - | C5 - A4 - F#4 - | G4 - - - - - | - - - - - -', 106, 0.9)
    s.finish('Tavern_1_Last_Orders', LOUD)


def tavern_2():
    """The Rolling Barrel, finished: 94 bars in 110 seconds, joined end to beginning."""
    verse = ('D4 - F#4 - A4 - A4 - | B4 - A4 - F#4 - D4 - | G4 - B4 - D5 - B4 - | A4 - - - F#4 - - - | D4 - F#4 - A4 - A4 - | B4 - A4 - F#4 - A4 - | G4 - F#4 - E4 - C#4 - | D4 - - - D4 - - -')
    again = ('D4 - F#4 - A4 - A4 B4 | B4 - A4 - F#4 - D4 E4 | G4 - B4 - D5 C#5 B4 - | A4 - - - F#4 - - - | D4 E4 F#4 - A4 - A4 - | B4 C#5 B4 A4 F#4 - A4 - | G4 - F#4 - E4 - C#4 - | D4 - - - D4 - - -')
    chorus = ('B4 - - B4 D5 - B4 - | A4 - - A4 F#4 - A4 - | B4 - - B4 D5 - E5 - | F#5 - - - D5 - - - | G5 - F#5 - E5 - D5 - | F#5 - E5 - D5 - A4 - | B4 - C#5 - E5 - C#5 - | D5 - - - D5 - - -')
    under = ('G4 - - G4 B4 - G4 - | F#4 - - F#4 D4 - F#4 - | G4 - - G4 B4 - C#5 - | D5 - - - A4 - - - | B4 - D5 - C#5 - B4 - | D5 - C#5 - A4 - F#4 - | G4 - A4 - C#5 - A4 - | F#4 - - - F#4 - - -')
    bows = 'D5 - - - - - - - | A4 - - - - - - - | B4 - - - - - - - | A4 - - - - - - - | B4 - - - - - - - | A4 - - - - - - - | C#5 - - - - - - - | D5 - - - - - - -'
    run = ('F#5 - D5 - A4 - D5 - | F#5 - E5 - D5 - A4 - | B4 - D5 - G5 - D5 - | A4 - - - D5 - - - | F#5 - D5 - B4 - D5 - | G5 - F#5 - E5 - D5 - | C#5 - D5 - E5 - C#5 - | E5 - - - A4 - - -')
    middle = ('F#4 - - - B4 - D5 - | C#5 - - B4 F#4 - - - | G4 - - - B4 - D5 - | B4 - - - - - - - | A4 - - - D5 - F#5 - | E5 - - D5 A4 - - - | C#5 - - - E5 - C#5 - | A4 - - - - - - - |'
              'F#4 - - - B4 - D5 - | C#5 - - B4 F#4 - - - | G4 - - - B4 - D5 - | F#5 - - - D5 - - - | E5 - D5 - B4 - G4 - | B4 - - - E5 - - - | C#5 - D5 - E5 - D5 - | E5 - - - C#5 - - -')
    said, sung, soft = 'D D G D D D A D', 'G D G D G D A D', 'Bm Bm G G D D A A Bm Bm G D Em Em A A'
    s = Rowdy(94, 205, 'D E F# G A B C#', 4, loop=110)
    s.drive('D D', 0, 0.75, 0.4, 0.9, 'all')
    s.drive(said, 2, 0.74, 0.55, 0.6, mugs='48')
    s.drive(said, 10, 0.82, 0.7, 0.7, '48', 0.7)
    s.tune('lead', 'guitar', verse + ' | ' + again, 2, 0.89)
    s.tune('zither', 'zither', again, 10, 0.6, 1)
    for bar, much, full in ((18, 0.92, False), (26, 0.96, True), (50, 0.93, True), (74, 0.97, True), (82, 1.0, True)):
        s.drive(sung, bar, much, 0.92 * much, much, 'all', 0.95 * much, '48')
        s.tune('lead', 'guitar', chorus, bar, 0.98)
        s.tune('zither', 'zither', chorus, bar, 0.9 * much, shiver=True)
        s.tune('lyre', 'lyre', under, bar, 0.85, graces=0.1)
        if full:
            s.tune('harp', 'harp', chorus, bar, 0.7, 0, 0)
            s.tune('violin', 'violin', bows, bar, 0.8)
    # A turn for the zither, then a verse on the lyre.
    s.drive('D D G D Bm G A A', 34, 0.85, 0.75, 0.8, '48', 0.8)
    s.tune('lead', 'zither', run, 34, 0.85)
    s.tune('zither', 'guitar', run, 34, 0.7, graces=0)
    s.drive(said, 42, 0.74, 0.55, 0.6, '8', 0.4, '4')
    s.tune('lead', 'lyre', again.replace('C#4', 'A4'), 42, 0.87)
    s.harp(said, 42, 0.55, False)
    # Everyone sits down for a while, until the boots start again.
    s.hush(soft, 58, 0.52)
    s.tune('lead', 'guitar', middle, 58, 0.62)
    s.harp(soft, 58, 0.55, False)
    s.bow('cello', 'cello', 'B2 | B2 | G2 | D3 | E3 | E3 | A2 | A2', 66, 4, 0.6)
    s.crowd(70, 4, 0.7)
    s.drive('D A D D', 90, 0.85, 0.6, 0.9, 'all')
    s.tune('lead', 'guitar', 'F#4 - A4 - D5 - A4 - | G4 - E4 - C#4 - E4 - | D4 - - - - - - - | - - - - - - - -', 90, 0.9)
    s.finish('Tavern_2_The_Rolling_Barrel', LOUD)


# ---------------------------------------------------------------- the hideout, late
DARK = dict(theme.SHAPES, Cm='C3 G3 C4 Eb4 G4', Gm='G2 D3 G3 Bb3 D4', F='F2 C3 F3 A3 C4', D='D3 A3 D4 F#4 A4', Eb='Eb3 Bb3 Eb4 G4 Bb4', Bb='Bb2 F3 Bb3 D4 F4', Dm='D3 A3 D4 F4 A4')


def picked(s, who, kind, chords, bar, pattern, hard, up=0, ring=0.8):
    """One chord to a bar, a string at a time, each left ringing."""
    for i, chord in enumerate(chords.split()):
        notes = [key(n) + 12 * up for n in DARK[chord].split()]
        for beat, string, much in pattern:
            s.note(who, kind, notes[min(string, len(notes) - 1)], (bar + i) * s.bar + beat, 1.5, hard * much * rng.uniform(0.88, 1.08), ring, let=0.6, loose=0.01)


def ending(s, chord, bar, hard=0.5):
    for k, n in enumerate(DARK[chord].split()):
        s.note('guitar', 'guitar', key(n), bar * s.bar, 6, hard * (1 - 0.06 * k), 0.6, k * 0.07, 0.8)


def long_stair():
    """The owner's favourite sad tune, on real strings: one guitar, then the cellos beneath it, then a harp."""
    s = Song(12, 61, 'D E F G A Bb C', 4, lean={15: 1.12, 31: 1.14, 43: 1.06, 46: 1.1, 47: 1.18}, tail=4.5, hall=True)
    tune = ('A4 - - G4 F4 - E4 - | F4 - - E4 D4 - - - | D5 - - C5 Bb4 - A4 - | C5 - - Bb4 A4 - - - |'
            'Bb4 - - A4 G4 - F4 - | A4 - - G4 F4 - D4 - | E4 - - F4 E4 - C#4 - | D4 - - - - - - - |')
    slow = ((0, 0, 1.0), (1, 1, 0.6), (2, 2, 0.7), (3, 1, 0.5), (3.5, 2, 0.45))
    s.tune('lead', 'guitar', tune + 'F5 - - E5 D5 - C5 - | D5 - - C5 A4 - F4 - | G4 - - A4 G4 - E4 - | D4 - - - - - - -', 0, 0.66, graces=0, ring=0.6)
    picked(s, 'guitar', 'guitar', 'Dm Dm/C Bb F/A Gm Dm/F A Dm Bb F/A A', 0, slow, 0.55)
    ending(s, 'Dm', 11)
    s.bow('song', 'cello', 'Bb3 - - A3 G3 - F3 - | A3 - - G3 F3 - D3 - | E3 - - F3 E3 - C#3 - | D3 - - - - - - - | D4 - - - F4 - - - | F4 - - - C4 - - - | C#4 - - - E4 - - - | D4 - - - - - - -', 4, 0.5, 0.8, 0.22, 0.5)
    s.bow('cello', 'cello', 'Bb2 | A2 | G2 | F2 | A2 | D2 | Bb2 | A2 | A2 | D2', 2, 4, 0.8, 0.7, 1.2)
    picked(s, 'harp', 'harp', 'Bb F/A A Dm', 8, ((0, 1, 0.8), (0.5, 2, 0.6), (1, 3, 0.6), (2, 2, 0.6), (2.5, 3, 0.5)), 0.6, 1, 1.5)
    for bar, n in enumerate('Bb1 A1 G1 F1 A1 D2 Bb1 A1 A1 D2'.split()):
        s.note('bass', 'bass', key(n), (bar + 2) * 4, 3.4, 0.4, let=0.5)
    s.finish('L_The_Long_Stair_All_Real')


def after_closing():
    """Last Orders again when everyone has gone home: the same tune, slow and in the minor."""
    s = Song(26, 90, 'G A Bb C D Eb F', 3, lean={29: 1.12, 53: 1.14, 76: 1.08, 77: 1.16}, tail=4.5, hall=True)
    verse = ('D4 - G4 - Bb4 - | D5 - - - Bb4 - | C5 - Bb4 - C5 - | Eb5 - - - - - | D5 - C5 - A4 - | F4 - - - A4 - | Bb4 - A4 - Bb4 - | G4 - - - D4 - |'
             'D4 - G4 - Bb4 - | D5 - - - Bb4 - | C5 - Bb4 - C5 - | Eb5 - - - - - | D5 - Eb5 D5 C5 - | A4 - F#4 - A4 - | G4 - - - - - | - - - - - - |')
    chorus = 'Eb5 - - - - - | G5 - Eb5 - C5 - | D5 - - - - - | Bb4 - - - D5 - | C5 - Bb4 - C5 - | A4 - - - F#4 - | G4 - A4 - Bb4 - | G4 - - - - -'
    s.tune('lead', 'guitar', verse + chorus, 2, 0.64, graces=0.06, ring=0.5)
    picked(s, 'guitar', 'guitar', 'Gm Gm Gm Gm Cm Cm F F Gm Gm Gm Eb Cm Cm D D Gm Gm Eb Cm Bb Gm F D Gm', 0, ((0, 0, 1.0), (1, 2, 0.55), (2, 3, 0.5)), 0.5)
    ending(s, 'Gm', 25)
    s.bow('cello', 'cello', 'G2 | Eb3 | C3 | C3 | D3 | D3 | G2 | G2 | Eb3 | C3 | Bb2 | G2 | F2 | D3 | G2 | G2', 10, 3, 0.8, 0.6, 1.0)
    s.bow('song', 'cello', 'G3 | G3 | F3 | D3 | A3 | A3 | Bb3 | G3', 18, 3, 0.7, 0.6, 0.9)
    s.tune('lyre', 'lyre', 'G4 - - - - - | G4 - - - Eb4 - | F4 - - - - - | D4 - - - G4 - | F4 - - - F4 - | F#4 - - - D4 - | G4 - - - G4 - | D4 - - - - -', 18, 0.6, graces=0, ring=0.6)
    s.harp_rolls(('Gm', 10), ('Cm', 12), ('D', 14), ('Gm', 16), ('Eb', 18), ('Bb', 20), ('F', 22), ('Gm', 24))
    s.tune('violin', 'violin', 'D5 - - - - - | - - - - - - | Bb4 - - - - - | - - - - - -', 22, 0.6)
    s.finish('M_After_Closing_Time')


def low_embers():
    """Hardly a tune at all: low cellos and a far organ, with a guitar and a harp speaking now and then."""
    s = Song(12, 58, 'D E F G A Bb C', 4, lean={31: 1.08, 43: 1.08, 46: 1.08, 47: 1.12}, tail=5, hall=True)
    s.tune('lead', 'guitar', '. . . . . . . . | . . A4 - - G4 F4 - | D4 - - - - - . . | . . F4 - - G4 A4 - | Bb4 - - - A4 - G4 - | D4 - - - . . . . | . . E4 - - F4 E4 - | C#4 - - - - - . . |'
                             'D5 - - C5 A4 - - - | F4 - - G4 F4 - D4 - | G4 - - F4 E4 - - - | D4 - - - - - - -', 0, 0.6, graces=0, ring=0.9)
    s.tune('harp', 'harp', '. . D4 - A4 - - - | . . . . . . . . | . . . . . . D5 - | Bb4 - - - . . . . | . . . . . . . . | . . . . G4 - Bb4 - | A4 - - - . . . . | . . . . . . E5 - |'
                           '. . . . . . . . | . . . . . . . . | . . . . . . . . | . . . . A4 - D5 -', 0, 0.55, graces=0, ring=2.0)
    s.harp_rolls(('Dm', 0), ('Bb', 2), ('Gm', 4), ('A', 6), ('Dm', 8), ('Bb', 9), ('A', 10), ('Dm', 11))
    s.bow('cello', 'cello', 'D2 | Bb2 | G2 | A2 | D2', 0, 8, 0.9, 1.6, 2.4)
    s.bow('cello', 'cello', 'Bb2 | A2 | D2', 9, 4, 0.9, 1.0, 1.6)
    s.bow('song', 'cello', 'A2 | F3 | D3 | E3', 0, 8, 0.6, 2.2, 2.4)
    s.bow('song', 'cello', 'A3 | F3 | E3 | F3', 8, 4, 0.7, 1.0, 1.4)
    s.bow('organ', 'organ', 'F3 | D3 | Bb3 | A3', 0, 8, 0.8, 2.6, 2.6)
    s.bow('organ', 'organ', 'A3 | D4 | G3 | C#4', 0, 8, 0.7, 3.0, 2.6)
    s.bow('organ', 'organ', 'F4 | D4 | C#4 | D4', 8, 4, 0.8, 1.2, 1.8)
    for bar, n in ((0, 'D2'), (2, 'Bb1'), (4, 'G1'), (6, 'A1'), (8, 'D2'), (9, 'Bb1'), (10, 'A1'), (11, 'D2')):
        s.note('bass', 'bass', key(n), bar * 4, 3.8, 0.35, let=0.8)
    s.finish('N_Low_Embers', {'harp': 3, 'cello': 1, 'song': -4})


STAIR = ('A4 - - G4 F4 - E4 - | F4 - - E4 D4 - - - | D5 - - C5 Bb4 - A4 - | C5 - - Bb4 A4 - - - |'
         'Bb4 - - A4 G4 - F4 - | A4 - - G4 F4 - D4 - | E4 - - F4 E4 - C#4 - | D4 - - - - - - - |')
CLOSE = 'F5 - - E5 D5 - C5 - | D5 - - C5 A4 - F4 - | G4 - - A4 G4 - E4 - | D4 - - - - - - -'
STEPS_DOWN = ((0, 0, 1.0), (1, 1, 0.6), (2, 2, 0.7), (3, 1, 0.5), (3.5, 2, 0.45))


def basses(s, text, bar, hard=0.4, bars=1):
    for i, n in enumerate(text.split()):
        s.note('bass', 'bass', key(n), (bar + i * bars) * s.bar, 3.4, hard, let=0.6)


def stair_and_embers():
    """The two the owner liked, as one piece for the hideout: the embers first, the tune rising out of them, the embers again,
    then the cellos singing it. 28 bars in 110 seconds, joined end to beginning."""
    s = Song(28, 61.1, 'D E F G A Bb C', 4, loop=110, lean={31: 1.1, 47: 1.1, 63: 1.16, 79: 1.1, 95: 1.1, 107: 1.05, 110: 1.08, 111: 1.12}, hall=True)
    s.tune('lead', 'guitar', '. . . . . . . . | . . A4 - - G4 F4 - | D4 - - - - - . . | . . F4 - - G4 A4 - | Bb4 - - - A4 - G4 - | D4 - - - . . . . | . . E4 - - F4 E4 - | C#4 - - - - - . . ', 0, 0.55, graces=0, ring=0.9)
    s.tune('lead', 'guitar', STAIR + '. . . . . . . . | . . D5 - - C5 Bb4 - | G4 - - - - - . . | . . E4 - C#4 - - - |'
                             '. . . . . . . . | . . . . . . A4 D5 | . . . . . . . . | . . . . . . E5 - |' + CLOSE, 8, 0.66, graces=0, ring=0.7)
    picked(s, 'guitar', 'guitar', 'Dm Dm/C Bb F/A Gm Dm/F A Dm', 8, STEPS_DOWN, 0.52)
    picked(s, 'guitar', 'guitar', 'Dm Dm/C Bb F/A Bb F/A A', 20, STEPS_DOWN, 0.55)
    s.tune('harp', 'harp', '. . D4 - A4 - - - | . . . . . . . . | . . . . . . D5 - | Bb4 - - - . . . . | . . . . . . . . | . . . . G4 - Bb4 - | A4 - - - . . . . | . . . . . . E5 -', 0, 0.55, graces=0, ring=2.0)
    s.tune('harp', 'harp', 'D5 - - - Bb4 - F4 - | . . . . . . . . | . . . . Bb4 - D5 - | A4 - - - - - - -', 16, 0.55, graces=0, ring=2.0)
    picked(s, 'harp', 'harp', 'Bb F/A A', 24, ((0, 1, 0.8), (0.5, 2, 0.6), (1, 3, 0.6), (2, 2, 0.6), (2.5, 3, 0.5)), 0.6, 1, 1.5)
    s.harp_rolls(('Dm', 0), ('Bb', 2), ('Gm', 4), ('A', 6), ('Dm', 8), ('Bb', 16), ('Gm', 18), ('A', 19), ('Dm', 20), ('Dm', 27))
    s.bow('cello', 'cello', 'D2 | Bb2 | G2 | A2 | D2', 0, 8, 0.9, 1.6, 2.4)
    s.bow('cello', 'cello', 'Bb2 | A2 | G2 | F2 | A2 | D2', 10, 4, 0.8, 0.8, 1.4)
    s.bow('cello', 'cello', 'Bb2', 16, 8, 0.9, 1.4, 2.0)
    s.bow('cello', 'cello', 'G2 | A2 | D2 | C3 | Bb2 | A2 | Bb2 | A2 | A2 | D2', 18, 4, 0.85, 0.8, 1.4)
    s.bow('song', 'cello', 'A2 | F3 | D3 | E3', 0, 8, 0.42, 2.2, 2.4)
    s.bow('song', 'cello', 'Bb3 - - A3 G3 - F3 - | A3 - - G3 F3 - D3 - | E3 - - F3 E3 - C#3 - | D3 - - - - - - -', 12, 0.5, 0.62, 0.22, 0.5)
    s.bow('song', 'cello', 'F3', 16, 8, 0.42, 1.8, 2.0)
    s.bow('song', 'cello', 'D3 | E3', 18, 4, 0.42, 1.2, 1.4)
    s.bow('song', 'cello', 'A3 - - G3 F3 - E3 - | F3 - - E3 D3 - - - | D4 - - C4 Bb3 - A3 - | C4 - - Bb3 A3 - - - | D4 - - - F4 - - - | F4 - - - C4 - - - | C#4 - - - E4 - - - | D4 - - - - - - -', 20, 0.5, 0.8, 0.24, 0.55)
    s.bow('organ', 'organ', 'F3 | D3 | Bb3 | A3', 0, 8, 0.8, 2.6, 2.6)
    s.bow('organ', 'organ', 'A3 | D4 | G3 | C#4', 0, 8, 0.7, 3.0, 2.6)
    s.bow('organ', 'organ', 'D4', 16, 8, 0.75, 2.4, 2.0)
    s.bow('organ', 'organ', 'Bb3 | C#4', 18, 4, 0.75, 1.2, 1.6)
    s.bow('organ', 'organ', 'D4 | C4 | C#4 | D4', 24, 4, 0.8, 1.2, 1.8)
    basses(s, 'D2 Bb1 G1 A1', 0, 0.34, 2)
    basses(s, 'Bb1 A1 G1 F1 A1 D2 Bb1', 10)
    basses(s, 'G1 A1 D2 C2 Bb1 A1 Bb1 A1 A1 D2', 18)
    s.finish('O_The_Long_Stair_and_Embers', {'harp': 2, 'song': -1})


def stair_deeper():
    """The Long Stair for the menu: slower, the guitar an octave down over cellos from the first note, and a lyre answering from far above."""
    s = Song(12, 55, 'D E F G A Bb C', 4, lean={15: 1.1, 31: 1.14, 43: 1.06, 46: 1.08, 47: 1.14}, tail=5, hall=True)
    s.tune('lead', 'guitar', STAIR + CLOSE, 0, 0.7, -1, graces=0, ring=0.8)
    picked(s, 'harp', 'harp', 'Dm Dm/C Bb F/A Gm Dm/F A Dm Bb F/A A', 0, STEPS_DOWN, 0.5, 0, 1.6)
    s.harp_rolls(('Dm', 11))
    s.tune('lyre', 'lyre', '. . . . . . . . | . . . . . F5 E5 D5 | . . . . . . . . | . . . . . E5 D5 C5 | . . . . . . . . | . . . . . . A4 D5 | . . . . . . . . | . . A4 - D5 - F5 - |'
                           '. . . . . . . . | . . . . . . . . | . . . . . . . . | . . A4 - D5 - - -', 0, 0.5, graces=0, ring=1.6)
    s.bow('cello', 'cello', 'D2 | C2 | Bb2 | A2 | G2 | F2 | A2 | D2 | Bb2 | A2 | A2 | D2', 0, 4, 0.85, 1.0, 1.6)
    s.bow('organ', 'organ', 'D4 | A3 | C#4 | D4 | D4 | C4 | C#4 | D4', 4, 4, 0.8, 1.4, 1.8)
    s.bow('song', 'cello', 'D4 - - - F4 - - - | F4 - - - C4 - - - | C#4 - - - E4 - - - | D4 - - - - - - -', 8, 0.5, 0.7, 0.4, 0.8)
    basses(s, 'Bb1 A1 G1 F1 A1 D2 Bb1 A1 A1 D2', 2, 0.36)
    s.finish('P_The_Long_Stair_Deeper', {'lyre': -2, 'harp': 2, 'song': -2})


def embers_warmer():
    """Low Embers with a little more life: a guitar that never quite stops, and a turn to the light when the fiddle comes in."""
    s = Song(14, 60, 'D E F G A Bb C', 4, lean={31: 1.08, 47: 1.06, 54: 1.06, 55: 1.1}, tail=5, hall=True)
    s.tune('lead', 'guitar', '. . . . A4 - D5 - | C5 - - A4 F4 - - - | D4 - F4 - Bb4 - - - | A4 - - G4 F4 - C4 - | D4 - - - G4 - Bb4 - | A4 - - F4 D4 - - - | E4 - - F4 E4 - C#4 - | E4 - - - - - . . |'
                             'F4 - - G4 Bb4 - D5 - | C5 - - - A4 - F4 - | G4 - - A4 Bb4 - G4 - | A4 - - G4 E4 - C#4 - | D4 - - - - - - - | . . . . . . . .', 0, 0.62, graces=0, ring=0.8)
    picked(s, 'guitar', 'guitar', 'Dm Dm Bb F Gm Dm/F A A Bb F/A Gm A Dm', 0, ((0, 0, 0.95), (1.5, 2, 0.5), (2.5, 3, 0.5)), 0.45)
    s.harp_rolls(('Dm', 0), ('Bb', 2), ('Gm', 4), ('A', 6), ('Bb', 8), ('Gm', 10), ('Dm', 12))
    s.tune('harp', 'harp', '. . . . . . D5 F5 | . . . . . . . . | . . . . . . A4 C#5 | . . . . . . . . | . . . . . . . . | . . . . . . . . | . . . . . . . . | . . A4 - D5 - F5 - | A5 - - - - - - -', 5, 0.5, graces=0, ring=2.0)
    s.tune('violin', 'violin', 'D5 - - - - - - - | C5 - - - - - - - | Bb4 - - - - - - - | A4 - - - - - - -', 8, 0.6)
    for who, kind, pairs, singles, hard in (('cello', 'cello', ('D2', 'A2', 'D2'), ('Bb2 | F2 | G2 | F2', 'Bb2 | A2 | G2 | A2'), 0.9), ('song', 'cello', ('A2', 'E3', 'F3'), ('F3 | C3 | D3 | A2', 'F3 | C3 | D3 | E3'), 0.6),
                                            ('organ', 'organ', ('F3', 'C#4', 'A3'), ('D4 | C4 | D4 | D4', 'D4 | C4 | Bb3 | C#4'), 0.8)):
        for bar, n in zip((0, 6, 12), pairs):
            s.bow(who, kind, n, bar, 8, hard, 1.8, 2.2)
        for bar, n in zip((2, 8), singles):
            s.bow(who, kind, n, bar, 4, hard, 1.0, 1.5)
    basses(s, 'D2 D2 Bb1 F1 G1 F1 A1 A1 Bb1 A1 G1 A1 D2', 0, 0.34)
    s.finish('Q_Low_Embers_Warmer', {'harp': 3, 'cello': 1, 'song': -4, 'violin': -1})


def rolling_barrel():
    """A stamping sing-along, four to the bar: boots on one and three, hands on two and four."""
    verse = ('D4 - F#4 - A4 - A4 - | B4 - A4 - F#4 - D4 - | G4 - B4 - D5 - B4 - | A4 - - - F#4 - - - | D4 - F#4 - A4 - A4 - | B4 - A4 - F#4 - A4 - | G4 - F#4 - E4 - C#4 - | D4 - - - D4 - - -')
    again = ('D4 - F#4 - A4 - A4 B4 | B4 - A4 - F#4 - D4 E4 | G4 - B4 - D5 C#5 B4 - | A4 - - - F#4 - - - | D4 E4 F#4 - A4 - A4 - | B4 C#5 B4 A4 F#4 - A4 - | G4 - F#4 - E4 - C#4 - | D4 - - - D4 - - -')
    chorus = ('B4 - - B4 D5 - B4 - | A4 - - A4 F#4 - A4 - | B4 - - B4 D5 - E5 - | F#5 - - - D5 - - - | G5 - F#5 - E5 - D5 - | F#5 - E5 - D5 - A4 - | B4 - C#5 - E5 - C#5 - | D5 - - - D5 - - -')
    under = ('G4 - - G4 B4 - G4 - | F#4 - - F#4 D4 - F#4 - | G4 - - G4 B4 - C#5 - | D5 - - - A4 - - - | B4 - D5 - C#5 - B4 - | D5 - C#5 - A4 - F#4 - | G4 - A4 - C#5 - A4 - | F#4 - - - F#4 - - -')
    first, sung = 'D D G D D D A D', 'G D G D G D A D'
    s = Rowdy(35, 204, 'D E F# G A B C#', 4)
    s.drive('D D', 0, 0.75, 0, 0.9, 'all')
    s.drive(first, 2, 0.74, 0.55, 0.6, mugs='48')
    s.drive(first, 10, 0.82, 0.7, 0.7, '48', 0.7)
    s.drive(sung, 18, 0.92, 0.85, 0.95, 'all', 0.9, '48')
    s.drive(sung, 26, 1.0, 0.95, 1.0, 'all', 1.0, '48')
    s.tune('lead', 'guitar', verse, 2, 0.88)
    s.tune('lead', 'guitar', again, 10, 0.9)
    s.tune('zither', 'zither', again, 10, 0.6, 1)
    s.tune('lead', 'guitar', chorus + ' | ' + chorus, 18, 0.98)
    s.tune('zither', 'zither', chorus + ' | ' + chorus, 18, 0.9, shiver=True)
    s.tune('lyre', 'lyre', under + ' | ' + under, 18, 0.85, graces=0.1)
    s.tune('harp', 'harp', chorus, 26, 0.7, 0, 0)
    s.tune('violin', 'violin', 'D5 - - - - - - - | A4 - - - - - - - | B4 - - - - - - - | A4 - - - - - - - | B4 - - - - - - - | A4 - - - - - - - | C#5 - - - - - - - | D5 - - - - - - -', 26, 0.8)
    s.last('D', 34)
    s.finish('J_The_Rolling_Barrel', LOUD)


def one_more():
    """A bouncing jig of a drinking song, with the room stamping along."""
    verse = ('G4 - G4 B4 - D5 | D5 - B4 G4 - - | C5 - C5 E5 - D5 | B4 - - D5 - - | G4 - G4 B4 - D5 | E5 - D5 B4 - G4 | A4 - B4 A4 - F#4 | G4 - - G4 - -')
    again = ('G4 A4 G4 B4 - D5 | D5 - B4 G4 - A4 | C5 B4 C5 E5 - D5 | B4 - - D5 - - | G4 A4 G4 B4 - D5 | E5 F#5 D5 B4 - G4 | A4 B4 C5 A4 - F#4 | G4 - - G4 - -')
    chorus = ('E5 - E5 E5 - D5 | D5 - B4 G4 - B4 | A4 - B4 C5 - A4 | B4 - - D5 - - | E5 - E5 E5 - F#5 | G5 - D5 B4 - D5 | C5 - B4 A4 - F#4 | G4 - - G4 - -')
    under = ('C5 - C5 C5 - G4 | B4 - G4 D4 - G4 | F#4 - G4 A4 - F#4 | G4 - - B4 - - | C5 - C5 C5 - C5 | B4 - B4 G4 - B4 | A4 - G4 F#4 - D4 | D4 - - D4 - -')
    first, sung = 'G G C G G Em D G', 'C G D G C G D G'
    s = Rowdy(35, 348, 'G A B C D E F#', 6, 1)
    s.drive('G G', 0, 0.75, 0, 0.9, 'all')
    s.drive(first, 2, 0.74, 0.55, 0.6, mugs='48')
    s.drive(first, 10, 0.82, 0.7, 0.7, '48', 0.7)
    s.drive(sung, 18, 0.92, 0.85, 0.95, 'all', 0.9, '48')
    s.drive(sung, 26, 1.0, 0.95, 1.0, 'all', 1.0, '48')
    s.tune('lead', 'guitar', verse, 2, 0.88)
    s.tune('lead', 'guitar', again, 10, 0.9)
    s.tune('zither', 'zither', again, 10, 0.6, 1)
    s.tune('lead', 'guitar', chorus + ' | ' + chorus, 18, 0.98)
    s.tune('zither', 'zither', chorus + ' | ' + chorus, 18, 0.9, shiver=True)
    s.tune('lyre', 'lyre', under + ' | ' + under, 18, 0.85, graces=0.1)
    s.tune('harp', 'harp', chorus, 26, 0.7, 0, 0)
    s.tune('violin', 'violin', 'E5 - - - - - | D5 - - - - - | C5 - - - - - | B4 - - - - - | C5 - - - - - | D5 - - - - - | A4 - - - - - | B4 - - - - -', 26, 0.8)
    s.last('G', 34)
    s.finish('K_One_More_for_the_Road', LOUD)


def last_orders():
    """The owner's favourite tune, for a plucked band: one guitar, then a zither, then the whole room."""
    verse = ('D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - C5 - A4 - | F#4 - - - A4 - | B4 - A4 - B4 - | G4 - - - D4 - |'
             'D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - E5 D5 C5 - | A4 - F#4 - A4 - | G4 - - - B4 - | G4 - - - - -')
    chorus = ('E5 - - - - - | G5 - E5 - C5 - | D5 - - - - - | B4 - - - D5 - | C5 - B4 - C5 - | A4 - - - D5 - | B4 - A4 - B4 - | D5 - - - - - |'
              'E5 - - - - - | G5 - E5 - C5 - | D5 - - - B4 - | G4 - - - B4 - | C5 - B4 - A4 - | F#4 - G4 - A4 - | G4 - - - D4 - | G4 - - - - -')
    under = ('C5 - - - - - | E5 - C5 - G4 - | B4 - - - - - | G4 - - - B4 - | A4 - G4 - A4 - | F#4 - - - F#4 - | G4 - F#4 - G4 - | B4 - - - - - |'
             'C5 - - - - - | E5 - C5 - G4 - | B4 - - - G4 - | E4 - - - G4 - | A4 - G4 - E4 - | D4 - D4 - F#4 - | D4 - - - B3 - | B3 - - - - -')
    first, second, sung = 'G G C C D D G G', 'G G C C D D G G', 'C C G G D D G G C C G Em Am D G'
    s = Song(34, 158, 'G A B C D E F#')
    s.guitar('G G', 0, 0.7, 0)
    s.bass('G G', 0, 0.6)
    s.drums('G G', 0, 0.45)
    s.tune('lead', 'guitar', verse, 2, 0.8)
    s.guitar(first, 2, 0.68)
    s.bass(first, 2, 0.6)
    s.drums(first, 2, 0.5)
    s.tune('zither', 'zither', '|'.join(verse.split('|')[8:]), 10, 0.62, 1)
    s.guitar(second, 10, 0.74)
    s.harp(second, 10, 0.55)
    s.bass(second, 10, 0.68)
    s.drums(second, 10, 0.68, tamb=0.6)
    s.tune('lead', 'guitar', chorus, 18, 0.95)
    s.tune('zither', 'zither', chorus.replace('D4', 'B4'), 18, 0.85)
    s.tune('lyre', 'lyre', under.replace('B3', 'D4'), 18, 0.8, graces=0.1)
    s.guitar(sung, 18, 0.85, 0.2)
    s.strums(sung, 18, 0.75)
    s.harp(sung, 18, 0.6, False)
    s.bass(sung, 18, 0.85)
    s.drums(sung, 18, 0.88, boots=0.9, tamb=0.9, claps='48')
    s.tune('violin', 'violin', 'E5 - - - - - | - - - - - - | D5 - - - - - | B4 - - - - - | C5 - - - - - | A4 - - - - - | B4 - - - - - | - - - - - -', 26, 0.8)
    s.last('G', 33)
    s.finish('F3_Last_Orders_All_Real')


def hearth_waltz():
    """Slower, by the fire: two guitars and a harp, then the zither and the boots under the table."""
    verse = ('F#4 - - G4 A4 - | D5 - - - A4 - | B4 - - C#5 D5 - | A4 - - - - - | G4 - - A4 B4 - | A4 - G4 - E4 - | F#4 - E4 - D4 - | E4 - - - - - |'
             'F#4 - - G4 A4 - | D5 - - - A4 - | B4 - - C#5 D5 - | F#5 - - - D5 - | E5 - D5 - B4 - | C#5 - - B4 A4 - | D5 - - - - - | D5 - - - A4 -')
    chorus = ('B4 - D5 - G5 - | F#5 - - E5 D5 - | A4 - D5 - F#5 - | E5 - - D5 A4 - | B4 - D5 - G5 - | A5 - - G5 E5 - | F#5 - - - - - | D5 - - - F#5 - |'
              'G5 - - F#5 E5 - | E5 - - D5 C#5 - | F#5 - - E5 D5 - | B4 - - - D5 - | E5 - F#5 - G5 - | F#5 - E5 - C#5 - | D5 - - - - - | D5 - - - - -')
    under = ('G4 - B4 - B4 - | D5 - - C#5 B4 - | F#4 - A4 - D5 - | A4 - - - F#4 - | G4 - B4 - B4 - | C#5 - - B4 C#5 - | D5 - - - - - | B4 - - - D5 - |'
             'D5 - - D5 B4 - | C#5 - - B4 A4 - | D5 - - C#5 A4 - | F#4 - - - B4 - | G4 - A4 - B4 - | D5 - C#5 - A4 - | F#4 - - - - - | F#4 - - - - -')
    first, second, sung = 'D D G D Em A D A', 'D D G Bm Em A D D', 'G G D D G A D Bm G A D Bm Em A D'
    s = Song(34, 138, 'D E F# G A B C#')
    s.guitar('D D', 0, 0.62, 1)
    s.bass('D D', 0, 0.5)
    s.tune('lead', 'guitar', verse, 2, 0.78, graces=0.28)
    s.guitar(first, 2, 0.62, 0.7)
    s.bass(first, 2, 0.55)
    s.harp(second, 10, 0.6)
    s.guitar(second, 10, 0.68, 0.5)
    s.bass(second, 10, 0.62)
    s.drums(second, 10, 0.5)
    s.tune('cello', 'cello', 'A3 - - - - - | - - - - - - | G3 - - - - - | F#3 - - - - - | G3 - - - - - | E3 - - - - - | F#3 - - - - - | - - - - - -', 10, 0.8)
    s.tune('zither', 'zither', chorus, 18, 0.85)
    s.tune('lead', 'guitar', under, 18, 0.85, graces=0.1)
    s.tune('lyre', 'lyre', chorus, 18, 0.6, graces=0)
    s.guitar(sung, 18, 0.8, 0.3)
    s.strums(sung, 18, 0.62)
    s.harp(sung, 18, 0.6)
    s.bass(sung, 18, 0.78)
    s.drums(sung, 18, 0.72, boots=0.6, tamb=0.6)
    s.tune('violin', 'violin', 'D5 - - - - - | C#5 - - - - - | A4 - - - - - | B4 - - - - - | G4 - - - - - | A4 - - - - - | F#4 - - - - - | - - - - - -', 26, 0.8)
    s.last('D', 33)
    s.finish('G2_The_Hearth_Waltz_All_Real')


SONGS = {'F3': last_orders, 'G2': hearth_waltz, 'F4': last_orders_livelier, 'J': rolling_barrel, 'K': one_more,
         'T1': tavern_1, 'T2': tavern_2, 'L': long_stair, 'M': after_closing, 'N': low_embers,
         'O': stair_and_embers, 'P': stair_deeper, 'Q': embers_warmer}
if __name__ == '__main__':
    for name in sys.argv[sys.argv.index('--') + 1:][2:] or SONGS:
        SONGS[name]()
