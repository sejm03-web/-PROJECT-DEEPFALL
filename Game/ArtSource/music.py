"""Makes DEEPFALL's music and background sound (0.13.x).

Run:  blender -b --factory-startup -P music.py -- <raw downloads> <Assets/_Project/Resources>
The tracks come from CC0 recordings (see Resources/Music/CREDITS.txt); the fight layers are made here from nothing.
Everything that loops is built round a circle, so its end always meets its beginning.
"""
import os, sys
import wave
import numpy as np
import aud

R = 44100
raw, out = sys.argv[sys.argv.index('--') + 1:][:2]
MUSIC, SOUNDS = os.path.join(out, 'Music'), os.path.join(out, 'Sounds')
os.makedirs(MUSIC, exist_ok=True)
os.makedirs(SOUNDS, exist_ok=True)
rng = np.random.default_rng(13)


# ---------------------------------------------------------------- basics
def load(name):
    s = aud.Sound(os.path.join(raw, name))
    r, _ = s.specs
    d = s.data().astype(np.float64)
    if d.shape[1] == 1:
        d = np.repeat(d, 2, 1)
    return resample(d, int(r), R)


def resample(d, a, b):
    if a == b:
        return d
    n, m = len(d), int(round(len(d) * b / a))
    f = np.fft.rfft(d, axis=0)
    g = np.zeros((m // 2 + 1, d.shape[1]), complex)
    k = min(len(f), len(g))
    g[:k] = f[:k]
    return np.fft.irfft(g, m, axis=0) * m / n


def slower(d, by):
    """Played slower, so deeper."""
    x = np.arange(0, len(d) - 1, by)
    return np.stack([np.interp(x, np.arange(len(d)), d[:, c]) for c in range(d.shape[1])], 1)


def band(d, low=0, high=22050, soft=0.35):
    """Keeps a band of pitches, with gentle edges."""
    f = np.fft.rfft(d, axis=0)
    h = np.fft.rfftfreq(len(d), 1 / R)
    g = np.ones(len(h))
    if low:
        g *= 1 / (1 + (low / np.maximum(h, 1e-3)) ** (2 / soft))
    if high < 22050:
        g *= 1 / (1 + (h / high) ** (2 / soft))
    return np.fft.irfft(f * (g[:, None] if d.ndim > 1 else g), len(d), axis=0)


def rms(d):
    """Loudness of the parts that sound, in dB."""
    m, w = d.mean(1) if d.ndim > 1 else d, R // 4
    lev = np.array([np.mean(m[i:i + w] ** 2) for i in range(0, max(1, len(m) - w), w)])
    return 10 * np.log10(max(1e-12, lev[lev >= np.percentile(lev, 40)].mean()))


def level(d, to, peak=-1.5):
    """Brings to a loudness, easing down anything that would clip."""
    d = d * 10 ** ((to - rms(d)) / 20)
    top = 10 ** (peak / 20)
    m = np.abs(d).max(1) if d.ndim > 1 else np.abs(d)
    w = R // 50
    pad = np.concatenate([m[-w:], m, m[:w]])
    hold = np.array([pad[i:i + 2 * w].max() for i in range(0, len(pad) - w, w)])
    gain = np.minimum(1, top / np.maximum(hold, 1e-9))
    gain = np.minimum(gain, np.minimum(np.roll(gain, 1), np.roll(gain, -1)))
    g = np.interp(np.arange(len(m)), np.arange(len(gain)) * w, gain)
    d = d * (g[:, None] if d.ndim > 1 else g)
    return np.clip(d, -top, top)


def ring(d, seconds):
    """Folds the end over the beginning, so it loops with no join."""
    n = int(seconds * R)
    t = np.linspace(0, np.pi / 2, n)[:, None]
    body = d[:-n].copy()
    body[:n] = d[:n] * np.sin(t) + d[-n:] * np.cos(t)
    return body


def tile(d, length, fade=0.4):
    """Fills a circle of this many samples with a loop, crossfading each join."""
    n = int(fade * R)
    out = np.zeros((length, 2))
    step = len(d) - n
    count = max(1, round(length / step))
    step = length / count
    t = np.linspace(0, np.pi / 2, n)[:, None]
    piece = d.copy()
    piece[:n] *= np.sin(t)
    piece[-n:] *= np.cos(t)
    for i in range(count):
        put(out, piece, int(i * step))
    return out


def put(buf, d, at, gain=1.0):
    """Adds into a circle, running round past its end."""
    i = (np.arange(len(d)) + at) % len(buf)
    np.add.at(buf, i, d * gain)


def hall(d, seconds, wet, dark=3500, loop=True):
    """A stone hall's echo; on a loop the tail runs round."""
    n = len(d) if loop else len(d) + int(seconds * R)
    m = int(min(seconds * R, n))
    t = np.arange(m) / R
    tail = rng.normal(size=(m, 2)) * np.exp(-t * 6.9 / seconds)[:, None]
    tail[:int(0.012 * R)] = 0
    tail = band(tail, 90, dark)
    tail /= np.sqrt((tail ** 2).sum(0)).mean()
    dry = np.zeros((n, 2))
    dry[:len(d)] = d
    return dry + wet * np.fft.irfft(np.fft.rfft(dry, axis=0) * np.fft.rfft(tail, n, axis=0), n, axis=0)


def save(folder, name, d, wav=False):
    path = os.path.join(folder, name + ('.wav' if wav else '.ogg'))
    s = aud.Sound.buffer(np.ascontiguousarray(d.astype(np.float32)), R)
    ch = aud.CHANNELS_STEREO if d.shape[1] == 2 else aud.CHANNELS_MONO
    if wav:
        # Not by aud, which fills its last buffer with stale sound: these must loop exactly.
        with wave.open(path, 'wb') as out:
            out.setnchannels(ch)
            out.setsampwidth(2)
            out.setframerate(R)
            out.writeframes((np.clip(d, -1, 1) * 32767).astype('<i2').tobytes())
    else:
        s.write(path, R, ch, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 160000)
    print(f'MADE {name:18s} {len(d) / R:6.1f}s  loud {rms(d):6.1f}  peak {20 * np.log10(np.abs(d).max()):5.1f}  join {np.abs(d[0] - d[-1]).max():.4f}  {os.path.getsize(path) // 1024} KB')


# ---------------------------------------------------------------- the tracks
def tracks():
    save(MUSIC, 'Hub_1', level(ring(load('LoopTheOldTowerInnwav/file.wav'), 0.05), -21))
    save(MUSIC, 'Hub_2', level(load('Tavern0ogg/file.ogg'), -21))
    save(MUSIC, 'Dungeon_1', level(load('dungeon0020ogg/file.ogg'), -21))
    save(MUSIC, 'Cathedral_1', level(ring(load('forest20ogg/file.ogg'), 0.5), -21))
    fog = load('whispersinthefogogg/file.ogg')
    save(MUSIC, 'Fortress_1', level(hall(tile(fog, (len(fog) - 1764) * 4, 0.04), 3.0, 0.5), -21))
    save(MUSIC, 'Boss_1', level(ring(load('Looping5Dwav/file.wav'), 0.05), -17))


# ---------------------------------------------------------------- the fight layers: 90 beats a minute, eight bars
BEAT = 29400
LONG = BEAT * 32


def drum(pitch, seconds, hard):
    """A big skin drum: a falling note, a second note in the skin, and the slap of the stick."""
    n = int(seconds * R)
    t = np.arange(n) / R
    fall = pitch * (1 + 0.75 * np.exp(-t * 26))
    p = 2 * np.pi * np.cumsum(fall) / R
    body = np.sin(p) * np.exp(-t * 4.6 / seconds) + 0.35 * np.sin(p * 1.59 + 0.4) * np.exp(-t * 11 / seconds) + 0.16 * np.sin(p * 2.3) * np.exp(-t * 18 / seconds)
    slap = band(rng.normal(size=n), 500, 2600) * np.exp(-t * 70) * 1.3 * hard
    d = np.tanh((body + slap) * (0.9 + 0.5 * hard)) * np.minimum(1, t * 700)
    d *= np.minimum(1, (n - np.arange(n)) / (0.03 * R))
    return d * hard


def side(d, pan):
    a = (pan + 1) * np.pi / 4
    return np.stack([d * np.cos(a), d * np.sin(a)], 1) * 1.414


def beat(buf, at, pitch, seconds, hard, pan=0.0):
    hard *= rng.uniform(0.9, 1.05)
    put(buf, side(drum(pitch * rng.uniform(0.985, 1.015), seconds, hard), pan), int(at * BEAT + rng.uniform(-0.006, 0.006) * R) % LONG)


def low_string(note, slow, seed):
    """Several bowed strings a little apart in tune, turning with the circle so the loop has no join."""
    r = np.random.default_rng(seed)
    t = np.arange(LONG) / R
    total = LONG / R
    d = np.zeros((LONG, 2))
    for i in range(5):
        cycles = round(note * (1 + r.uniform(-0.004, 0.004)) * total)
        wob = 0.35 * np.sin(2 * np.pi * (round(total * r.uniform(4.2, 5.4)) * t / total + r.random()))
        voice = np.zeros(LONG)
        for h in range(1, 13):
            voice += np.sin(h * (2 * np.pi * cycles * t / total + wob) + r.uniform(0, 6.28)) / h ** 1.35
        swell = 0.62 + 0.38 * np.sin(2 * np.pi * (slow * t / total + r.random() * 0.25))
        d += side(voice * swell, r.uniform(-0.6, 0.6))
    return d / 5


def fight():
    # The pulse: a heartbeat under everything, and one deep held note.
    d = np.zeros((LONG, 2))
    for bar in range(8):
        beat(d, bar * 4, 46, 0.9, 0.8)
        beat(d, bar * 4 + 0.5, 43, 0.7, 0.45)
        beat(d, bar * 4 + 2, 46, 0.9, 0.62)
        beat(d, bar * 4 + 2.5, 43, 0.7, 0.36)
    d += 0.16 * band(low_string(36.71, 2, 1), 30, 260)
    save(MUSIC, 'Fight_Pulse', level(hall(d, 1.6, 0.25, 1800), -21), wav=True)

    # The drums: a big pair, a smaller answering pair, and dry sticks.
    d = np.zeros((LONG, 2))
    big = [(0, 1.0), (0.75, 0.55), (1.5, 0.8), (2.5, 0.65), (3, 0.85)]
    turn = [(0, 1.0), (0.5, 0.6), (1, 0.75), (1.5, 0.85), (2, 0.8), (2.5, 0.9), (3, 0.95), (3.5, 1.0)]
    for bar in range(8):
        for at, hard in (turn if bar in (3, 7) else big):
            beat(d, bar * 4 + at, 58 if at in (0, 2, 3) else 66, 1.0, hard, -0.25)
        for at, hard in [(1, 0.5), (1.25, 0.32), (2, 0.5), (3.5, 0.42)] + ([(2.75, 0.4), (3.25, 0.45), (3.75, 0.55)] if bar % 2 else []):
            beat(d, bar * 4 + at, 104, 0.45, hard, 0.4)
        for i in range(8):
            n = int(0.05 * R)
            tick = band(rng.normal(size=n), 1400, 5200) * np.exp(-np.arange(n) / R * 120)
            put(d, side(tick * (0.24 if i % 2 else 0.13) * rng.uniform(0.8, 1.1), 0.65), int((bar * 4 + i * 0.5) * BEAT))
    save(MUSIC, 'Fight_Drums', level(hall(d, 2.0, 0.38, 3200), -18), wav=True)

    # The tension: low strings a half step apart, leaning on each other, and a thin high note that comes and goes.
    d = 0.9 * low_string(73.42, 2, 2) + 0.55 * low_string(77.78, 3, 3) + 0.5 * low_string(110.0, 1, 4)
    high = low_string(587.33, 1, 5) + 0.7 * low_string(622.25, 1, 6)
    t = np.arange(LONG) / LONG
    d = band(d, 45, 900) + 0.13 * band(high, 400, 3000) * (np.clip(np.sin(2 * np.pi * (t - 0.35)), 0, 1) ** 2)[:, None]
    save(MUSIC, 'Fight_Tension', level(hall(d, 2.6, 0.5, 2600), -23), wav=True)


# ---------------------------------------------------------------- the places
def swells(n, turns, low, seed):
    r = np.random.default_rng(seed)
    t = np.arange(n) / n
    s = sum(np.sin(2 * np.pi * (k * t + r.random())) for k in turns) / len(turns)
    return (low + (1 - low) * (0.5 + 0.5 * np.clip(s * 1.4, -1, 1)))[:, None]


def places():
    even = lambda d: d / np.maximum(1, np.interp(np.arange(len(d)), np.arange(0, len(d), R // 2)[:len(d) // (R // 2)],
        [np.sqrt(np.mean(d[i:i + R // 2] ** 2)) / 0.09 for i in range(0, len(d) - R // 2, R // 2)][:len(d) // (R // 2)]))[:, None]
    cave = ring(even(load('darkcavernambient001ogg/file.ogg')), 3)
    save(MUSIC, 'Air_Dungeon', level(band(cave, 40, 2400), -27))
    n = R * 80
    drips = tile(load('atmosbasementmp3flac/file.flac'), n, 0.5)
    lap = band(slower(load('bubblesloop1ampwav/file.wav'), 0.55), 60, 520)
    air = band(tile(load('loopogg/file.ogg'), n, 0.6), 60, 700)
    d = 0.5 * level(drips, -30) + 0.9 * level(tile(lap, n, 1.2), -30) * swells(n, (3, 5, 8), 0.25, 7) + 0.6 * level(air, -30) * swells(n, (2, 3), 0.4, 8)
    save(MUSIC, 'Air_Cathedral', level(hall(d, 4.0, 0.55, 2600), -27))
    open_air = tile(ring(load('dungeonambient10ogg/file.ogg'), 2), R * 90, 1.0)
    n = R * 90
    wind = band(tile(slower(load('loopogg/file.ogg'), 0.8), n, 1.0), 120, 1500) * swells(n, (4, 7, 9), 0.12, 9)
    save(MUSIC, 'Air_Fortress', level(0.8 * level(open_air, -30) + level(wind, -27), -26))


# ---------------------------------------------------------------- far-off sounds
def far(name, take, pieces, seconds, dark, loud=-24):
    """Something a long way off: slowed, dulled, and mostly echo."""
    d = np.zeros((int(seconds * R), 2))
    for file, by, at, gain in pieces:
        s = slower(load(file), by)[:len(d) - int(at * R)]
        s = s * np.minimum(1, np.arange(len(s)) / 60)[:, None]
        d[int(at * R):int(at * R) + len(s)] += s * gain
    d = hall(band(d, 70, dark), 3.4, 1.5, dark, loop=False)
    n = int(0.5 * R)
    d[-n:] *= np.linspace(1, 0, n)[:, None]
    save(SOUNDS, f'{name}_{take}', level(d.mean(1, keepdims=True), loud, -3))


def odds():
    w, s = '100CC0woodmetalSFXzip/', '100CC0SFX0zip/'
    far('FarChain', 1, [(w + 'metal_falling_01.ogg', 0.62, 0, 1), (w + 'keys_03.ogg', 0.5, 0.9, 0.5)], 3.4, 2300)
    far('FarChain', 2, [(w + 'keys_01.ogg', 0.45, 0, 0.8), (w + 'metal_falling_02.ogg', 0.55, 0.7, 0.7)], 3.2, 2100)
    far('FarChain', 3, [(w + 'keys_06.ogg', 0.42, 0, 1), (w + 'keys_02.ogg', 0.5, 1.1, 0.6)], 3.0, 2200)
    far('FarStone', 1, [(w + 'wood_hit_05.ogg', 0.45, 0, 1), (s + 'slam_03.ogg', 0.4, 0.35, 0.5), (w + 'wood_hit_07.ogg', 0.6, 1.0, 0.25)], 2.6, 900)
    far('FarStone', 2, [(s + 'slam_03.ogg', 0.33, 0, 0.9), (w + 'wood_hit_09.ogg', 0.5, 0.8, 0.3)], 2.8, 800)
    far('FarStone', 3, [(w + 'wood_hammer_02.ogg', 0.38, 0, 0.8), (w + 'wood_falling_04.ogg', 0.45, 0.25, 0.5)], 2.4, 1000)
    far('FarTimber', 1, [(w + 'wood_squeak_01.ogg', 0.24, 0, 1)], 3.0, 1500)
    far('FarTimber', 2, [(w + 'wood_squeak_02.ogg', 0.2, 0, 1), (w + 'wood_cracking_04.ogg', 0.5, 1.4, 0.3)], 3.0, 1400)
    far('FarTimber', 3, [(w + 'wood_cracking_03.ogg', 0.3, 0, 0.7), (w + 'wood_squeak_01.ogg', 0.18, 0.5, 0.8)], 3.6, 1300)
    # A great bell, made here: its partials, struck softly and heard through water and stone.
    for take, note in ((1, 98.0), (2, 87.3)):
        t = np.arange(int(6 * R)) / R
        b = sum(g * np.sin(2 * np.pi * note * p * t + p) * np.exp(-t * f) for p, g, f in
                ((0.5, 0.8, 0.45), (1, 1, 0.6), (1.19, 0.7, 0.8), (1.5, 0.35, 1.0), (2, 0.6, 1.1), (2.51, 0.25, 1.7), (3.01, 0.2, 2.2)))
        b *= np.minimum(1, t * 90)
        d = hall(band(np.stack([b, b], 1), 40, 900), 4.5, 1.4, 900, loop=False)
        n = R
        d[-n:] *= np.linspace(1, 0, n)[:, None]
        save(SOUNDS, f'FarBell_{take}', level(d.mean(1, keepdims=True), -24, -3))


for step in (tracks, fight, places, odds):
    step()
