"""Tavern songs for the hideout (0.19.x), played by a band of real recordings. The model is Last Orders, which the owner chose:
three beats in a bar, a warm major key, a verse for a few players and a chorus for the whole room.

Run:  blender -b --factory-startup -P tavern.py -- <folder> <vsco2 notes> [names]
The notes are from VSCO 2 Community Edition and the Versilian Community Sample Library, both by Versilian Studios (CC0), kept
outside the project in DeepfallAudioSources/music/vsco2 and /vcsl. The squeezebox is three harmonica reeds, a little out of
tune with each other, as a real one is. The lute is still our own, from hearth.py.
"""
import glob, os, re, sys
import numpy as np
import aud
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import theme
from theme import NAMES, NOTES, PARTS, R, Piece, band, key, rng

VCSL = os.path.join(os.path.dirname(os.path.normpath(NOTES)), 'vcsl')
# Where each instrument is, which of its takes to use, and how far its file names are from the true octave (all measured).
SHELVES = {'violin': (NOTES + '/violin', '_f$', 1), 'pizz': (NOTES + '/pizz', '_v1_rr', 2), 'bassoon': (NOTES + '/bassoon', '_v2_rr1', 2),
           'soprano': (VCSL + '/soprano', '', 2), 'tenor': (VCSL + '/tenor', '', 2), 'reeds': (VCSL + '/reeds', '', 2),
           'strumstick': (VCSL + '/strumstick', '_vl2_', 2), 'psaltery': (VCSL + '/psaltery', '', 2)}
STRUCK = {'pizz', 'bassoon', 'strumstick', 'psaltery'}
FILES, LOADED = {}, {}
NOTE = 'C C# D D# E F F# G G# A A# B'.split()

# As in theme.py: how loud beside the tune (dB), its band, and how much is near and how much is echo.
PARTS.update({'violin': (-1, 180, 6000, 0.9, 0.5), 'second': (-6, 180, 4800, 0.8, 0.6), 'squeeze': (-2, 150, 5000, 0.95, 0.4), 'pah': (-12, 180, 3600, 0.9, 0.4),
              'soprano': (-5, 400, 7500, 0.8, 0.6), 'tenor': (-5, 230, 6000, 0.85, 0.5), 'stick': (-7, 130, 7000, 1.0, 0.35), 'twinkle': (-11, 300, 8500, 0.8, 0.6),
              'pizz': (-7, 38, 2200, 1.0, 0.2), 'bassoon': (-9, 60, 2600, 0.9, 0.35), 'frame': (-6, 45, 6000, 1.0, 0.4), 'tamb': (-17, 1200, 12000, 0.9, 0.4),
              'claps': (-10, 250, 7500, 0.7, 0.7), 'stamp': (-9, 40, 900, 0.9, 0.5), 'lute': (-5, 70, 4200, 1.0, 0.3), 'cello': (-9, 60, 1800, 0.8, 0.5)})
# How much each is softened towards the top: the recordings were made close, and a warm room takes the edge off.
SOFTER = {'violin': 1.0, 'second': 1.1, 'squeeze': 1.1, 'pah': 1.1, 'stick': 0.8, 'tenor': 0.5, 'soprano': 0.4, 'twinkle': 0.5}


