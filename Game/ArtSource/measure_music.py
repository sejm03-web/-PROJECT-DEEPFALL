"""Measures tracks, so that new ones match the rest: length, loudness, peak, and how cleanly each loops.

blender -b --factory-startup -P measure_music.py -- [folder]        (the game's own music if none is given)
"""
import glob
import os
import sys

import aud
import numpy as np

after = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
folder = after[0] if after else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/Music')
for path in sorted(p for kind in ('ogg', 'wav', 'flac', 'mp3') for p in glob.glob(os.path.join(folder, '*.' + kind))):
    sound = aud.Sound(path)
    rate = int(sound.specs[0])
    d = sound.data().astype(float)
    mono, w = d.mean(1), rate // 4
    level = np.array([np.mean(mono[i:i + w] ** 2) for i in range(0, max(1, len(mono) - w), w)])
    # The same measure as rms() in music.py: only the parts that sound.
    loud = 10 * np.log10(max(1e-12, level[level >= np.percentile(level, 40)].mean()))
    print(f'TRACK {os.path.basename(path):20s} {len(d) / rate:6.1f} s  {rate} Hz  {d.shape[1]} ch  loudness {loud:6.1f}  '
          f'peak {20 * np.log10(np.abs(d).max() + 1e-9):5.1f}  join {np.abs(d[0] - d[-1]).max():.3f}')
