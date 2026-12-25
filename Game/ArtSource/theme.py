"""The game's own theme (0.19.x): drafts first, in D minor.

Run:  blender -b --factory-startup -P theme.py -- <folder> <vsco2 notes> [names]
The lute comes from hearth.py. The cellos, double bass and organ are single notes from VSCO 2 Community Edition, by Versilian
Studios (CC0), kept outside the project in DeepfallAudioSources/music/vsco2. The far-off choir is made here from nothing.
No bells: the Abbot's toll is a warning, and nothing that shares this tune may sound like it.
"""
import glob, os, re, sys, wave
import numpy as np
import aud
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hearth
from hearth import BASS, CHORDS, NAMES, R, band, drum, fiddle, jingle, pitch, pluck, whistle

out, NOTES = sys.argv[sys.argv.index('--') + 1:][:2]
rng = np.random.default_rng(193)


# ---------------------------------------------------------------- recorded notes
def key(note):
    return int(round(69 + 12 * np.log2(pitch(note) / 440)))


def shelf(kind):
    """Which recording holds which key. The files' own octave numbers are one too low, and the organ's count its pipes; all
    were checked by measuring them."""
    found = {}
    for path in glob.glob(os.path.join(NOTES, kind, '*.wav')):
        name = os.path.basename(path)
        if kind == 'organ':
            number = int(re.search(r'_(\d+)_', name)[1])
            pedal = 'Pedal' in name
            # The pedals carry the low notes; the hands take the rest.
            at = number - (28 if pedal else 86)
            if pedal != (at <= 48):
                continue
        else:
            step, sharp, octave, hard = re.search(r'_([A-G])(#?)(\d)_v(\d)', name).groups()
            if hard != ('1' if kind == 'cello' else '3') or name.endswith('v1_2.wav'):
                continue
            at = NAMES[step] + len(sharp) + 12 * (int(octave) + 2)
        found[at] = path
    return found


SHELVES, LOADED = {}, {}