def recorded(kind, at):
    """The nearest recording, from the moment it speaks, at an even loudness; and how fast to play it to be in tune."""
    if kind not in FILES:
        folder, only, octave = SHELVES[kind]
        FILES[kind] = {}
        for path in sorted(glob.glob(os.path.join(folder, '*.wav'))):
            name = os.path.basename(path)[:-4]
            if re.search(only, name):
                step, sharp, number = re.search(r'(?<![A-Za-z])([A-G])(#?)(\d)(?!\d)', name).groups()
                FILES[kind].setdefault(NAMES[step] + len(sharp) + 12 * (int(number) + octave), path)
    near = min(FILES[kind], key=lambda k: abs(k - at))
    assert abs(near - at) <= 2, f'{kind} has nothing near {at}'
    if (kind, near) not in LOADED:
        s = aud.Sound(FILES[kind][near])
        rate, d = int(s.specs[0]), s.data().astype(float)
        if d.shape[1] == 1:
            d = np.repeat(d, 2, 1)
        w = rate // 100
        e = np.sqrt(np.array([np.mean(d[i:i + w] ** 2) for i in range(0, min(len(d), 3 * rate) - w, w)]))
        d = d[max(0, int(np.argmax(e > e.max() * (0.08 if kind in STRUCK else 0.3))) - 1) * w:]
        a, b = (0, 0.3) if kind in STRUCK else (0.15, 1.6)
        part = d[int(a * rate):int(b * rate)].mean(1)
        n = 1 << 19
        # The pitch is judged over a longer stretch, and the peaks blurred a little, so that a fiddler's shake doesn't mislead.
        tuned = d[int(a * rate):int((1.2 if kind in STRUCK else 6) * rate)].mean(1)
        f, want = np.abs(np.fft.rfft(tuned * np.hanning(len(tuned)), n)), 440 * 2 ** ((near - 69) / 12)
        tries = want * 2 ** (np.arange(-31, 32) / 1200)
        score = sum(np.sqrt(f[np.minimum((tries * k * n / rate).round().astype(int), len(f) - 1)]) for k in range(1, 7))
        score = np.convolve(np.pad(score, 6, 'edge'), np.hanning(15)[1:-1], 'valid')
        LOADED[kind, near] = d / np.sqrt(np.mean(part ** 2)) * 0.1, rate / R * want / tries[score.argmax()]
    d, by = LOADED[kind, near]
    return d, by * 2 ** ((at - near) / 12)


def note_of(kind, at, seconds, ease=0.004, let=0.05, skip=0.0, cents=0.0):
    """One note: from 'skip' seconds into the recording when it's slurred from the last."""
    d, by = recorded(kind, at)
    by *= 2 ** (cents / 1200)
    x = skip * R * by + np.arange(int((seconds + let) * R)) * by
    x = x[x < len(d) - 2]
    first = int(x[0])
    d, x = d[first:int(x[-1]) + 3], x - first
    d = np.stack([np.interp(x, np.arange(len(d)), d[:, c]) for c in (0, 1)], 1)
    t, end = np.arange(len(d)) / R, len(d) / R
    return d * (np.minimum(1, t / ease) * np.clip((end - t) / let, 0, 1))[:, None]


def squeeze(at, seconds, slurred=False):
    """A squeezebox: two reeds a hair apart, which shimmer, and one an octave below; the bellows lean into each note."""
    d = 0
    for down, cents, much in ((0, -3, 1.0), (0, 10, 0.8), (12, 2, 0.4)):
        one = note_of('reeds', at - down, seconds, 0.022, 0.05, 0.12 if slurred else 0.03, cents) * much
        d = one if isinstance(d, int) else d[:len(one)] + one[:len(d)]
    t = np.arange(len(d)) / R
    return d * (0.86 + 0.2 * np.sin(np.pi * np.clip(t / max(seconds, 0.3), 0, 1)))[:, None]


STRUCK_SOUNDS = {}


def struck(folder, only):
    """One of the takes of a drum, a tambourine or a clap, each brought to the same height."""
    if (folder, only) not in STRUCK_SOUNDS:
        takes = STRUCK_SOUNDS[folder, only] = []
        for path in sorted(glob.glob(os.path.join(VCSL, folder, '*.wav'))):
            if re.search(only, os.path.basename(path)):
                s = aud.Sound(path)
                rate, d = int(s.specs[0]), s.data().astype(float).mean(1)
                loud = np.abs(d)
                d = d[max(0, int(np.argmax(loud > loud.max() * 0.08)) - 40):][:int(1.2 * rate)]
                d = np.interp(np.arange(0, len(d) - 1, rate / R), np.arange(len(d)), d)
                d[-3000:] *= np.linspace(1, 0, min(3000, len(d)))
                takes.append(d / np.abs(d).max())
    takes = STRUCK_SOUNDS[folder, only]
    return takes[rng.integers(len(takes))]


