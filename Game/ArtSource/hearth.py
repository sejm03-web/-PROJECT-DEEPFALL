"""The hideout's own music (0.14.8), made from nothing: a lute, a fiddle, a whistle, a frame drum and a low string.

Run:  blender -b --factory-startup -P hearth.py -- <Assets/_Project/Resources/Music> [1 or 2]
Two tunes in major keys, bright and hopeful: a jig for a full house, and a walking song for setting out. Both are 110 seconds
long and are built round a circle, so the end meets the beginning.
"""
import os, sys
import numpy as np
import aud

R = 44100
out = sys.argv[sys.argv.index('--') + 1:][0]
rng = np.random.default_rng(148)
NAMES = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def pitch(note):
    """'D3', 'Bb2', 'F#4' to cycles a second."""
    n = NAMES[note[0]] + note.count('#') - note[1:].count('b')
    return 440.0 * 2 ** ((n + 12 * (int(note[-1]) + 1) - 69) / 12)


def pluck(note, loud=1.0, long=4.5):
    """A gut string, plucked a little way along: each overtone rings a shorter time than the one below."""
    f = pitch(note) * 2 ** (rng.normal(0, 2.5) / 1200)
    t = np.arange(int(long * R)) / R
    at, d = 0.17 + rng.uniform(-0.02, 0.02), np.zeros(len(t))
    for k in range(1, 26):
        h = k * f * np.sqrt(1 + 0.00012 * k * k)
        if h > 9000:
            break
        # Two ways of shaking, a hair apart: the slow beat of a real string.
        a = abs(np.sin(np.pi * k * at)) / k ** (1.35 - 0.25 * loud)
        fall = 0.75 + f / 420 + 0.10 * k ** 1.35
        d += a * np.exp(-t * fall) * (np.sin(2 * np.pi * h * t + rng.uniform(0, 0.4)) + 0.35 * np.sin(2 * np.pi * h * 1.0007 * t) * np.exp(-t * fall * 0.3))
    # The finger, and the wooden body.
    n = int(0.05 * R)
    tap = np.convolve(rng.normal(size=n), np.ones(24) / 24, 'same') * np.exp(-np.arange(n) / R * 90)
    d[:n] += tap * 0.5
    for body, q in ((108, 22), (212, 30), (330, 40)):
        d[:int(0.3 * R)] += 0.07 * np.sin(2 * np.pi * body * t[:int(0.3 * R)]) * np.exp(-t[:int(0.3 * R)] * q)
    d[:40] *= np.linspace(0, 1, 40)
    d[-2000:] *= np.linspace(1, 0, 2000)
    return d * loud


def band(d, low, high, soft=0.35):
    f, h = np.fft.rfft(d, axis=0), np.fft.rfftfreq(len(d), 1 / R)
    g = 1 / (1 + (low / np.maximum(h, 1e-3)) ** (2 / soft)) / (1 + (h / high) ** (2 / soft))
    return np.fft.irfft(f * g[:, None], len(d), axis=0)


def cave(d, seconds, wet, dark):
    """Its echo, running round the loop."""
    m = int(seconds * R)
    t = np.arange(m) / R
    tail = rng.normal(size=(m, 2)) * np.exp(-t * 6.9 / seconds)[:, None]
    tail[:int(0.028 * R)] = 0
    tail = band(tail, 120, dark)
    tail /= np.sqrt((tail ** 2).sum(0)).mean()
    return d + wet * np.fft.irfft(np.fft.rfft(d, axis=0) * np.fft.rfft(tail, len(d), axis=0), len(d), axis=0)


def fiddle(note, seconds, loud=1.0):
    """A bowed string: quick to speak, a little shake once it settles, sweetened so that it never saws."""
    n = int((seconds + 0.09) * R)
    t, d, f = np.arange(n) / R, np.zeros(n), pitch(note)
    for part in range(2):
        shake = 0.0032 * np.sin(2 * np.pi * (5.4 + rng.uniform(-0.3, 0.3)) * t + rng.uniform(0, 6)) * np.clip((t - 0.16) * 4, 0, 1)
        scoop = -0.012 * np.exp(-t * 38)
        phase = 2 * np.pi * np.cumsum(f * (1 + rng.normal(0, 0.0009) + shake + scoop)) / R
        for k in range(1, 16):
            h = k * f
            if h > 7000:
                break
            # The wooden body favours some places in the sound over others.
            body = 0.45 + np.exp(-((h - 480) / 260) ** 2) + 0.75 * np.exp(-((h - 1150) / 500) ** 2) + 0.35 * np.exp(-((h - 2600) / 800) ** 2)
            d += body * np.sin(k * phase + rng.uniform(0, 6)) / k ** 1.25
    bow = np.convolve(rng.normal(size=n), np.ones(6) / 6, 'same') * 0.05
    shape = np.minimum(1, t / 0.045) * np.clip((seconds + 0.09 - t) / 0.1, 0, 1) * (0.82 + 0.18 * np.exp(-t * 7))
    return (d + bow) * shape * loud


