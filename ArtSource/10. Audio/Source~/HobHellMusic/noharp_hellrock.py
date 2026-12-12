# Review variants of BakeryHellRock without the harp layer (numpy + ffmpeg + git only, fixed seeds).
#   intro (9.994 s) = intro_hellrock.build(), unchanged
#   riff            = original guitar part minus the harp (= BakeryPrepare, same alignment)
#   HR1 Raw    nothing added
#   HR2 Oven   oven drone E1/E2/B2 + hot wind under the riff (continues the intro / hell ambience)
#   HR3 Lead   new E-minor distorted lead melody on the riff chords
#   HR4 Choir  low organ + formant choir pads on the riff chords
#
# Harp removal: the original mix = rock + BakeryPrepare * (slowly varying gain/EQ), lag 0
# (4 s windows: lag 0..2 samples, gain 0.87..1.16). Per STFT bin (2048 / hop 512) a complex
# transfer H is estimated by least squares over +-40 frames (+-0.46 s) and +-4 bins, then
# H * STFT(BakeryPrepare) is subtracted. Measured (harp-predictable energy, long-window
# projection): -20.1 dB -> -45.9 dB in the riff (about 26 dB less, 25-34 dB per 4 s window,
# 12-17 dB in the final fermata where it is already 26 dB under the rock). Over-fit check with a
# wrong (time-shifted) reference removes only 0.19 dB, so guitars and drums are kept.
#
# Riff chords (bass chroma per bar from the downbeat, bar 2.8554 s):
#   G D E C | G B G B | E A D B | B E E(fermata) E
#
#   FAST100/112/126  no intro, harp removed, guitar part sped up (pitch kept) - see below
# Usage: python3 noharp_hellrock.py [HR1 HR2 HR3 HR4 FAST100 FAST112 FAST126] [--preview DIR]
import numpy as np, subprocess, os, sys, wave, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen, intro_hellrock as ih
from gen import SR, mf, string, amp, chain, G_hp, G_lp, G_pk, room_ir, rms, choir, organ, efilt

ROOT, ASSET = ih.ROOT, ih.ASSET
HEAVEN = 'TagOfChaos/Assets/10. Audio/BGM/BakeryPrepare.ogg'
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'review')
A = ih.ATTACK_SAMPLE
BAR = ih.BAR; BEAT = BAR / 4
CHORDS = ['G', 'D', 'E', 'C', 'G', 'B', 'G', 'B', 'E', 'A', 'D', 'B', 'B', 'E', 'E', 'E', 'E']
CAB = chain(G_hp(80, 2), G_pk(120, 3, 0.5), G_pk(500, -3, 0.9), G_pk(2200, 2.5, 0.7), G_lp(3900, 4), G_lp(7000, 4))

# ---------------- harp removal ----------------
W, HOP = 2048, 512
def _stft(x):
    n = (len(x) - W) // HOP + 1; idx = np.arange(n)[:, None] * HOP + np.arange(W)[None, :]
    return np.fft.rfft(x[idx] * np.hanning(W), axis=1)

def _istft(X, n):
    fr = np.fft.irfft(X, W, axis=1) * np.hanning(W); m = len(fr)
    idx = (np.arange(m)[:, None] * HOP + np.arange(W)[None, :]).ravel()
    y = np.zeros(n); w = np.zeros(n)
    np.add.at(y, idx, fr.ravel()); np.add.at(w, idx, np.tile(np.hanning(W) ** 2, m))
    return y / np.maximum(w, 1e-6)

def _box(a, K, axis):
    z = np.zeros_like(a.take([0], axis=axis))
    c = np.cumsum(np.concatenate([z, a], axis=axis), axis=axis)
    n = a.shape[axis]; i = np.arange(n)
    return c.take(np.clip(i + K + 1, 0, n), axis=axis) - c.take(np.clip(i - K, 0, n), axis=axis)

def remove_harp(mix, harp, K=40, F=4):
    harp = np.pad(harp, ((0, 0), (0, max(0, mix.shape[1] - harp.shape[1]))))[:, :mix.shape[1]]
    out = np.zeros_like(mix)
    for ch in range(2):
        Y, X = _stft(mix[ch]), _stft(harp[ch])
        H = _box(_box(Y * np.conj(X), K, 0), F, 1) / (_box(_box(np.abs(X) ** 2, K, 0), F, 1) + 1e-12)
        mag = np.abs(H); H = np.where(mag > 2.5, H * 2.5 / np.maximum(mag, 1e-9), H)
        out[ch] = mix[ch] - _istft(H * X, mix.shape[1])
    return out

# ---------------- added layers (positions in file samples; riff downbeat = ih.INTRO) ----------------
def bar_t(b): return ih.INTRO / SR + b * BAR

def put(buf, sig, at):
    at = int(round(at)); a = max(0, at); b = min(buf.shape[-1], at + sig.shape[-1])
    if b > a: buf[..., a:b] += sig[..., a - at:b - at]