def stamping(people=6):
    """Boots on a wooden floor, nearly together."""
    n = int(0.35 * R)
    t, d = np.arange(n) / R, np.zeros((n, 2))
    for _ in range(people):
        low, late = rng.uniform(62, 88), int(max(0, rng.normal(0.012, 0.009)) * R)
        one = np.sin(2 * np.pi * low * t + 4 * np.exp(-t * 40)) * np.exp(-t * 26) + np.convolve(rng.normal(size=n), np.ones(30) / 30, 'same') * np.exp(-t * 45) * 1.6
        a = (rng.uniform(-0.7, 0.7) + 1) * np.pi / 4
        d[late:] += np.stack([one * np.cos(a), one * np.sin(a)], 1)[:n - late] * rng.uniform(0.6, 1)
    return d


CHORDS = {'G': 'D3 G3 B3 D4', 'C': 'E3 G3 C4 E4', 'D': 'D3 A3 D4 F#4', 'A': 'E3 A3 C#4 E4', 'Em': 'E3 B3 E4 G4', 'Bm': 'F#3 B3 D4 F#4', 'Am': 'E3 A3 C4 E4', 'F': 'F3 A3 C4 F4',
          'Dm': 'D3 A3 D4 F4', 'B': 'F#3 B3 D#4 F#4'}
BASS = {'G': 'G1 D2', 'C': 'C2 G1', 'D': 'D2 A1', 'A': 'A1 E2', 'Em': 'E2 B1', 'Bm': 'B1 F#2', 'Am': 'A1 E2', 'F': 'F1 C2', 'Dm': 'D2 A1', 'B': 'B1 F#1'}