def whistle(note, seconds, loud=1.0):
    """A wooden whistle: nearly one pure note, with breath in it."""
    n = int((seconds + 0.05) * R)
    t, f = np.arange(n) / R, pitch(note)
    phase = 2 * np.pi * np.cumsum(f * (1 + 0.004 * np.sin(2 * np.pi * 5 * t) * np.clip((t - 0.2) * 3, 0, 1) - 0.02 * np.exp(-t * 55))) / R
    breath = rng.normal(size=n)
    breath = np.convolve(breath, np.ones(5) / 5, 'same') - np.convolve(breath, np.ones(40) / 40, 'same')
    d = np.sin(phase) + 0.22 * np.sin(2 * phase + 0.6) + 0.07 * np.sin(3 * phase) + breath * (0.05 + 0.25 * np.exp(-t * 45))
    return d * np.minimum(1, t / 0.028) * np.clip((seconds + 0.05 - t) / 0.06, 0, 1) * loud


def drum(loud=1.0, high=False):
    """A frame drum, under the hand or by its rim."""
    t = np.arange(int(0.4 * R)) / R
    low = 150 if high else 78
    d = np.sin(2 * np.pi * (low * t + low * 0.35 * (1 - np.exp(-t * 30)) / 30)) * np.exp(-t * (26 if high else 13))
    d += 0.3 * np.sin(2 * np.pi * low * 1.59 * t) * np.exp(-t * 30)
    skin = np.convolve(rng.normal(size=len(t)), np.ones(9) / 9, 'same') * np.exp(-t * 85)
    return (d + skin * (0.9 if high else 0.5)) * np.minimum(1, t / 0.002) * loud


def jingle(loud=1.0, long=0.09):
    """A tambourine, shaken lightly."""
    t = np.arange(int(0.25 * R)) / R
    d = sum(np.sin(2 * np.pi * f * rng.uniform(0.99, 1.01) * t + rng.uniform(0, 6)) for f in (4100, 5230, 6170, 7350, 8420)) * 0.25
    hiss = rng.normal(size=len(t))
    return (d + (hiss - np.convolve(hiss, np.ones(6) / 6, 'same')) * 0.6) * np.minimum(1, t / 0.006) * np.exp(-t / long * 2) * loud


CHORDS = {'D': 'D3 A3 D4 F#4', 'G': 'G2 D3 G3 B3 D4', 'A': 'A2 E3 A3 C#4 E4', 'Bm': 'B2 F#3 B3 D4 F#4', 'C': 'C3 G3 C4 E4', 'Em': 'E3 G3 B3 E4', 'Am': 'A2 E3 A3 C4 E4', 'D/': 'D3 A3 C4 F#4'}
BASS = {'D': ('D2', 'A2'), 'G': ('G2', 'D2'), 'A': ('A2', 'E2'), 'Bm': ('B2', 'F#2'), 'C': ('C2', 'G2'), 'Em': ('E2', 'B2'), 'Am': ('A2', 'E2'), 'D/': ('D2', 'A2')}
TEMPO = 192 * 60 / 110