def env_riff(n, fade_in=1.5, fade_out=4.0):
    """0 in the intro, up around the downbeat, down to 0 under the final fermata (loop-safe)"""
    t = np.arange(n) / SR; t0 = ih.INTRO / SR; T = n / SR
    return np.interp(t, [0, t0 - 1.0, t0 + fade_in, T - fade_out - 3.0, T - 1.0, T], [0, 0, 1, 1, 0, 0])

def layer_oven(n, r):
    t = np.arange(n) / SR; D = n / SR; q = lambda f: round(f * D) / D       # integer cycles per loop
    drone = sum(a * np.sin(2 * np.pi * q(mf(m) * (1 + 0.0007 * k)) * t + k)
                for k, (m, a) in enumerate(((28, 1.0), (40, 0.55), (47, 0.3), (40, 0.25))))
    drone *= 0.85 + 0.15 * np.sin(2 * np.pi * q(0.37) * t)
    X = np.fft.rfft(r.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    wind = np.fft.irfft(X * chain(G_hp(160, 2), G_lp(900, 2))(f), n) * (0.6 + 0.4 * np.sin(2 * np.pi * q(0.21) * t + 1))
    y = (drone / rms(drone) + 0.35 * wind / rms(wind)) * env_riff(n)
    return np.stack([y, np.roll(y, 300)]), -17

LEAD = [  # (bar, beat, dur beats, midi, style)
    (0, 0, 1.5, 71, 'v'), (0, 1.5, .5, 69, ''), (0, 2, 1, 67, ''), (0, 3, 1, 74, ''),
    (1, 0, 2, 78, 'v'), (1, 2, 1, 76, ''), (1, 3, 1, 74, ''),
    (2, 0, 3, 71, 'v'), (2, 3, .5, 74, ''), (2, 3.5, .5, 76, ''),
    (3, 0, 2, 79, 'v'), (3, 2, 1, 76, ''), (3, 3, 1, 72, ''),
    (4, 0, 1, 74, ''), (4, 1, 1, 71, ''), (4, 2, 2, 79, 'b'),
    (5, 0, 2, 78, 'v'), (5, 2, 1, 75, ''), (5, 3, 1, 71, ''),
    (6, 0, .5, 71, ''), (6, .5, .5, 74, ''), (6, 1, .5, 79, ''), (6, 1.5, .5, 83, ''), (6, 2, 2, 81, 'v'),
    (7, 0, 2, 78, ''), (7, 2, 2, 75, 'v'),
    (8, 0, 2, 76, 'v'), (8, 2, 1, 79, ''), (8, 3, 1, 83, ''),
    (9, 0, 2, 84, 'v'), (9, 2, 1, 81, ''), (9, 3, 1, 76, ''),
    (10, 0, 2, 78, ''), (10, 2, 1, 81, ''), (10, 3, 1, 86, ''),
    (11, 0, 4, 87, 'w'),
    (12, 0, 1, 83, ''), (12, 1, 1, 81, ''), (12, 2, 1, 78, ''), (12, 3, 1, 75, ''),
    (13, 0, 4.5, 76, 'w')]

def layer_lead(n, r):
    g = np.zeros(n)
    for b, bt, d, m, k in LEAD:
        if k == 'v': bend = gen.vib(0.25, 5.5, 0.2, 0.3)
        elif k == 'w': bend = gen.vib(0.4, 5.0, 0.3, 0.5)
        elif k == 'b': bend = lambda t: -2 + 2 * min(1, t / 0.15) + gen.vib(0.25, 5.5, 0.3, 0.3)(t)
        else: bend = None
        put(g, string(r, mf(m), d * BEAT, t60=5, bright=0.85, pick=0.12, rel=0.06, bend=bend, low=0.85), (bar_t(b) + bt * BEAT) * SR)
    ld = amp(g, 11, 0.25, 300, 3.5, CAB)
    ld = ld + 0.3 * gen.delay(ld, 1.5 * BEAT, 0.3)
    hall = [room_ir(np.random.default_rng(141 + i), 2.2) for i in range(2)]
    y = gen.pan(ld, 0.1) + np.stack([gen.send(ld, hall[i], 0.45) for i in range(2)])
    return y * env_riff(n, 0.05, 3.0), -9

PAD = {'G': [43, 50, 55, 59, 62], 'D': [38, 45, 50, 54, 57], 'E': [40, 47, 52, 59, 64], 'C': [36, 43, 48, 52, 55],
       'B': [35, 42, 47, 51, 54], 'A': [33, 40, 45, 48, 52]}

def layer_choir(n, r):
    ch = np.zeros(n); og = np.zeros(n)
    for b, c in enumerate(CHORDS):
        d = BAR + 0.2
        put(ch, choir(r, [m + 12 for m in PAD[c][1:]], d, 'a' if b % 2 == 0 else 'o', att=0.35, rel=0.8), (bar_t(b) - 0.1) * SR)
        put(og, organ(r, PAD[c][:4], BAR, 0.4), bar_t(b) * SR)
    og = efilt(og, chain(G_hp(40, 2), G_lp(4000, 2)))
    cath = [room_ir(np.random.default_rng(151 + i), 4.0, 4.5, 150, 5000, 0.04) for i in range(2)]
    mix = ch / rms(ch) + 0.6 * og / rms(og)
    y = np.stack([mix, mix * 0.95]) + np.stack([gen.send(mix, cath[i], 0.9) for i in range(2)])
    return y * env_riff(n, 0.3, 4.0), -11

LAYERS = {'HR1': ('HellRock_HR1_Raw', None), 'HR2': ('HellRock_HR2_Oven', layer_oven),
          'HR3': ('HellRock_HR3_Lead', layer_lead), 'HR4': ('HellRock_HR4_Choir', layer_choir)}

# ---------------- master ----------------
def finish(y, target_db=-14.0, peak_db=-1.3):
    thr = 10 ** (peak_db / 20); tgt = 10 ** (target_db / 20); g = tgt / rms(y)
    for _ in range(8):
        z, _ = gen.limiter(y * g, thr); g *= tgt / rms(z)
    z, gs = gen.limiter(y * g, thr)
    return np.clip(z, -thr, thr), 20 * np.log10(g), 20 * np.log10(gs.min())

def git_bytes(path, commit=None):
    if commit: return subprocess.run(['git', '-C', ROOT, 'show', '%s:%s' % (commit, path)], capture_output=True, check=True).stdout
    return open(os.path.join(ROOT, path), 'rb').read()

def write(name, y, preview):
    os.makedirs(OUT, exist_ok=True)
    d = np.clip(np.round(y.T * 32767), -32768, 32767).astype('<i2')
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, 'x.wav')
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav, '-c:a', 'libvorbis', '-q:a', '7', os.path.join(OUT, name + '.ogg')], check=True)
        if preview:
            os.makedirs(preview, exist_ok=True)
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav, '-c:a', 'libmp3lame', '-b:a', '192k', os.path.join(preview, name + '.mp3')], check=True)