class Band(Piece):
    def __init__(self, bars, speed, scale):
        super().__init__(bars * 3, speed, ((bars * 3 - 1, 1.1),), tail=3.0, room=(1.1, 4400, 0.45))
        # A length made of small factors is worked out far faster.
        self.n = min(m for m in (2 ** a * 3 ** b * 5 ** c for a in range(4, 22) for b in range(9) for c in range(6)) if m >= self.n)
        self.scale = sorted({key(n + '4') % 12 for n in scale.split()})

    def finish(self, name, tweak=None, kinds=('wav',)):
        for bus, much in SOFTER.items():
            if bus in self.bus:
                f, h = np.fft.rfft(self.bus[bus], axis=0), np.fft.rfftfreq(self.n, 1 / R)
                self.bus[bus] = np.fft.irfft(f * (1 + (h / 900) ** 2)[:, None] ** (-much / 2), self.n, axis=0)
        return super().finish(name, tweak, kinds)

    def sing(self, bus, text, bar, loud=1.0, side=0.0, octave=0):
        """A tune, six half beats to the bar. The first beat leans, the phrase swells and falls, and quick notes are slurred."""
        marks, kind = text.replace('|', ' ').split(), {'second': 'violin'}.get(bus, bus)
        for i, note in enumerate(marks):
            if note in '-.':
                continue
            count = 1
            while i + count < len(marks) and marks[i + count] == '-':
                count += 1
            beat, at = bar * 3 + i / 2, key(note) + 12 * octave
            seconds = self.at(beat + count / 2) - self.at(beat)
            hard = loud * (1.1 if i % 6 == 0 else 0.94 if i % 2 == 0 else 0.84) * (0.92, 0.98, 1.05, 0.97)[i // 6 % 4] * rng.uniform(0.94, 1.05)
            quick = i % 2 == 1
            if bus == 'tune':
                d = theme.pluck(note[:-1] + str(int(note[-1]) + octave), hard, max(1.6, seconds + 0.9))
            else:
                if count >= 2 and i % 6 == 0 and rng.random() < 0.3 and bus != 'second':
                    # A flick from the note above, as pipers and fiddlers do.
                    above = next(at + s for s in range(1, 4) if (at + s) % 12 in self.scale)
                    flick = squeeze(above, 0.04) if bus == 'squeeze' else note_of(kind, above, 0.04, 0.004, 0.02, 0.05)
                    self.add(bus, flick * hard * 0.6, beat - 0.1, side)
                if bus == 'squeeze':
                    d = squeeze(at, seconds * (0.98 if count > 1 else 0.9), quick) * hard
                elif kind == 'violin':
                    d = note_of(kind, at, seconds * 1.0, 0.014 if quick else 0.006, 0.07, 0.2 if quick else 0.03) * hard
                else:
                    d = note_of(kind, at, seconds * (0.93 if count > 1 else 0.85), 0.01, 0.045) * hard
            self.add(bus, d, beat, side, 0.007)

    def strum(self, chord, beat, hard, up=False, long=0.5):
        notes = [key(n) for n in CHORDS[chord].split()]
        for i, at in enumerate(reversed(notes[1:]) if up else notes):
            self.add('stick', note_of('strumstick', at, long, 0.002, 0.12) * hard * rng.uniform(0.8, 1.05), beat + i * (0.03 if up else 0.045), loose=0.003)

    def rhythm(self, chords, bar, strum=1.0, pah=0.0, bassoon=0.0, drum=1.0, tamb=0.0, stamp=0.0, twinkle=0.0, clap='', glow=0.0):
        """Low on one, light on two and three. 'clap' names bars of each eight in which the room claps on two and three."""
        chords = chords.split()
        for i, chord in enumerate(chords):
            at, roots = (bar + i) * 3, BASS[chord].split()
            same = i and chords[i - 1] == chord
            root = key(roots[1 if same and i % 2 else 0])
            self.add('pizz', note_of('pizz', root, 1.1, 0.002, 0.2) * rng.uniform(0.92, 1.05), at, loose=0.005)
            if i % 4 == 3:
                # A step into the next line.
                self.add('pizz', note_of('pizz', key(roots[0 if same and i % 2 else 1]), 0.4, 0.002, 0.1) * 0.7, at + 2, loose=0.005)
            # The lute's low strings, and the cellos' glow: the warmth of it.
            for up, hard in ((12, 0.9), (19, 0.6)):
                low = root + up - (12 if root + up > 55 else 0)
                self.add('lute', theme.take(('low', low), lambda: theme.pluck(f'{NOTE[low % 12]}{low // 12 - 1}', 0.8, 1.5)) * hard, at + (up == 19) * 0.04, -0.2)
            for n in CHORDS[chord].split()[:2] if glow else ():
                self.add('cello', theme.held('cello', n, self.at(at + 3) - self.at(at), glow, 0.22, 0.45), at)
            if bassoon:
                self.add('bassoon', note_of('bassoon', root + 12, 0.34, 0.004, 0.08) * bassoon, at, loose=0.006)
            for beat, hard, up in ((0, 0.45, False), (1, 0.9, False), (2, 0.75, False), (2.5, 0.35, True)):
                if strum:
                    self.strum(chord, at + beat, hard * strum, up)
            for beat, hard in ((1, 1.0), (2, 0.85)):
                for n in CHORDS[chord].split()[1:] if pah else ():
                    self.add('pah', squeeze(key(n) + (12 if key(n) < 60 else 0), 0.17) * hard * pah, at + beat, 0.25, 0.005)
            if drum:
                self.add('frame', struck('frame', 'DrumL_Hit_v3') * 0.9 * drum * rng.uniform(0.9, 1.05), at, 0.05)
                for beat, hard in ((1, 0.42), (2, 0.36), (2.5, 0.16)):
                    self.add('frame', struck('frame', 'DrumS_Hit_v3' if hard > 0.2 else 'DrumS_HitMuted_v2') * hard * drum * rng.uniform(0.85, 1.1), at + beat, 0.2)
                if i % 8 == 7:
                    for k in range(3):
                        self.add('frame', struck('frame', 'DrumL_HitMuted_v3') * (0.3 + 0.1 * k) * drum, at + 1.5 + k / 2, 0.05)
            for beat, hard in ((1, 1.0), (2, 0.8)) if tamb else ():
                self.add('tamb', struck('tambourine', 'Hit_v2|Shake') * hard * tamb * rng.uniform(0.85, 1.1), at + beat, -0.3)
            if stamp:
                self.add('stamp', stamping() * stamp, at)
            if str(i % 8 + 1) in clap:
                for beat in (1, 2):
                    self.add('claps', struck('claps', 'Clap_rr') * rng.uniform(0.85, 1.05), at + beat, rng.uniform(-0.3, 0.3), 0.008)
            for beat, which in ((0.5, 1), (1, 2), (1.5, 3), (2, 2), (2.5, 1)) if twinkle else ():
                n = key(CHORDS[chord].split()[which]) + 12
                self.add('twinkle', note_of('psaltery', n + (12 if n < 68 else 0), 0.9, 0.002, 0.3) * twinkle * rng.uniform(0.75, 1.05), at + beat, -0.4, 0.006)

    def close(self, chord, bar):
        """The last chord, all together."""
        self.strum(chord, bar * 3, 1.0, False, 2.2)
        self.add('pizz', note_of('pizz', key(BASS[chord].split()[0]), 1.6, 0.002, 0.4) * 1.1, bar * 3)
        self.add('frame', struck('frame', 'DrumL_Hit_v3'), bar * 3)
        self.add('stamp', stamping(9) * 1.2, bar * 3)
        for n in CHORDS[chord].split()[1:]:
            self.add('pah', squeeze(key(n) + (12 if key(n) < 60 else 0), 1.1) * 0.9, bar * 3, 0.25)


def halves(text):
    bars = text.split('|')
    return '|'.join(bars[:8]), '|'.join(bars[8:])


def last_orders():
    """The owner's favourite, note for note, given to the real band."""
    verse = ('D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - C5 - A4 - | F#4 - - - A4 - | B4 - A4 - B4 - | G4 - - - D4 - |'
             'D4 - G4 - B4 - | D5 - - - B4 - | C5 - B4 - C5 - | E5 - - - - - | D5 - E5 D5 C5 - | A4 - F#4 - A4 - | G4 - - - B4 - | G4 - - - - -')
    chorus = ('E5 - - - - - | G5 - E5 - C5 - | D5 - - - - - | B4 - - - D5 - | C5 - B4 - C5 - | A4 - - - D5 - | B4 - A4 - B4 - | D5 - - - - - |'
              'E5 - - - - - | G5 - E5 - C5 - | D5 - - - B4 - | G4 - - - B4 - | C5 - B4 - A4 - | F#4 - G4 - A4 - | G4 - - - D4 - | G4 - - - - -')
    p = Band(34, 166, 'G A B C D E F#')
    p.rhythm('G G', 0, pah=0.8, drum=0.8)
    p.rhythm('G G C C D D G G', 2, pah=0.6, drum=0.8)
    p.rhythm('G G C C D D G G', 10, pah=0.8, tamb=0.7, glow=0.8)
    p.rhythm('C C G G D D G G C C G Em Am D G', 18, pah=1.0, bassoon=1.0, tamb=1.0, stamp=1.0, clap='48', glow=1.0)
    p.sing('tune', verse, 2, 1.0, 0.05)
    p.sing('tenor', halves(verse)[0], 2, 0.9, 0.35)
    p.sing('violin', halves(verse)[1], 10, 0.85, 0.3)
    p.sing('violin', chorus, 18, 1.0, 0.3)
    p.sing('squeeze', chorus, 18, 0.85, -0.25)
    p.sing('tune', chorus, 18, 0.7, 0.0)
    p.sing('soprano', halves(chorus)[1], 26, 0.8, -0.35, 1)
    p.close('G', 33)
    p.finish('F2_Last_Orders_Real_Band')


def hearth_waltz():
    """Slower and cosier, by the fire: the squeezebox has the tune, and the fiddle joins it for the chorus."""
    verse = ('F#4 - - G4 A4 - | D5 - - - A4 - | B4 - - C#5 D5 - | A4 - - - - - | G4 - - A4 B4 - | A4 - G4 - E4 - | F#4 - E4 - D4 - | E4 - - - - - |'
             'F#4 - - G4 A4 - | D5 - - - A4 - | B4 - - C#5 D5 - | F#5 - - - D5 - | E5 - D5 - B4 - | C#5 - - B4 A4 - | D5 - - - - - | D5 - - - A4 -')
    chorus = ('B4 - D5 - G5 - | F#5 - - E5 D5 - | A4 - D5 - F#5 - | E5 - - D5 A4 - | B4 - D5 - G5 - | A5 - - G5 E5 - | F#5 - - - - - | D5 - - - F#5 - |'
              'G5 - - F#5 E5 - | E5 - - D5 C#5 - | F#5 - - E5 D5 - | B4 - - - D5 - | E5 - F#5 - G5 - | F#5 - E5 - C#5 - | D5 - - - - - | D5 - - - - -')
    under = ('G4 - B4 - B4 - | D5 - - C#5 B4 - | F#4 - A4 - D5 - | A4 - - - F#4 - | G4 - B4 - B4 - | C#5 - - B4 C#5 - | D5 - - - - - | B4 - - - D5 - |'
             'D5 - - D5 B4 - | C#5 - - B4 A4 - | D5 - - C#5 A4 - | F#4 - - - B4 - | G4 - A4 - B4 - | D5 - C#5 - A4 - | F#4 - - - - - | F#4 - - - - -')
    p = Band(34, 144, 'D E F# G A B C#')
    p.rhythm('D D', 0, drum=0.5, twinkle=0.7)
    p.rhythm('D D G D Em A D A', 2, drum=0.6, twinkle=0.6)
    p.rhythm('D D G Bm Em A D D', 10, drum=0.8, twinkle=0.9, tamb=0.5, glow=0.8)
    p.rhythm('G G D D G A D Bm G A D Bm Em A D', 18, pah=0.7, drum=1.0, twinkle=0.6, tamb=0.8, stamp=0.6, glow=1.0)
    p.sing('squeeze', verse, 2, 1.0, -0.1)
    p.sing('second', 'A3 - - - - - | F#4 - - - - - | G4 - - - - - | F#4 - - - B4 - | G4 - - - - - | E4 - - - - - | F#4 - - - - - | F#4 - - - - -', 10, 1.0, 0.35)
    p.sing('violin', chorus, 18, 1.0, 0.25)
    p.sing('squeeze', under, 18, 0.8, -0.25)
    p.sing('tune', chorus, 18, 0.55, 0.0)
    p.sing('soprano', halves(chorus)[1], 26, 0.55, -0.4)
    p.close('D', 33)
    p.finish('G_The_Hearth_Waltz')


def three_coppers():
    """Quick and cheeky: a whistling recorder over a bouncing bassoon, then a chorus with stamps and claps."""
    verse = ('E4 F4 G4 - G4 - | A4 G4 E4 - C4 - | F4 G4 A4 - A4 - | G4 - - - - - | E4 F4 G4 - G4 - | C5 B4 A4 - E4 - | F#4 - A4 - D5 - | B4 - - - - - |'
             'E4 F4 G4 - G4 - | A4 G4 E4 - C4 - | F4 G4 A4 - C5 - | D5 C5 A4 - F4 - | G4 - C5 - E5 - | D5 C5 B4 - G4 - | C5 - - - - - | C5 - - - G4 -')
    chorus = ('A4 - C5 - F5 - | E5 - - D5 C5 - | D5 - B4 - G4 - | C5 - - - - - | A4 - C5 - F5 - | E5 - - F5 G5 - | F#5 - E5 - D5 - | G5 - - - - - |'
              'A5 - G5 - F5 - | G5 - - E5 C5 - | A4 - C5 - F5 - | E5 - - - C5 - | D5 - E5 - F5 - | E5 - D5 - B4 - | C5 - - - G4 - | C5 - - - - -')
    under = ('F4 - A4 - A4 - | G4 - - G4 E4 - | B4 - G4 - D4 - | E4 - - - - - | F4 - A4 - A4 - | G4 - - D5 E5 - | A4 - C5 - A4 - | B4 - - - - - |'
             'C5 - C5 - A4 - | E5 - - C5 G4 - | F4 - A4 - A4 - | G4 - - - E4 - | F4 - A4 - A4 - | B4 - B4 - G4 - | E4 - - - D4 - | E4 - - - - -')
    p = Band(34, 176, 'C D E F G A B')
    p.rhythm('C C', 0, strum=0.7, bassoon=1.2, drum=0.7)
    p.rhythm('C C F C C Am D G', 2, strum=0.8, bassoon=1.2, drum=0.8)
    p.rhythm('C C F F C G C C', 10, bassoon=1.2, tamb=0.8, twinkle=0.8, glow=0.8)
    p.rhythm('F C G C F C D G F C F C Dm G C', 18, pah=1.0, bassoon=1.2, tamb=1.0, stamp=1.1, clap='48', glow=1.0)
    p.sing('soprano', verse, 2, 1.15, 0.2, 1)
    p.sing('tune', verse, 2, 0.8, -0.1)
    p.sing('squeeze', chorus, 18, 1.0, -0.2)
    p.sing('violin', under, 18, 0.75, 0.3)
    p.sing('tune', chorus, 18, 0.75, 0.0)
    p.sing('tenor', halves(chorus)[1], 26, 0.9, 0.35)
    p.close('C', 33)
    p.finish('H_Three_Coppers')


def home_before_dark():
    """The verse is in a minor key, out on the road; the chorus comes in from the cold."""
    verse = ('E4 - G4 - B4 - | B4 - - A4 G4 - | F#4 - A4 - D5 - | A4 - - - - - | G4 - C5 - E5 - | D5 - - B4 G4 - | A4 - - B4 C5 - | B4 - - - - - |'
             'E4 - G4 - B4 - | E5 - - D5 B4 - | D5 - - C5 A4 - | F#4 - - - A4 - | G4 - - A4 B4 - | C5 - - B4 A4 - | A4 - B4 - C5 - | D5 - - - D5 -')
    chorus = ('G5 - - F#5 E5 - | D5 - - - B4 - | C5 - E5 - G5 - | D5 - - - - - | E5 - - F#5 G5 - | E5 - - D5 C5 - | E5 - C5 - A4 - | D5 - - - D5 - |'
              'G5 - - F#5 E5 - | D5 - - - B4 - | C5 - E5 - G5 - | B5 - - A5 G5 - | E5 - - D5 C5 - | A4 - B4 - F#4 - | G4 - - - - - | G4 - - - - -')
    under = ('B4 - - D5 B4 - | B4 - - - G4 - | E4 - G4 - C5 - | B4 - - - - - | G4 - - A4 B4 - | C5 - - B4 G4 - | C5 - A4 - E4 - | A4 - - - A4 - |'
             'B4 - - D5 B4 - | B4 - - - G4 - | E4 - G4 - C5 - | G5 - - F#5 E5 - | C5 - - B4 A4 - | F#4 - D4 - D4 - | D4 - - - - - | D4 - - - - -')
    p = Band(34, 152, 'E F# G A B C D')
    p.rhythm('Em Em', 0, drum=0.5)
    p.rhythm('Em Em D D C G Am B', 2, drum=0.6)
    p.rhythm('Em Em D D C Am D D', 10, pah=0.7, drum=0.8, twinkle=0.8, glow=0.8)
    p.rhythm('G G C G Em C Am D G G C Em Am D G', 18, pah=1.0, bassoon=0.8, tamb=1.0, stamp=0.9, twinkle=0.6, clap='4', glow=1.0)
    p.sing('violin', verse, 2, 0.95, 0.2)
    p.sing('tune', halves(verse)[1], 10, 0.75, -0.1)
    p.sing('squeeze', chorus, 18, 1.0, -0.2)
    p.sing('violin', chorus, 18, 0.8, 0.3)
    p.sing('tenor', under, 18, 0.9, -0.35)
    p.sing('tune', chorus, 18, 0.6, 0.0)
    p.close('G', 33)
    p.finish('I_Home_Before_Dark')


SONGS = {'F2': last_orders, 'G': hearth_waltz, 'H': three_coppers, 'I': home_before_dark}
if __name__ == '__main__':
    for name in sys.argv[sys.argv.index('--') + 1:][2:] or SONGS:
        SONGS[name]()
