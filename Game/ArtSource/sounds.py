"""Makes DEEPFALL's sound effects (0.14.x) from CC0 recordings, listed in Resources/Sounds/CREDITS.txt.

Run:  blender -b --factory-startup -P sounds.py -- <raw downloads> <Assets/_Project/Resources/Sounds> [names to make]
Each recipe layers a few recordings: cut to the moment, re-pitched, filtered, then brought to a set loudness.
"""
import glob, os, re, sys, wave
import numpy as np
import aud

R = 44100
args = sys.argv[sys.argv.index('--') + 1:]
raw, out = args[:2]
only = args[2:]
rng = np.random.default_rng(14)
files, cache = {}, {}
for path in sorted(glob.glob(glob.escape(raw) + '/**/*', recursive=True)):
    if path.lower().endswith(('.ogg', '.wav', '.mp3', '.flac')) and '__MACOSX' not in path:
        files.setdefault(os.path.basename(path).lower(), path)


# ---------------------------------------------------------------- basics (everything is one channel, as it plays in the world)
def load(name):
    """A recording by its file name, or its beginning."""
    if name not in cache:
        key = name.lower()
        hit = files.get(key) or next((p for f, p in sorted(files.items()) if f.rsplit('.', 1)[0] == key), None) \
            or next((p for f, p in sorted(files.items()) if f.startswith(key)), None)
        if hit is None:
            raise KeyError(name)
        s = aud.Sound(hit)
        r = int(s.specs[0])
        d = s.data().astype(np.float64).mean(1)
        if r != R:
            f = np.fft.rfft(d)
            m = int(round(len(d) * R / r))
            g = np.zeros(m // 2 + 1, complex)
            k = min(len(f), len(g))
            g[:k] = f[:k]
            d = np.fft.irfft(g, m) * m / len(d)
        cache[name] = d - d.mean()
    return cache[name].copy()


def envelope(d, w=220):
    pad = np.pad(d, (0, (-len(d)) % w))
    return np.sqrt((pad.reshape(-1, w) ** 2).mean(1)), w


def onset(d, share=0.08):
    """From where it starts to sound."""
    e, w = envelope(d)
    return d[max(0, int(np.argmax(e > e.max() * share)) * w - 90):]


def cut(d, seconds, start=0.0, fade=None):
    d = d[int(start * R):][:int(seconds * R)].copy()
    n = min(len(d), int((fade if fade is not None else min(0.4 * seconds, 0.25)) * R))
    if n:
        d[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
    k = min(len(d), 60)
    d[:k] *= np.linspace(0, 1, k)
    return d


def deeper(d, by):
    """Slowed, so lower (above 1) or higher (below 1)."""
    return np.interp(np.arange(0, len(d) - 1, by), np.arange(len(d)), d)


def band(d, low=0, high=22050, soft=0.4):
    n = len(d) + 2048
    f, h = np.fft.rfft(d, n), np.fft.rfftfreq(n, 1 / R)
    g = np.ones(len(h))
    if low:
        g *= 1 / (1 + (low / np.maximum(h, 1e-3)) ** (2 / soft))
    if high < 22050:
        g *= 1 / (1 + (h / high) ** (2 / soft))
    return np.fft.irfft(f * g, n)[:len(d)]


def loud(d, w=0.05):
    """The loudest twentieth of a second, in dB."""
    e = np.sqrt(np.convolve(d ** 2, np.ones(int(w * R)) / int(w * R), 'same'))
    return 20 * np.log10(max(e.max(), 1e-9))


def at(d, db):
    return d * 10 ** ((db - loud(d)) / 20)


def mix(*parts):
    """Layers of (sound, how loud in dB, when in seconds)."""
    n = max(len(d) + int(t * R) for d, _, t in parts)
    buf = np.zeros(n)
    for d, db, t in parts:
        i = int(t * R)
        buf[i:i + len(d)] += at(d, db)
    return buf


def drive(d, amount):
    """Presses a sound against its limit, for weight."""
    d = d / max(np.abs(d).max(), 1e-9)
    return np.tanh(d * amount) / np.tanh(amount)


def hits(name, gap=0.35, share=0.2):
    """Where each blow begins in a recording of many, in seconds, the loudest first."""
    d = load(name)
    e, w = envelope(d)
    times, last = [], -9.0
    for i in np.flatnonzero(e > e.max() * share):
        t = i * w / R
        if t - last > gap:
            times.append((e[i:i + 20].max(), max(0.0, t - 0.004)))
        last = t
    return [t for _, t in sorted(times, reverse=True)]


def blow(name, i, seconds, by=1.0, low=0, high=22050):
    """One of the blows in a recording of many."""
    when = hits(name)
    return piece(name, seconds, by, low, high, start=when[i % len(when)] or 1e-4)


def noise(seconds, seed=0):
    return np.random.default_rng(seed).normal(size=int(seconds * R)) * 0.3


def thump(pitch, seconds, drop=0.55, click=0.0):
    """A soft low blow, falling in pitch."""
    t = np.arange(int(seconds * R)) / R
    f = pitch * (drop + (1 - drop) * np.exp(-t * 26))
    d = np.sin(2 * np.pi * np.cumsum(f) / R) * np.exp(-t * 5.5 / seconds) * np.minimum(1, t / 0.003)
    return d + click * band(noise(seconds, int(pitch)), 1500, 6000) * np.exp(-t * 90)


def room(d, seconds, wet=0.25, dark=3200, seed=5):
    """The stone round about."""
    n = int(seconds * R)
    t = np.arange(n) / R
    tail = np.random.default_rng(seed).normal(size=n) * np.exp(-t * 6.9 / seconds)
    tail[:int(0.009 * R)] = 0
    tail = band(tail, 70, dark)
    tail /= np.sqrt((tail ** 2).sum())
    size = len(d) + n
    return np.pad(d, (0, n)) + wet * np.fft.irfft(np.fft.rfft(d, size) * np.fft.rfft(tail, size), size)


def piece(name, seconds, by=1.0, low=0, high=22050, start=0.0, fade=None):
    """The usual way to take a part of a recording."""
    d = onset(load(name)) if start == 0 else load(name)
    d = cut(d, seconds * by, start, fade)
    d = deeper(d, by) if by != 1 else d
    return band(d, low, high) if low or high < 22050 else d


made = []


def whoosh(seconds, low, high, peak=0.45, seed=0):
    """Air cut by something moving."""
    n = int(seconds * R)
    t = np.linspace(0, 1, n)
    bell = np.where(t < peak, t / peak, (1 - t) / (1 - peak)) ** 2.2
    d = noise(seconds, seed)
    return (band(d, low * 0.6, high * 0.6) * (1 - bell) + band(d, low, high) * bell * 1.6) * bell


def ring(d, seconds):
    """Folds the end over the beginning, so it loops with no join."""
    n = int(seconds * R)
    t = np.linspace(0, np.pi / 2, n)
    body = d[:-n].copy()
    body[:n] = d[:n] * np.sin(t) + d[-n:] * np.cos(t)
    return body


def save_loop(name, d, db):
    """One that loops: a wave file, which ends exactly where it should."""
    if only and not any(re.fullmatch(o, name) for o in only):
        return
    d = np.clip(at(d - d.mean(), db), -0.95, 0.95)
    for old in glob.glob(os.path.join(out, name + ".*")) + glob.glob(os.path.join(out, name + "_1.*")):
        os.remove(old)
    with wave.open(os.path.join(out, name + "_1.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(R)
        f.writeframes((d * 32767).astype("<i2").tobytes())
    made.append(name)
    print(f"MADE {name} loop {len(d) / R:.2f}s loud {loud(d):6.1f} join {abs(d[0] - d[-1]):.4f}")


def save(name, takes, db, peak=-1.0):
    """Writes the takes of a sound at one loudness, replacing any there were."""
    if only and not any(re.fullmatch(o, name) for o in only):
        return
    takes = [t() if callable(t) else t for t in takes]
    for old in glob.glob(os.path.join(out, name + '_*.ogg')) + glob.glob(os.path.join(out, name + '.ogg')):
        if re.fullmatch(re.escape(name) + r'(_\d+)?\.ogg', os.path.basename(old)) and (len(takes) < number(old)):
            os.remove(old)
            if os.path.exists(old + '.meta'):
                os.remove(old + '.meta')
    for i, d in enumerate(takes, 1):
        d = at(d - d.mean(), db)
        top = 10 ** (peak / 20)
        over = np.abs(d) > top * 0.7
        d[over] = np.sign(d[over]) * (top * 0.7 + top * 0.3 * np.tanh((np.abs(d[over]) - top * 0.7) / (top * 0.3)))
        # A little silence to end on: the writer can repeat the last of what it is given.
        d = np.concatenate([d, np.zeros(4096)]).astype(np.float32)
        path = os.path.join(out, f'{name}_{i}.ogg')
        aud.Sound.buffer(np.ascontiguousarray(d[:, None]), R).write(path, R, aud.CHANNELS_MONO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 128000)
        made.append(f'{name}_{i}')
        print(f'MADE {name}_{i:<3d} {len(d) / R:5.2f}s loud {loud(d.astype(float)):6.1f} peak {20 * np.log10(np.abs(d).max()):5.1f}')


def number(path):
    m = re.search(r'_(\d+)\.ogg$', path)
    return int(m.group(1)) if m else 0


here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
for part in ('sounds_steps', 'sounds_combat', 'sounds_voices', 'sounds_places', 'sounds_hub', 'sounds_cutlass', 'sounds_pistol', 'sounds_longguns', 'sounds_melee', 'sounds_using'):
    recipe = os.path.join(here, part + '.py')
    if os.path.exists(recipe):
        exec(compile(open(recipe, encoding='utf-8').read(), recipe, 'exec'), globals())
print(f'{len(made)} recordings made')