# ---------------- faster riff without intro (FAST100 / FAST112 / FAST126) ----------------
# Harp is removed at the original speed first, then the guitar part (from 10 ms before the
# 9.700 s downbeat) is time-stretched with pitch kept. ffmpeg atempo (WSOLA) was chosen over
# rubberband (crisp/percussive and mixed): steepest-200 high-band attack rises 20.3/19.8/18.6 dB
# for atempo vs 13.9/13.1/12.6 dB for rubberband (original 21.1 dB), no doubled onsets, eighth
# jitter 12.4/7.7 ms vs 18.4/18.9 ms, and sustain roughness on the fermata 1.95-2.01 dB vs
# 2.04-2.11 dB (original 1.97 dB).
RIFF_BPM = 60 / (2 * ih.EIGHTH)               # 84.05
FAST = {'FAST100': ('HellRock_Fast100', 100), 'FAST112': ('HellRock_Fast112', 112), 'FAST126': ('HellRock_Fast126', 126)}

def atempo(x, ratio):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-af', 'atempo=%.6f' % ratio,
                        '-f', 'f32le', '-'], input=x.T.astype('<f4').tobytes(), capture_output=True, check=True)
    return np.frombuffer(r.stdout, '<f4').reshape(-1, 2).T.astype(np.float64)

def fast_riff(clean, bpm):
    y = atempo(clean[:, A - int(0.010 * SR):], bpm / RIFF_BPM)
    f = int(0.005 * SR); y[:, :f] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(f) / f)   # click-free start before the attack
    loud = np.nonzero(np.abs(y).max(0) > 10 ** (-60 / 20))[0][-1]
    return y[:, :loud + int(0.03 * SR)]                                              # trailing silence <= 30 ms

def main():
    args = sys.argv[1:]; preview = None
    if '--preview' in args: i = args.index('--preview'); preview = args[i + 1]; args = args[:i] + args[i + 2:]
    keys = args or list(LAYERS) + list(FAST)
    orig = ih.decode(git_bytes(ASSET, ih.SOURCE_COMMIT))
    heaven = ih.decode(git_bytes(HEAVEN))
    clean = remove_harp(orig, heaven)
    base = ih.build(orig, clean[:, A:])[0] if any(k in LAYERS for k in keys) else None
    for key in keys:
        if key in FAST:
            name, bpm = FAST[key]
            z, gain_db, gr = finish(fast_riff(clean, bpm))
            write(name, z, preview)
            print('%s  %.3f s  %d BPM  gain %+.1f dB  limiter max GR %.1f dB' % (name, z.shape[1] / SR, bpm, gain_db, gr))
            continue
        name, fn = LAYERS[key]
        y = base.copy()
        if fn:
            r = np.random.default_rng({'HR2': 2, 'HR3': 3, 'HR4': 4}[key] + 600)
            lay, db = fn(y.shape[1], r)
            riff_rms = rms(base[:, ih.INTRO:ih.INTRO + int(30 * SR)])
            act = lay[:, ih.INTRO + int(2 * SR):ih.INTRO + int(30 * SR)]
            y = y + lay * riff_rms * 10 ** (db / 20) / rms(act)
        z, gain_db, gr = finish(y)
        write(name, z, preview)
        print('%s  %.3f s  gain %+.1f dB  limiter max GR %.1f dB' % (name, z.shape[1] / SR, gain_db, gr))

if __name__ == '__main__':
    main()