class Tune:
    def __init__(self, bars, beats, steps):
        self.beat, self.beats, self.steps = 60 / TEMPO, beats, steps
        self.bus = {k: np.zeros((int(bars * beats * self.beat * R), 2)) for k in ('lute', 'lead', 'fiddle', 'whistle', 'bass', 'drum', 'jingle')}

    def add(self, bus, d, bar, beat, side, loose=0.007):
        into = self.bus[bus]
        i = (np.arange(len(d)) + int(((bar * self.beats + beat) * self.beat + max(-0.01, rng.normal(0.004, loose))) * R)) % len(into)
        a = (side + 1) * np.pi / 4
        np.add.at(into, i, np.stack([d * np.cos(a), d * np.sin(a)], 1))

    def strum(self, chord, bar, beat, loud, up=False, long=0.9):
        notes = CHORDS[chord].split()
        for i, note in enumerate(reversed(notes[1:]) if up else notes):
            self.add('lute', pluck(note, loud * rng.uniform(0.8, 1.05) * (0.9 if up else 1), long), bar, beat + i * 0.021, -0.35 + 0.05 * i, 0.002)

    def tune(self, bus, line, bar, loud=1.0, octave=0, side=0.2):
        """A bar of the tune: a note for each step, '-' to hold and '.' to rest."""
        marks, step = line.split(), self.beats / self.steps
        for i, note in enumerate(marks):
            if note in '-.':
                continue
            held = 1
            while i + held < len(marks) and marks[i + held] == '-':
                held += 1
            note = note[:-1] + str(int(note[-1]) + octave)
            seconds, hard = held * step * self.beat, loud * (1.08 if i % (self.steps // self.beats) == 0 else 0.9) * rng.uniform(0.92, 1.05)
            if bus == 'lead':
                self.add(bus, pluck(note, hard, max(1.4, seconds + 0.9)), bar, i * step, side)
            else:
                # Now and then a quick turn into the note.
                if held > 1 and rng.random() < 0.22:
                    self.add(bus, (fiddle if bus == 'fiddle' else whistle)(note, 0.05, hard * 0.5), bar, i * step - 0.09, side)
                self.add(bus, (fiddle if bus == 'fiddle' else whistle)(note, seconds * 0.96, hard), bar, i * step, side)

    def save(self, name):
        level = dict(lute=0.062, lead=0.085, fiddle=0.07, whistle=0.05, bass=0.07, drum=0.085, jingle=0.011)
        top = dict(lute=7000, lead=8000, fiddle=4600, whistle=7000, bass=1600, drum=4200, jingle=11000)
        d = 0
        for k, b in self.bus.items():
            loud = np.sqrt((b[np.abs(b).max(1) > 1e-4] ** 2).mean())
            d = d + band(b, 50, top[k]) * level[k] / loud
        d = band(cave(d, 1.5, 0.26, 4200), 45, 10000)
        w = R // 4
        lev = np.array([np.mean(d[i:i + w] ** 2) for i in range(0, len(d) - w, w)])
        d *= 10 ** (-20 / 20) / np.sqrt(lev[lev >= np.percentile(lev, 40)].mean())
        d = np.tanh(d / 0.8) * 0.8
        path = os.path.join(out, name + '.ogg')
        aud.Sound.buffer(np.ascontiguousarray(d.astype(np.float32)), R).write(path, R, aud.CHANNELS_STEREO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 160000)
        print(f'MADE {name} {len(d) / R:.1f}s peak {20 * np.log10(np.abs(d).max()):.1f} join {np.abs(d[0] - d[-1]).max():.4f} {os.path.getsize(path) // 1024} KB')


def full_house():
    """Hub_1, a jig: the lute has the tune first, then the fiddle, then everyone."""
    p = Tune(96, 2, 6)
    a = [('D', 'F#4 - A4 D5 - A4'), ('D', 'B4 A4 F#4 D4 - E4'), ('G', 'G4 - B4 D5 B4 G4'), ('A', 'E4 - F#4 A4 - -'),
         ('D', 'F#4 - A4 D5 - E5'), ('Bm', 'F#5 - D5 B4 - D5'), ('G A', 'B4 D5 B4 A4 F#4 E4'), ('D', 'D4 - - D4 - E4')]
    b = [('G', 'G5 - F#5 D5 - B4'), ('D', 'A4 - D5 F#5 - -'), ('A', 'E5 - D5 C#5 - E5'), ('Bm', 'D5 B4 - F#4 - -'),
         ('G', 'G4 B4 D5 G5 - F#5'), ('D', 'F#5 - D5 A4 - D5'), ('A', 'E5 F#5 E5 C#5 - A4'), ('D', 'D5 - - D4 - -')]
    for bar, (chord, line) in enumerate((a + a + b + b) * 3):
        turn, at = bar // 32, bar % 32
        both = chord.split()
        for half in range(2):
            c = both[min(half, len(both) - 1)]
            p.strum(c, bar, half, 0.6 if half == 0 else 0.5)
            p.strum(c, bar, half + 2 / 3, 0.34, True, 0.6)
            p.add('bass', pluck(BASS[c][half if len(both) == 1 else 0], 0.8, 1.3), bar, half, 0.0)
        # The hand drum: one, and-a two, and-a; a roll into each new part. It is there from the first bar.
        full = 0.8 if turn == 0 and at < 16 else 1.0
        for beat, loud, high in ((0, 1.0, False), (1 / 3, 0.22, True), (2 / 3, 0.42, True), (1, 0.7, False), (4 / 3, 0.22, True), (5 / 3, 0.46, True)):
            p.add('drum', drum(loud * full * rng.uniform(0.88, 1.08), high), bar, beat, 0.1)
        if at % 8 == 7:
            for i in range(4):
                p.add('drum', drum(0.3 + 0.1 * i, i % 2 == 0), bar, 1 + (i + 0.5) / 4, 0.1)
        if turn > 0 or at >= 16:
            for beat, loud in ((0, 0.5), (2 / 3, 0.45), (1, 1.0), (5 / 3, 0.5)):
                p.add('jingle', jingle(loud * rng.uniform(0.85, 1.1)), bar, beat, -0.3)
        if turn == 0:
            p.tune('lead', line, bar, 1.0 if at < 16 else 0.9, 0, 0.15)
            if at >= 16:
                p.tune('whistle', line, bar, 0.7, 0, 0.4)
        elif turn == 1:
            p.tune('fiddle', line, bar, 0.95, 0, 0.3)
            if at >= 24:
                p.tune('lead', line, bar, 0.7, 0, -0.1)
        else:
            p.tune('fiddle', line, bar, 0.95, 0, 0.3)
            p.tune('whistle', line, bar, 0.6 if at < 16 else 0.8, 1 if at < 16 else 0, -0.35)
            p.tune('lead', line, bar, 0.6, 0, 0.0)
    p.save('Hub_1')


def setting_out():
    """Hub_2, a walking song: a picked lute, a whistle, and a fiddle beneath."""
    p = Tune(48, 4, 8)
    a = [('G', 'B4 - - D5 - - B4 -'), ('C', 'C5 - B4 - G4 - E4 -'), ('G', 'D4 - G4 - B4 - D5 -'), ('D', 'A4 - - - - - B4 C5'),
         ('Em', 'B4 - - G4 E4 - G4 -'), ('C', 'E5 - - D5 C5 - B4 -'), ('D/', 'A4 - B4 - C5 - A4 -'), ('G', 'G4 - - - - - A4 -')]
    b = [('C', 'E5 - - - G5 - E5 -'), ('G', 'D5 - - - B4 - G4 -'), ('Am', 'C5 - B4 - A4 - C5 -'), ('D', 'D5 - - - - - D5 -'),
         ('C', 'E5 - D5 - C5 - E5 -'), ('G', 'D5 - B4 - G4 - B4 -'), ('D/', 'A4 - - B4 C5 - F#4 -'), ('G', 'G4 - - - - - - -')]
    under = {'G': 'B3', 'C': 'E4', 'D': 'A3', 'D/': 'C4', 'Em': 'G3', 'Am': 'C4'}
    for bar, (chord, line) in enumerate(a + a + b + a + b + a):
        part, notes = bar // 8, CHORDS[chord].split()
        for step, string in enumerate((0, 2, 1, 3, 2, -1, 1, 3)):
            p.add('lute', pluck(notes[min(string, len(notes) - 1)], (0.75 if step % 4 == 0 else 0.48) * rng.uniform(0.85, 1.05), 1.5), bar, step / 2, -0.3 + 0.04 * step)
        p.add('bass', pluck(BASS[chord][0], 0.85, 1.8), bar, 0, 0.0)
        p.add('bass', pluck(BASS[chord][1], 0.6, 1.4), bar, 2, 0.0)
        # The hand drum walks with them, from the first bar.
        for beat, loud, high in ((0, 0.95, False), (1, 0.42, True), (1.5, 0.22, True), (2, 0.75, False), (2.5, 0.3, False), (3, 0.46, True), (3.5, 0.24, True)):
            p.add('drum', drum(loud * (0.75 if part == 0 else 1.0) * rng.uniform(0.88, 1.08), high), bar, beat, 0.1)
        if part in (2, 4, 5):
            for beat in range(4):
                p.add('jingle', jingle((1.0 if beat % 2 else 0.45) * rng.uniform(0.85, 1.1)), bar, beat, -0.3)
        if part == 0:
            p.tune('lead', line, bar, 1.0, 0, 0.15)
        elif part in (1, 2, 5):
            p.tune('whistle', line, bar, 0.85, 0, 0.3)
            p.add('fiddle', fiddle(under[chord], 3.8 * p.beat, 0.4), bar, 0, -0.3)
        else:
            p.tune('fiddle', line, bar, 0.85, 0, 0.3)
        if part in (4, 5):
            p.tune('lead', line, bar, 0.7, 0, 0.0)
    p.save('Hub_2')


# theme.py borrows the instruments, so the tunes are only made when this is run itself.
if __name__ == '__main__':
    which = sys.argv[sys.argv.index('--') + 1:][1:]
    for number, piece in ('1', full_house), ('2', setting_out):
        if not which or number in which:
            piece()