def recorded(kind, at):
    """The nearest recording: its sound from where it speaks, at an even loudness, and its true pitch."""
    if kind not in SHELVES:
        SHELVES[kind] = shelf(kind)
    near = min(SHELVES[kind], key=lambda k: abs(k - at))
    assert abs(near - at) <= 2, f'{kind} has nothing near {at}'
    if (kind, near) not in LOADED:
        d = aud.Sound(SHELVES[kind][near]).data().astype(float)
        w = R // 50
        e = np.sqrt(np.array([np.mean(d[i:i + w] ** 2) for i in range(0, len(d) - w, w)]))
        held = np.nonzero(e > e.max() * 0.35)[0]
        a, b = max(0, np.argmax(e > e.max() * 0.08) - 1) * w, held[-1] * w
        d = d[a:b]
        mid = d[len(d) // 4:len(d) * 3 // 4].mean(1)
        n = 1 << 19
        f, want = np.abs(np.fft.rfft(mid * np.hanning(len(mid)), n)), 440 * 2 ** ((near - 69) / 12)
        tries = want * 2 ** (np.arange(-50, 51) / 1200)
        score = sum(np.sqrt(f[np.minimum((tries * k * n / R).round().astype(int), len(f) - 1)]) for k in range(1, 7))
        LOADED[kind, near] = d / np.sqrt(np.mean(mid ** 2)) * 0.1, tries[score.argmax()]
    return LOADED[kind, near]


def held(kind, note, seconds, loud=1.0, ease=0.35, let=0.7):
    """A recorded note, held as long as it's wanted and let go gently."""
    at = key(note)
    d, true = recorded(kind, at)
    need, by = int((seconds + let) * R), 440 * 2 ** ((at - 69) / 12) / true
    have = int((len(d) - 2) / by)
    x = np.arange(have) * by
    d = np.stack([np.interp(x, np.arange(len(d)), d[:, c]) for c in (0, 1)], 1)
    while len(d) < need:
        # Longer than the bow: the middle comes round again, under the end of the last.
        n, again = int(0.9 * R), d[int(0.3 * have):int(0.9 * have)]
        t = np.linspace(0, np.pi / 2, n)[:, None]
        d = np.concatenate([d[:-n], d[-n:] * np.cos(t) + again[:n] * np.sin(t), again[n:]])
    d, t = d[:need], np.arange(need) / R
    shape = np.minimum(1, t / ease) ** 1.3 * np.clip((seconds + let - t) / let, 0, 1) ** 1.5
    return d * shape[:, None] * loud


# ---------------------------------------------------------------- the choir
def wander(n, every, much):
    """A slow, unsteady drift."""
    k = int(n / R / every) + 4
    return np.interp(np.arange(n) / R / every, np.arange(k), rng.normal(0, much, k))


def singers(note, seconds, loud=1.0, many=9, quick=False):
    """People holding one note, before their mouths shape it: none quite together, none quite in tune. Quick: a sing-along."""
    n, f = int((seconds + 1.4) * R), pitch(note)
    t, d = np.arange(n) / R, np.zeros((n, 2))
    turn = np.arange(4097) / 4096 * 2 * np.pi
    for _ in range(many):
        top = min(40, int(6500 / f))
        cycle = sum(np.sin(k * turn + rng.uniform(0, 6.28)) / k ** 1.25 for k in range(1, top + 1))
        shake = 0.0055 * np.sin(2 * np.pi * np.cumsum(rng.uniform(4.6, 5.8) * (1 + wander(n, 0.4, 0.06))) / R) * np.clip((t - rng.uniform(0.4, 0.9)) * 1.5, 0, 1)
        bend = rng.normal(0, 0.0045) + wander(n, 0.25, 0.0016) + shake - 0.012 * np.exp(-t * 5)
        phase = np.cumsum(f * (1 + bend)) / R + rng.random()
        voice = np.interp((phase % 1) * 4096, np.arange(4097), cycle)
        start, end, rise, fall = rng.uniform(0, 0.25), seconds + rng.uniform(0.3, 0.6), rng.uniform(0.6, 1.0), 0.8
        if quick:
            start, end, rise, fall = start * 0.2, seconds - (end - seconds) * 0.15, rise * 0.13, 0.16
        shape = np.clip((t - start) / rise, 0, 1) ** 1.4 * np.clip((end + fall * 0.875 - t) / fall, 0, 1) ** 1.3
        a = (rng.uniform(-0.8, 0.8) + 1) * np.pi / 4
        voice = (voice + rng.normal(0, 0.12, n)) * shape * (1 + wander(n, 0.3, 0.07))
        d += np.stack([voice * np.cos(a), voice * np.sin(a)], 1)
    return d / many ** 0.5 * loud * 0.1


# How the mouth shapes 'oh', and a little 'ah': men, then women. Pitch, strength in dB, width.
MOUTHS = {'men': (((400, 0, 90), (750, -11, 130), (2400, -23, 220), (2600, -24, 240)), ((600, -5, 110), (1040, -12, 140), (2250, -20, 220))),
          'women': (((450, 0, 130), (800, -9, 150), (2830, -22, 240), (3500, -32, 260)), ((800, -6, 150), (1150, -10, 160), (2800, -26, 240))),
          'crew': (((620, 0, 130), (1060, -4, 160), (2400, -16, 260), (2800, -20, 280)),)}


def mouth(d, who):
    f, h = np.fft.rfft(d, axis=0), np.fft.rfftfreq(len(d), 1 / R)
    g = 0.03 + sum(10 ** (db / 20) / np.sqrt(1 + ((h - at) / wide) ** 2) for vowel in MOUTHS[who] for at, db, wide in vowel)
    return np.fft.irfft(f * g[:, None], len(d), axis=0)


# ---------------------------------------------------------------- the room and the balance
def hall(d, seconds, dark, late=0.035):
    """Only the echo of a great stone room; on a loop it runs round."""
    m = min(len(d), int(seconds * R))
    t = np.arange(m) / R
    tail = rng.normal(size=(m, 2)) * (np.exp(-t * 6.9 / seconds) * np.minimum(1, t / 0.12 + 0.25))[:, None]
    tail[:int(late * R)] = 0
    tail = band(tail, 110, dark)
    tail /= np.sqrt((tail ** 2).sum(0)).mean()
    return np.fft.irfft(np.fft.rfft(d, axis=0) * np.fft.rfft(tail, len(d), axis=0), len(d), axis=0)


def sounding(m):
    w = R // 4
    lev = np.array([np.mean(m[i:i + w] ** 2) for i in range(0, max(1, len(m) - w), w)])
    return lev


def rms(d):
    """Loudness of the parts that sound, in dB: the same measure as music.py."""
    lev = sounding(d.mean(1))
    return 10 * np.log10(max(1e-12, lev[lev >= np.percentile(lev, 40)].mean()))


def heard(d):
    """How loud a part seems: the ear makes less of the depths. Only while it plays."""
    f, h = np.fft.rfft(d.mean(1)), np.fft.rfftfreq(len(d), 1 / R)
    g = 12194 ** 2 * h ** 3 / ((h ** 2 + 20.6 ** 2) * np.sqrt(h ** 2 + 158.5 ** 2) * (h ** 2 + 12194 ** 2))
    lev = sounding(np.fft.irfft(f * g, len(d)))
    return np.sqrt(lev[lev > lev.max() * 0.02].mean())


def level(d, to, peak=-1.5):
    """Brings to a loudness, easing down anything that would clip. From music.py."""
    d = d * 10 ** ((to - rms(d)) / 20)
    top, m, w = 10 ** (peak / 20), np.abs(d).max(1), R // 50
    pad = np.concatenate([m[-w:], m, m[:w]])
    hold = np.array([pad[i:i + 2 * w].max() for i in range(0, len(pad) - w, w)])
    gain = np.minimum(1, top / np.maximum(hold, 1e-9))
    gain = np.minimum(gain, np.minimum(np.roll(gain, 1), np.roll(gain, -1)))
    return np.clip(d * np.interp(np.arange(len(m)), np.arange(len(gain)) * w, gain)[:, None], -top, top)


# ---------------------------------------------------------------- playing together
# Each part: how loud beside the tune (dB), its band, and how much of it is near and how much is echo.
PARTS = {'tune': (0, 70, 7000, 1.0, 0.30), 'lute': (-7, 70, 5200, 1.0, 0.30), 'song': (-4, 60, 4200, 0.8, 0.55), 'cello': (-9, 50, 3200, 0.7, 0.6),
         'bass': (-9, 28, 900, 0.9, 0.35), 'men': (-10, 90, 2600, 0.22, 1.0), 'women': (-10, 160, 2800, 0.18, 1.0), 'organ': (-3, 45, 3400, 0.6, 0.7),
         'pedal': (-9, 30, 1200, 0.8, 0.4),
         # The band: strummed lute, plucked bass, hand drum, great drum, short bows, and the whole room singing.
         'strum': (-6, 90, 6500, 1.0, 0.35), 'fiddle': (-2, 180, 4600, 1.0, 0.5), 'whistle': (-4.5, 300, 7000, 0.9, 0.6), 'low': (-6, 50, 1600, 1.0, 0.15),
         'skin': (-5, 45, 4200, 1.0, 0.4), 'war': (-6, 35, 2600, 0.9, 0.8), 'jingle': (-15, 1500, 11000, 1.0, 0.4), 'chug': (-6, 70, 3600, 1.0, 0.4), 'crew': (-7, 100, 3200, 0.8, 0.7)}


class Piece:
    def __init__(self, beats, speed, lean=(), tail=5.0, loop=False, lilt=0.0, room=(4.6, 2900, 0.75)):
        """So many beats, at so many a minute. 'lean' names beats to linger on, and by how much, as a player would. 'lilt' makes
        each half beat come late, for dancing. 'room' is its echo: how long, how dark, how much."""
        rng.bit_generator.state = np.random.default_rng(193).bit_generator.state
        hearth.rng.bit_generator.state = np.random.default_rng(148).bit_generator.state
        TAKES.clear()
        self.lilt, self.room = lilt, room
        each = np.full(beats, 60.0 / speed)
        for beat, much in lean:
            each[beat] *= much
        self.clock = np.concatenate([[0], np.cumsum(each)])
        self.loop, self.long = loop, self.clock[-1]
        self.n = int((self.long + (0 if loop else tail)) * R)
        self.bus = {}

    def at(self, beat):
        whole = int(np.floor(beat))
        if whole >= len(self.clock) - 1:
            return self.long + (beat - len(self.clock) + 1) * (self.clock[-1] - self.clock[-2])
        part = beat - whole
        if self.lilt:
            part = float(np.interp(part, (0, 0.5, 1), (0, 0.5 + self.lilt, 1)))
        return self.clock[whole] + part * (self.clock[whole + 1] - self.clock[whole])

    def add(self, bus, d, beat, side=0.0, loose=0.006):
        if d.ndim == 1:
            a = (side + 1) * np.pi / 4
            d = np.stack([d * np.cos(a), d * np.sin(a)], 1)
        into = self.bus.setdefault(bus, np.zeros((self.n, 2)))
        i = np.arange(len(d)) + int(max(0, self.at(beat) + np.clip(rng.normal(0, loose), -0.015, 0.02)) * R)
        if self.loop:
            np.add.at(into, i % self.n, d)
        else:
            ok = i < self.n
            into[i[ok]] += d[ok]

    def line(self, bus, text, beat=0.0, step=0.5, loud=1.0, side=0.0):
        """A part written out: a note for each step, '-' to hold, '.' to rest; bars are marked only for the eye."""
        marks = text.replace('|', ' ').split()
        for i, note in enumerate(marks):
            if note in '-.':
                continue
            count = 1
            while i + count < len(marks) and marks[i + count] == '-':
                count += 1
            here = beat + i * step
            seconds, hard = self.at(here + count * step) - self.at(here), loud * rng.uniform(0.92, 1.05)
            if bus in ('tune', 'lute'):
                self.add(bus, pluck(note, hard * (1.06 if count > 1 else 0.88), max(3.2, seconds + 2.0)), here, side)
            elif bus in ('men', 'women'):
                self.add(bus, singers(note, seconds, hard), here)
            elif bus in ('fiddle', 'whistle'):
                play = fiddle if bus == 'fiddle' else whistle
                if count > 1 and rng.random() < 0.25:
                    self.add(bus, play(note, 0.05, hard * 0.5), here - 0.1, side)
                self.add(bus, play(note, seconds * 0.95, hard * (1.05 if i % 2 == 0 else 0.88)), here, side)
            elif bus == 'low':
                self.add(bus, pluck(note, hard, seconds + 0.5), here, side)
            elif bus == 'crew':
                self.add(bus, singers(note, seconds, hard, 10, True), here)
            elif bus == 'song':
                self.add(bus, held('cello', note, seconds, hard * (1.05 if count > 1 else 0.85), 0.13, 0.28), here)
            else:
                kind = {'pedal': 'organ'}.get(bus, bus)
                self.add(bus, held(kind, note, seconds, hard, *((0.05, 0.22) if kind == 'organ' else (0.7, 1.0))), here, loose=0.012)

    def finish(self, name, tweak=None, kinds=('wav',)):
        near, far = np.zeros((self.n, 2)), np.zeros((self.n, 2))
        for bus, d in self.bus.items():
            db, low, high, dry, wet = PARTS[bus]
            d = band(mouth(d, bus) if bus in MOUTHS else d, low, high)
            d *= 10 ** ((db + (tweak or {}).get(bus, 0)) / 20) / heard(d)
            near += d * dry
            far += d * wet
        d = band(near + hall(far, *self.room[:2]) * self.room[2], 28, 11000)
        if not self.loop:
            m = int(min(3.0, (self.n / R - self.long) * 0.61) * R)
            d[-m:] *= (np.linspace(1, 0, m) ** 1.5)[:, None]
        d = level(d, -21)
        for kind in kinds:
            path = os.path.join(out, f'{name}.{kind}')
            if kind == 'wav':
                # Not by aud, which ends its WAV and MP3 files with a burst of stale sound. Its OGG files are clean.
                with wave.open(path, 'wb') as file:
                    file.setparams((2, 2, R, 0, 'NONE', 'none'))
                    file.writeframes((d * 32767).astype('<i2').tobytes())
            else:
                aud.Sound.buffer(np.ascontiguousarray(d.astype(np.float32)), R).write(path, R, aud.CHANNELS_STEREO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 160000)
        sixths = [f'{rms(p):.0f}' for p in np.array_split(d, 6)]
        print(f'MADE {name:20s} {len(d) / R:5.1f}s  loud {rms(d):6.1f}  peak {20 * np.log10(np.abs(d).max()):5.1f}  join {np.abs(d[0] - d[-1]).max():.4f}  sixths {" ".join(sixths)}')
        return d


def rolled(piece, chords, pattern, bars, beats, loud=0.7, start=0):
    """The lute's own accompaniment: strings of each chord, in a pattern of (beat, string, how hard)."""
    for bar, chord in enumerate(chords.split()):
        notes = SHAPES[chord].split()
        if bar in bars:
            for beat, string, hard in pattern:
                piece.add('lute', pluck(notes[string], loud * hard * rng.uniform(0.88, 1.06), 3.4), start + bar * beats + beat, -0.25 + 0.06 * string, 0.009)


SHAPES = {'Dm': 'D3 A3 D4 F4', 'Dm/C': 'C3 A3 D4 F4', 'Bb': 'Bb2 F3 Bb3 D4', 'F/A': 'A2 F3 A3 C4', 'Gm': 'G2 D3 G3 Bb3', 'Dm/F': 'F2 D3 A3 D4', 'A': 'A2 E3 A3 C#4',
          'F': 'F2 C3 A3 C4', 'C': 'C3 G3 C4 E4', 'D': 'D3 A3 D4 F#4', 'D.': 'D2 D3 A3 F#4'}


# ---------------------------------------------------------------- the three drafts
def long_stair():
    """A: every bar steps down from the last, and the bass walks down beneath it. Lute alone, then the cellos take it up."""
    p = Piece(32, 61, ((15, 1.14), (27, 1.08), (30, 1.12), (31, 1.2)))
    tune = ('A4 - - G4 F4 - E4 - | F4 - - E4 D4 - - - | D5 - - C5 Bb4 - A4 - | C5 - - Bb4 A4 - - - |'
            'Bb4 - - A4 G4 - F4 - | A4 - - G4 F4 - D4 - | E4 - - F4 E4 - C#4 - | D4 - - - - - - -')
    p.line('tune', tune, side=0.12)
    rolled(p, 'Dm Dm/C Bb F/A Gm Dm/F A Dm', ((0, 0, 1.0), (1, 1, 0.6), (2, 2, 0.7), (3, 1, 0.5), (3.5, 2, 0.45)), range(7), 4)
    rolled(p, 'Dm', ((0, 0, 1.0), (0.5, 1, 0.7), (1, 2, 0.65), (2, 3, 0.5)), range(1), 4, start=28)
    p.line('song', 'Bb3 - - A3 G3 - F3 - | A3 - - G3 F3 - D3 - | E3 - - F3 E3 - C#3 - | D3 - - - - - - -', 16)
    p.line('cello', 'Bb2 | A2 | G2 | F2 | A2 | D2', 8, 4, 0.8)
    p.line('cello', 'D3 | D3 | A2 | A2', 16, 4, 0.7)
    p.line('bass', 'Bb1 | A1 | G1 | F1 | A1 | D1', 8, 4)
    p.finish('A_The_Long_Stair')


def last_lamp():
    """B: it reaches up a fifth and falls back, then higher, then a whole octave. A held deep note, and a far-off choir."""
    p = Piece(39, 66, ((11, 1.12), (23, 1.16), (32, 1.08), (35, 1.2)))
    tune = ('D4 - A4 - - - | Bb4 - A4 - F4 - | G4 - - - Bb4 - | A4 - - - - - | D4 - A4 - - - | C5 - - Bb4 A4 - | G4 - - F4 E4 - | E4 - - - - - |'
            'D4 - D5 - - - | C5 - Bb4 - A4 - | G4 - F4 - E4 - | D4 - - - - - | - - - - - -')
    p.line('tune', tune, side=0.12)
    rolled(p, 'Dm Bb Gm Dm Dm F C A Dm Bb A', ((0, 0, 1.0), (1.5, 1, 0.55), (2, 2, 0.6), (2.5, 3, 0.4)), range(11), 3)
    rolled(p, 'D.', ((0, 0, 1.0), (0.5, 1, 0.7), (1, 2, 0.65), (2, 3, 0.7)), range(1), 3, start=33)
    p.line('bass', 'D1 - - - | D1 - C2 A1 | D2 Bb1 A1 D1 -', 0, 3)
    for part, notes in (('men', 'D3 C3 E3 E3 | D3 D3 E3 D3 -'), ('men', 'A3 A3 G3 A3 | A3 Bb3 G3 A3 -'), ('women', 'D4 C4 C4 C#4 | D4 D4 C#4 D4 -'), ('women', 'F4 F4 E4 E4 | F4 F4 E4 F#4 -')):
        p.line(part, notes, 12, 3)
    p.finish('B_The_Last_Lamp')


def drowned_hymn():
    """C: a plain hymn on an old organ, broken off after each line, and a lute alone in the gaps."""
    p = Piece(32, 60, ((3, 1.06), (11, 1.06), (22, 1.06), (23, 1.18), (27, 1.12)))
    hymn = ('D4 A3 F3 D3', 'F4 D4 Bb3 Bb2', 'E4 C4 G3 C3', 'D4 Bb3 G3 G2', 'A4 F4 C4 F2', None, None, None,
            'G4 D4 Bb3 G2', 'Bb4 G4 D4 Bb2', 'A4 F4 C4 A2', 'G4 E4 C4 C3', 'F4 D4 Bb3 Bb2', None, None, None,
            'E4 C4 G3 C3', 'G4 E4 Bb3 C3', 'F4 C4 A3 F2', 'E4 C#4 A3 A2', 'D4 Bb3 G3 G2', None, 'C#4 A3 E3 A2', None)
    for beat, chord in enumerate(hymn):
        if chord:
            count = 1
            while beat + count < len(hymn) and hymn[beat + count] is None:
                count += 1
            count = min(count, 3)
            for i, note in enumerate(chord.split()):
                p.line('pedal' if i == 3 else 'organ', ' '.join([note] + ['-'] * (count - 1)), beat, 1, 1.15 if i == 0 else 0.8)
    # The last line is the strings' alone.
    for part, notes in (('song', 'D3 F3 E3 D3 | D3 - - -'), ('cello', 'A2 Bb2 G2 Bb2 | A2 - - -'), ('bass', 'D2 Bb1 C2 G1 | D1 - - -')):
        p.line(part, notes, 24, 1)
    p.line('bass', 'D1 - - - | F1 - - . | G1 - - - | Bb1 - - . | C2 - - A1 | G1 - A1 -', 0, 1, 0.8)
    p.line('tune', '. A4 C5 - Bb4 A4 | - .', 5, 0.5, side=0.15)
    p.line('tune', '. F4 A4 - G4 F4 | - .', 13, 0.5, side=0.15)
    p.line('tune', '. Bb3 D4 - | G4 - F4 E4', 20, 0.5, side=0.15)
    p.line('tune', 'D4 - - - - - - - | . . A3 - D4 - - -', 24, 0.5, 0.8, side=0.15)
    p.finish('C_The_Drowned_Hymn')


# ---------------------------------------------------------------- the band
TAKES = {}
STRUMS = dict(CHORDS, Dm='D3 A3 D4 F4', F='F2 C3 F3 A3 C4')
ROOTS = dict(BASS, Dm=('D2', 'A2'), F=('F2', 'C2'))


def take(kind, make):
    """One of three tries at the same sound, so that a repeated chord is never quite the same twice."""
    tries = TAKES.setdefault(kind, [])
    if len(tries) < 3:
        tries.append(make())
        return tries[-1]
    return tries[rng.integers(3)]


def strummed(piece, chord, beat, hard, up=False, long=0.7):
    notes = STRUMS[chord].split()
    for i, note in enumerate(reversed(notes[1:]) if up else notes):
        d = take((note, long), lambda: pluck(note, 0.8, long)) * hard * rng.uniform(0.8, 1.05)
        piece.add('strum', d, beat + i * (0.012 if up else 0.018) * piece.pace, -0.35 + 0.05 * i, 0.003)


def chug(note, long=0.17):
    """A short, hard bow on the cellos: the middle of the note, bitten off."""
    d = held('cello', note, 1.0, 1.0, 0.01)[int(0.14 * R):int((0.14 + long) * R)]
    t = np.arange(len(d)) / R
    return d * (np.minimum(1, t / 0.009) * np.clip((long - t) / 0.06, 0, 1) * (0.55 + 0.45 * np.exp(-t * 16)))[:, None]


def war(low, seconds, hard):
    """The great skin drum of the fight music, from music.py."""
    t = np.arange(int(seconds * R)) / R
    p = 2 * np.pi * np.cumsum(low * (1 + 0.75 * np.exp(-t * 26))) / R
    d = np.sin(p) * np.exp(-t * 4.6 / seconds) + 0.35 * np.sin(p * 1.59 + 0.4) * np.exp(-t * 11 / seconds)
    slap = band(rng.normal(size=(len(t), 1)), 500, 2600)[:, 0] * np.exp(-t * 70) * 1.3 * hard
    return np.tanh((d + slap) * (0.9 + 0.5 * hard)) * np.minimum(1, t * 700) * np.minimum(1, (seconds - t) / 0.03) * hard


def drums(piece, start, hits, much=1.0):
    for beat, hard, high in hits:
        piece.add('skin', drum(hard * much * rng.uniform(0.88, 1.08), high), start + beat, 0.12)


def shakes(piece, start, hits):
    for beat, hard in hits:
        piece.add('jingle', jingle(hard * rng.uniform(0.85, 1.1)), start + beat, -0.3)


def by_firelight():
    """D: The Long Stair's own tune, turned to the major and danced: lute, then a whistle, then everyone."""
    p = Piece(80, 126, ((79, 1.1),), tail=3.0, lilt=0.05, room=(1.4, 4200, 0.5))
    p.pace = 126 / 60
    plain = ('A4 - A4 G4 F#4 - E4 - | F#4 - F#4 E4 D4 - - - | D5 - D5 C#5 B4 - A4 - | C#5 - C#5 B4 A4 - - - |'
             'B4 - B4 A4 G4 - F#4 - | A4 - A4 G4 F#4 - D4 - | E4 - E4 F#4 E4 - C#4 - | D4 - D4 E4 D4 - - -')
    lift = 'D5 - F#5 - E5 D5 B4 - | D5 - B4 - G4 - B4 - | A4 - D5 - F#5 E5 D5 - | E5 - - D5 C#5 - A4 -'
    fancy = ('A4 B4 A4 G4 F#4 G4 E4 F#4 | F#4 G4 F#4 E4 D4 - F#4 A4 | D5 E5 D5 C#5 B4 C#5 A4 B4 | C#5 D5 C#5 B4 A4 - C#5 E5 |'
             'B4 C#5 B4 A4 G4 A4 F#4 G4 | A4 B4 A4 G4 F#4 E4 D4 F#4 | E4 F#4 G4 F#4 E4 D4 C#4 E4 | D4 - F#4 - D4 - - -')
    p.line('tune', plain, 0, side=0.1)
    p.line('tune', lift, 32, 0.5, 0.8, side=0.1)
    p.line('whistle', lift, 32, 0.5, 1.0, side=0.35)
    p.line('tune', plain, 48, 0.5, 0.85, side=0.0)
    p.line('fiddle', fancy, 48, side=0.3)
    p.line('whistle', plain.replace('5', '6').replace('4', '5'), 48, 0.5, 0.5, side=-0.35)
    for bar, chord in enumerate('D D G A G D A D Bm G D A D D G A G D A D'.split()):
        at, last = bar * 4, bar == 19
        for beat, hard, up, long in ((0, 0.5, False, 0.5), (1, 0.62, False, 0.5), (1.5, 0.32, True, 0.4), (2, 0.45, False, 0.5), (3, 0.62, False, 0.5), (3.5, 0.34, True, 0.4)):
            if not last or beat < 2:
                strummed(p, chord, at + beat, hard, up, long)
        p.line('low', ' '.join([ROOTS[chord][0], '-', ROOTS[chord][1], '-']), at, 1)
        beats = ((0, 1.0, False), (0.5, 0.2, True), (1, 0.5, True), (1.5, 0.28, True), (2, 0.8, False), (2.5, 0.22, True), (3, 0.52, True), (3.5, 0.32, True))
        drums(p, at, beats if not last else ((0, 1.0, False), (1, 0.6, True), (2, 1.1, False)), 0.8 if bar < 4 else 1.0)
        if bar in (7, 11):
            drums(p, at, [(3 + i / 4, 0.3 + 0.12 * i, i % 2 == 0) for i in range(4)])
        if bar >= 4 and not last:
            shakes(p, at, ((0, 0.4), (1, 1.0), (2, 0.4), (3, 1.0), (3.5, 0.5)))
    strummed(p, 'D', 78, 0.8, False, 2.4)
    p.finish('D_The_Long_Stair_by_Firelight')


def open_road():
    """E: setting out on a great journey: a galloping rhythm, cellos and lute with the tune, then fiddle, drums and voices."""
    p = Piece(72, 124, ((71, 1.1),), tail=4.0, room=(2.8, 3600, 0.55))
    p.pace = 124 / 60
    first = ('D4 - A4 - - - G4 A4 | C5 - - B4 G4 - - - | A4 - F4 - C5 - - - | B4 - - A4 G4 - - - |'
             'D4 - A4 - - - C5 D5 | E5 - - D5 C5 - G4 - | B4 - - C5 D5 - B4 - | A4 - - - - - - -')
    then = ('D5 - A4 - - - C5 D5 | F5 - - E5 C5 - - - | E5 - C5 - G4 - - - | D5 - - C5 B4 - - - |'
            'D5 - A4 - - - C5 D5 | E5 - - F5 G5 - E5 - | E5 - - D5 C#5 - E5 - | D5 - - - - - - -')
    lower = lambda s: s.replace('4', '3').replace('5', '4')
    p.line('tune', first, 8, side=0.1)
    p.line('song', lower(first), 8)
    p.line('fiddle', then, 40, side=0.3)
    p.line('whistle', then.replace('5', '6').replace('4', '5'), 40, 0.5, 0.6, side=-0.35)
    p.line('tune', then, 40, 0.5, 0.7, side=0.1)
    p.line('song', lower(then), 40)
    under = {'Dm': ('D3', 'A3'), 'C': ('C3', 'G3'), 'F': ('F2', 'C3'), 'G': ('G2', 'D3'), 'A': ('A2', 'E3'), 'D': ('D3', 'A3')}
    choir = {'Dm': 'D3 A3 D4 F4', 'C': 'C3 G3 C4 E4', 'F': 'C3 A3 C4 F4', 'G': 'D3 G3 B3 D4', 'A': 'E3 A3 C#4 E4', 'D': 'D3 A3 D4 F#4'}
    for bar, chord in enumerate('Dm Dm Dm C F G Dm C G D Dm F C G Dm C A D'.split()):
        at, last, full = bar * 4, bar == 17, bar >= 10
        for beat in range(4 if not last else 2):
            for part, hard in ((0, 1.0), (0.5, 0.55), (0.75, 0.65)):
                for note in under[chord]:
                    p.add('chug', take(('chug', note), lambda: chug(note)) * hard * (1.15 if beat % 2 == 0 else 0.95), at + beat + part, loose=0.004)
                if bar >= 2:
                    strummed(p, chord, at + beat + part, hard * 0.55, part == 0.75, 0.35)
            drums(p, at + beat, ((0, 0.8 if beat % 2 == 0 else 0.5, beat % 2 == 1), (0.5, 0.25, True), (0.75, 0.34, True)), 0.8 if not full else 1.0)
        p.add('war', war(64, 1.0, 0.9), at, 0.0)
        if bar >= 2 and not last:
            p.add('war', war(64, 0.9, 0.6), at + 2, 0.1)
        if (bar % 4 == 1 or full) and not last:
            for beat, hard in ((3, 0.5), (3.5, 0.6), (3.75, 0.7)):
                p.add('war', war(78, 0.7, hard), at + beat, -0.15)
        if bar >= 2:
            p.line('bass', (ROOTS[chord][0] if chord in ('Dm', 'C', 'D') else {'F': 'F1', 'G': 'G1', 'A': 'A1'}[chord]) + ' - - -', at, 1)
            p.line('low', ' '.join([ROOTS[chord][0], '-', ROOTS[chord][1], '-']), at, 1)
        if full:
            shakes(p, at, ((1, 1.0), (3, 1.0)))
            for i, note in enumerate(choir[chord].split()):
                p.line('men' if i < 2 else 'women', note + ' - - -', at, 1)
    strummed(p, 'D', 70, 0.8, False, 2.6)
    p.add('war', war(60, 1.6, 1.0), 70)
    p.finish('E_The_Open_Road', dict(men=3, women=3))


def last_orders():
    """F: a swaying ale-house song in three-time: lute and whistle, then the whole room sings the chorus."""
    p = Piece(102, 166, ((101, 1.1),), tail=3.0, room=(1.3, 4200, 0.5))
    p.pace = 166 / 60
    verse = ('D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - C5 - A4 - | F#4 - - - A4 - | B4 - A4 - B4 - | G4 - - - D4 - |'
             'D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - E5 D5 C5 - | A4 - F#4 - A4 - | G4 - - - B4 - | G4 - - - - -')
    chorus = ('E5 - - - - - | G5 - E5 - C5 - | D5 - - - - - | B4 - - - D5 - | C5 - B4 - C5 - | A4 - - - D5 - | B4 - A4 - B4 - | D5 - - - - - |'
              'E5 - - - - - | G5 - E5 - C5 - | D5 - - - B4 - | G4 - - - B4 - | C5 - B4 - A4 - | F#4 - G4 - A4 - | G4 - - - D4 - | G4 - - - - -')
    p.line('tune', verse, 6, side=0.1)
    p.line('whistle', verse, 6, 0.5, 0.75, side=0.35)
    p.line('fiddle', ' '.join(verse.split('|')[8:]), 30, 0.5, 0.8, side=0.25)
    p.line('fiddle', chorus, 54, side=0.3)
    p.line('tune', chorus, 54, 0.5, 0.8, side=0.05)
    p.line('whistle', chorus.replace('5', '6').replace('4', '5'), 54, 0.5, 0.5, side=-0.35)
    p.line('crew', chorus.replace('4', '3').replace('5', '4'), 54)
    for bar, chord in enumerate('G G G G C C D D G G G G C C D D G G C C G G D D G G C C G Em Am D G G'.split()):
        at, last, full = bar * 3, bar == 33, bar >= 18
        p.line('low', ROOTS[chord][bar % 2] + ' - -', at, 1)
        if last:
            break
        for beat, hard, up in ((0, 0.3, False), (1, 0.6, False), (2, 0.5, False), (2.5, 0.25, True)):
            strummed(p, chord, at + beat, hard, up, 0.45)
        drums(p, at, ((0, 1.0, False), (1, 0.45, True), (2, 0.42, True), (2.5, 0.2, True)), 1.0 if full else 0.85)
        if full:
            p.add('war', war(70, 0.6, 0.55), at)
            shakes(p, at, ((1, 1.0), (2, 0.8)))
        if bar in (9, 17, 25):
            drums(p, at, [(1 + i / 3, 0.3 + 0.08 * i, i % 2 == 0) for i in range(6)])
    strummed(p, 'G', 99, 0.8, False, 2.4)
    drums(p, 99, ((0, 1.1, False),))
    p.finish('F_Last_Orders')


DRAFTS = {'A': long_stair, 'B': last_lamp, 'C': drowned_hymn, 'D': by_firelight, 'E': open_road, 'F': last_orders}
if __name__ == '__main__':
    for name in sys.argv[sys.argv.index('--') + 1:][2:] or DRAFTS:
        DRAFTS[name]()
