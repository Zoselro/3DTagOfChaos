# HOB hell BGM candidates: four electric-guitar pieces in E minor, all new material
# (no melody or progression from BakeryPrepare / BakeryHellRock). numpy only, fixed seeds.
#   A Doom  70 BPM  drop-B power chords, feedback swells, half-time drums
#   B Surf 110 BPM  tremolo-picked Phrygian/chromatic lead, spring reverb, twang baritone
#   C Thrash 160 BPM palm-muted gallop riff, double kick, skank beat, shred lead
#   D Wah   96 BPM  minor 12-bar blues, wah funk rhythm guitar, slide lead, swung 16ths
# Seamless loop: every note is placed on a circular timeline (tails past the end fold onto
# the start), and every filter / reverb / delay / limiter after that is circular.
# Usage: python3 gen.py [A B C D]   -> review/HellGuitar_<X>_<Name>.ogg (needs ffmpeg)
import numpy as np, wave, subprocess, os, sys

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'review')

def mf(m): return 440.0 * 2 ** ((m - 69) / 12)

# ---------------- filters (zero-phase, frequency-domain) ----------------
def _f(f): return np.maximum(f, 1e-3)
def G_hp(fc, o=2): return lambda f: 1 / np.sqrt(1 + (fc / _f(f)) ** (2 * o))
def G_lp(fc, o=2): return lambda f: 1 / np.sqrt(1 + (_f(f) / fc) ** (2 * o))
def G_pk(fc, db, w=1.0): return lambda f: 1 + (10 ** (db / 20) - 1) * np.exp(-0.5 * (np.log2(_f(f) / fc) / w) ** 2)
def G_bp(fc, q): return lambda f: 1 / np.sqrt(1 + q * q * (_f(f) / fc - fc / _f(f)) ** 2)
def chain(*gs): return lambda f: np.prod([g(f) for g in gs], axis=0)

def cfilt(x, g):
    """circular filter over the whole loop"""
    return np.fft.irfft(np.fft.rfft(x) * g(np.fft.rfftfreq(len(x), 1 / SR)), len(x))

def efilt(x, g):
    """event filter (zero padded, linear)"""
    n = len(x); m = 1 << int(np.ceil(np.log2(n + 4096)))
    return np.fft.irfft(np.fft.rfft(x, m) * g(np.fft.rfftfreq(m, 1 / SR)), m)[:n]

def cconv(x, ir):
    h = np.zeros(len(x)); h[:len(ir)] = ir
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(h), len(x))

def rms(x): return np.sqrt(np.mean(x ** 2)) + 1e-12
def rms_active(x):
    a = np.abs(x); m = a > 0.02 * a.max()
    return np.sqrt(np.mean(x[m] ** 2)) + 1e-12

# ---------------- timeline ----------------
class Timeline:
    def __init__(self, bpm, bars, seed):
        self.bpm, self.bars, self.spb = bpm, bars, 60.0 / bpm
        self.N = int(round(bars * 4 * self.spb * SR))
        self.r = np.random.default_rng(seed)
        self.tracks = {}
        self.t = np.arange(self.N) / SR

    def beat_t(self, beats): return beats * self.spb
    def track(self, name):
        if name not in self.tracks: self.tracks[name] = np.zeros(self.N)
        return self.tracks[name]

    def add(self, name, sig, beat, jitter=0.0, gain=1.0):
        buf = self.track(name)
        p = int(round(beat * self.spb * SR))
        if jitter: p += int(self.r.normal(0, jitter) * SR)
        p %= self.N; i = 0; n = len(sig)
        while i < n:                                   # circular fold
            s = (p + i) % self.N; k = min(n - i, self.N - s)
            buf[s:s + k] += gain * sig[i:i + k]; i += k

    def lfo_cycles(self, per_beat):
        """integer cycles over the loop so the LFO is periodic"""
        return round(per_beat * self.bars * 4)

# ---------------- plucked string (Karplus-Strong, block-vectorised) ----------------
def string(r, f0, dur, t60=2.0, bright=0.7, pick=0.15, vel=1.0, rel=0.02, bend=None, low=1.0):
    """bend: fn(t sec) -> semitones. low: lowest pitch ratio the bend reaches (for buffer pad)."""
    n = int((dur + rel) * SR)
    pad = int(SR / (f0 * min(low, 1.0))) + 4
    y = np.zeros(pad + n); x = np.zeros(n)
    L0 = max(2, int(SR / f0))
    exc = r.uniform(-1, 1, L0)
    k = max(1, int((1 - bright) * L0 * 0.3))
    if k > 1: exc = np.convolve(exc, np.ones(k) / k, 'same')
    d = max(1, int(pick * L0)); exc = exc - np.concatenate([np.zeros(d), exc[:-d]])
    exc -= exc.mean(); exc *= vel / (np.abs(exc).max() + 1e-9)
    x[:min(L0, n)] = exc[:min(L0, n)]
    s, end = pad, pad + n
    while s < end:
        ff = f0 * 2 ** (bend((s - pad) / SR) / 12) if bend else f0
        P = SR / ff - 0.5; L = max(2, int(P)); fr = P - L
        g = 0.001 ** (1 / (ff * t60))
        e = min(s + L, end)
        a = y[s - L:e - L]; b = y[s - L - 1:e - L - 1]; c = y[s - L - 2:e - L - 2]
        y[s:e] = x[s - pad:e - pad] + g * 0.5 * ((1 - fr) * (a + b) + fr * (b + c))
        s = e
    out = y[pad:]
    nd = int(dur * SR); nr = n - nd
    if nr > 0: out[nd:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(nr) / nr)
    return out

def strum(r, notes, dur, gap=0.007, up=False, detune=3.0, **kw):
    order = notes[::-1] if up else notes
    vel = kw.pop('vel', 1.0); parts = []
    for i, m in enumerate(order):
        off = int(i * gap * SR * r.uniform(0.7, 1.3))
        s = string(r, mf(m) * 2 ** (r.normal(0, detune) / 1200), max(0.02, dur - off / SR),
                   vel=vel * r.uniform(0.85, 1.0), **kw)
        parts.append((off, s))
    n = max(o + len(s) for o, s in parts); y = np.zeros(n)
    for o, s in parts: y[o:o + len(s)] += s
    return y

def power(root): return [root, root + 7, root + 12]

def vib(depth=0.15, rate=5.5, delay=0.15, ramp=0.3):
    return lambda t: depth * np.sin(2 * np.pi * rate * t) * min(1.0, max(0.0, (t - delay) / ramp))

# ---------------- guitar amp / cab ----------------
CAB_METAL = chain(G_hp(85, 2), G_pk(120, 3, 0.5), G_pk(480, -4.5, 0.9), G_pk(2700, 3.5, 0.7), G_lp(4800, 4), G_lp(9000, 4))
CAB_DOOM = chain(G_hp(60, 2), G_pk(100, 4, 0.6), G_pk(600, -3, 1.0), G_pk(1800, 2, 0.8), G_lp(4200, 4), G_lp(8000, 4))
CAB_CRUNCH = chain(G_hp(80, 2), G_pk(1100, 3, 1.1), G_lp(5200, 4), G_lp(10000, 3))
CAB_SURF = chain(G_hp(90, 2), G_pk(250, -2, 1.0), G_pk(3200, 3, 1.0), G_lp(6800, 3))

def amp(x, drive, bias=0.25, tight=100, stage2=0.0, cab=CAB_METAL):
    x = cfilt(x, G_hp(tight, 1))
    x = x / rms_active(x)
    y = np.tanh(drive * x + bias) - np.tanh(bias)               # asymmetric clip -> even harmonics
    if stage2 > 0:
        y = cfilt(y, chain(G_hp(150, 1), G_pk(900, 4, 1.0)))
        y = np.tanh(stage2 * y / rms_active(y))
    return cfilt(y, cab)

def wah(x, pos, fmin=380, fmax=2200, q=3.2, win=1024, hop=256):
    """circular STFT wah; pos(t sec array) in 0..1 (heel..toe)"""
    N = len(x); nf = int(np.ceil(N / hop))
    w = np.sqrt(np.hanning(win + 1)[:win])
    idx = (np.arange(nf)[:, None] * hop + np.arange(win)[None, :]) % N
    fr = np.fft.rfftfreq(win, 1 / SR)
    centers = fmin * (fmax / fmin) ** pos((np.arange(nf) * hop + win / 2) / SR)
    X = np.fft.rfft(x[idx] * w, axis=1)
    H = 0.08 + 1.6 * G_bp(1, q)(fr[None, :] / centers[:, None])
    Y = np.fft.irfft(X * H, win, axis=1) * w
    y = np.zeros(N); norm = np.zeros(N)
    np.add.at(y, idx.ravel(), Y.ravel()); np.add.at(norm, idx.ravel(), np.tile(w * w, nf))
    return y / np.maximum(norm, 1e-6)

# ---------------- space ----------------
def room_ir(r, t60, length=None, lo=150, hi=7000, pre=0.012):
    length = length or t60 * 1.2; n = int(length * SR); tt = np.arange(n) / SR
    a = efilt(r.standard_normal(n), chain(G_hp(lo, 1), G_lp(hi, 2))) * np.exp(-6.91 * tt / (0.55 * t60))
    b = efilt(r.standard_normal(n), chain(G_hp(lo, 1), G_lp(hi / 4, 2))) * np.exp(-6.91 * tt / t60)
    ir = a + 0.9 * b; p = int(pre * SR); ir[:p] = 0
    ir[p:p + 220] *= np.linspace(0, 1, 220)
    return ir / np.sqrt(np.sum(ir ** 2))

def spring_ir(r, t60=2.6, length=3.0, period=0.031):
    n = int(length * SR); tt = np.arange(n) / SR
    tail = efilt(r.standard_normal(n), chain(G_hp(280, 2), G_lp(4200, 3))) * np.exp(-6.91 * tt / t60)
    cd = int(0.028 * SR); ct = np.arange(cd) / SR
    cf = 3800 * (220 / 3800) ** (ct / ct[-1])                   # dispersive "drip" chirp
    ch = np.sin(2 * np.pi * np.cumsum(cf) / SR) * np.hanning(cd)
    train = np.zeros(n); k = 0
    while True:
        p = int((0.018 + k * period) * SR + r.normal(0, 0.0007) * SR)
        if p + cd >= n: break
        train[p:p + cd] += ch * 0.78 ** k * r.uniform(0.8, 1.0); k += 1
    ir = 0.7 * tail / np.sqrt(np.sum(tail ** 2)) + 0.7 * train / np.sqrt(np.sum(train ** 2))
    return ir / np.sqrt(np.sum(ir ** 2))

def send(x, ir, level):
    return level * cconv(x, ir) * rms(x) / rms(cconv(x, ir))

def delay(x, d_sec, fb=0.35, taps=6, lp=3000):
    s = cfilt(x, G_lp(lp, 1)); y = np.zeros_like(x); D = int(d_sec * SR)
    for k in range(1, taps + 1): y += fb ** (k - 1) * np.roll(s, k * D)
    return y

# ---------------- drums ----------------
def _metal(n, base=1.0):
    tt = np.arange(n) / SR
    return sum(np.sign(np.sin(2 * np.pi * f * base * tt + i)) for i, f in enumerate((263, 400, 421, 474, 587, 845)))

def kick(r, hi=150, lo=48, drop=0.035, dec=0.32, click=0.6):
    n = int(dec * 3 * SR); tt = np.arange(n) / SR
    fr = lo + (hi - lo) * np.exp(-tt / drop)
    body = np.sin(2 * np.pi * np.cumsum(fr) / SR) * np.exp(-tt / dec)
    cl = efilt(r.standard_normal(n) * np.exp(-tt / 0.0025), G_hp(1800, 2))
    return np.tanh(1.6 * (body + click * 0.5 * cl))

def snare(r, tone=190, dec=0.17, snap=1.0):
    n = int(dec * 4 * SR); tt = np.arange(n) / SR
    body = np.sin(2 * np.pi * tone * tt) * np.exp(-tt / 0.055) + 0.5 * np.sin(2 * np.pi * tone * 1.62 * tt) * np.exp(-tt / 0.035)
    nz = efilt(r.standard_normal(n), chain(G_hp(1400, 2), G_lp(9500, 2))) * np.exp(-tt / dec)
    nz /= np.abs(nz).max()
    return np.tanh(1.3 * (0.7 * body + snap * 0.9 * nz))

def hat(r, dec=0.04):
    n = int(max(dec * 6, 0.05) * SR); tt = np.arange(n) / SR
    y = efilt(0.5 * _metal(n, r.uniform(0.98, 1.02)) + 1.5 * r.standard_normal(n), chain(G_hp(7000, 3), G_lp(15000, 2)))
    y *= np.exp(-tt / dec); return y / np.abs(y).max()

def cymbal(r, dec=1.6, hp=3200, base=1.3):
    n = int(dec * 3.5 * SR); tt = np.arange(n) / SR
    y = efilt(0.6 * _metal(n, base * r.uniform(0.97, 1.03)) + 1.2 * r.standard_normal(n), chain(G_hp(hp, 2), G_lp(13000, 2)))
    y *= np.exp(-tt / dec) * np.minimum(1, tt / 0.002); return y / np.abs(y).max()

def ride(r, dec=0.9):
    n = int(dec * 3 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for f, a in ((3150, 1.0), (4420, 0.7), (5230, 0.5), (6790, 0.4), (8100, 0.3)):
        y += a * np.sin(2 * np.pi * f * r.uniform(0.99, 1.01) * tt + r.uniform(0, 6.28))
    y = y * np.exp(-tt / dec) + 0.5 * efilt(r.standard_normal(n), G_hp(5000, 2)) * np.exp(-tt / (dec * 0.4))
    y *= np.minimum(1, tt / 0.001); return y / np.abs(y).max()

def tom(r, f, dec=0.35):
    return 0.9 * kick(r, hi=f * 1.5, lo=f, drop=0.05, dec=dec, click=0.25)

class Kit:
    """small pool of random variants per drum so repeated hits are not identical"""
    def __init__(self, r, **over):
        cfg = dict(kick={}, snare={}, hat={}, ohat={'dec': 0.22}, crash={}, ride={},
                   toms=(200, 150, 110, 82))
        cfg.update(over)
        mk = lambda fn, kw: [fn(r, **kw) for _ in range(4)]
        self.r = r
        self.s = {'kick': mk(kick, cfg['kick']), 'snare': mk(snare, cfg['snare']), 'hat': mk(hat, cfg['hat']),
                  'ohat': mk(hat, cfg['ohat']), 'crash': mk(cymbal, cfg['crash']), 'ride': mk(ride, cfg['ride']),
                  'ghost': mk(snare, dict(cfg['snare'], dec=0.08))}
        for i, f in enumerate(cfg['toms']): self.s['tom%d' % i] = mk(tom, {'f': f})
        self.s['china'] = mk(cymbal, {'dec': 0.7, 'hp': 1800, 'base': 0.8})

    def hit(self, T, name, beat, vel=1.0, track=None, jitter=0.003):
        v = self.s[name][self.r.integers(0, 4)]
        T.add(track or 'dr_' + name.rstrip('0123456789'), v, beat, jitter, vel * self.r.uniform(0.9, 1.0))

# ---------------- mix / master ----------------
def pan(x, p):
    a = (p + 1) * np.pi / 4
    return np.stack([np.cos(a) * x, np.sin(a) * x])

def limiter(x2, thr, rel=0.08, B=64):
    N = x2.shape[1]; nb = int(np.ceil(N / B))
    pk = np.abs(x2).max(0); pk = np.concatenate([pk, pk[:nb * B - N]])
    g = np.minimum(1.0, thr / np.maximum(pk.reshape(nb, B).max(1), 1e-9))
    gm = g.copy()
    for s in range(-3, 4): gm = np.minimum(gm, np.roll(g, s))
    a = 1 - np.exp(-B / (SR * rel)); gr = gm.copy(); st = gm[-1]
    for _ in range(2):                                          # twice round the loop: circular state
        for i in range(nb):
            st = min(gm[i], st + (1 - st) * a); gr[i] = st
    gs = np.repeat(gr, B)[:N]
    W = 2 * B + 1; c = np.concatenate([gs[-B:], gs, gs[:B]]); cs = np.cumsum(np.concatenate([[0], c]))
    gs = (cs[W:] - cs[:-W]) / W
    return x2 * gs[:N], gs

def master(mix, target_db=-14.0, peak_db=-2.0):
    mix = np.stack([cfilt(c, chain(G_hp(28, 2), G_pk(9500, -2.5, 1.0))) for c in mix])
    thr = 10 ** (peak_db / 20); tgt = 10 ** (target_db / 20)
    gain = tgt / rms(mix)
    for _ in range(8):
        y, gs = limiter(mix * gain, thr)
        gain *= tgt / rms(y)
    y, gs = limiter(mix * gain, thr)
    y = np.clip(y, -thr, thr)
    return y, 20 * np.log10(gs.min())

def write_ogg(name, y):
    os.makedirs(OUT, exist_ok=True)
    wav = os.path.join(OUT, name + '.wav'); ogg = os.path.join(OUT, name + '.ogg')
    d = np.clip(np.round(y.T * 32767), -32768, 32767).astype('<i2')
    with wave.open(wav, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav, '-c:a', 'libvorbis', '-q:a', '6', ogg], check=True)
    os.remove(wav)
    return ogg

def mixdown(T, parts):
    """parts: list of (stereo array (2,N), level dB)"""
    out = np.zeros((2, T.N))
    for x, db in parts: out += 10 ** (db / 20) * x / rms(x)
    return out

def guitar_pair(T, names, play):
    """double-tracked rhythm guitar: play(T, track_name) is called once per side"""
    for nm in names: play(T, nm)

# =====================================================================================
# A  DOOM  (70 BPM, 16 bars, drop-B)
# =====================================================================================
def song_A():
    T = Timeline(70, 16, 101); r = T.r
    RA = [(0, 2, 40), (2, 1, 43), (3, 1, 46)]                 # E  G  A#
    RB = [(0, 3, 45), (3, .5, 43), (3.5, .5, 42)]             # A  G  F#
    END = [(0, 2, 36), (2, 1, 38), (3, 1, 35)]                # C  D  B (to E)
    bars = [RA, RB, RA, [(0, 2, 36), (2, 2, 38)],
            RA, RB, RA, END,
            [(0, 4, 43)], [(0, 2, 42), (2, 2, 41)], [(0, 3, 40), (3, .5, 38), (3.5, .5, 39)], [(0, 2, 36), (2, 2, 35)],
            RA, RB, RA, END]
    events = [(b * 4 + bt, d, m) for b, ev in enumerate(bars) for bt, d, m in ev]
    for side in ('gL', 'gR'):
        for st, d, m in events:
            dur = d * T.spb
            sig = strum(r, power(m), dur, gap=0.012, t60=7.0, bright=0.8, rel=0.08,
                        bend=vib(0.12, 4.8, 0.5, 0.6) if d >= 2 else None, vel=1.0)
            T.add(side, sig, st, 0.006)
            if d >= 3:                                            # feedback swell rising into the hold
                n = int(dur * SR); tt = np.arange(n) / SR; fb = mf(m + 24) * (1.0005 if side == 'gL' else 0.9995)
                env = np.clip((tt - 1.0 * T.spb) / (1.2 * T.spb), 0, 1) ** 2 * np.minimum(1, (dur - tt) / 0.08)
                T.add(side, 0.35 * env * np.sin(2 * np.pi * fb * tt + 0.3 * np.sin(2 * np.pi * 5 * tt)), st)
    lead = [(16, 3, 71, None), (19, 1, 71, 'up1'), (20, 2, 69, None), (22, 2, 67, None),
            (24, 2, 66, None), (26, 1, 67, None), (27, 1, 70, None), (28, 4, 71, 'wide'),
            (48, 4, 76, 'wide'), (52, 2, 74, None), (54, 2, 72, None), (56, 3, 71, None), (59, 1, 70, None),
            (60, 2, 71, 'wide')]
    for st, d, m, k in lead:
        if k == 'up1': bend = lambda t: min(1.0, t / 0.25) * 1.0 + vib(0.1, 5.5, 0.3, 0.2)(t)
        elif k == 'wide': bend = vib(0.35, 5.0, 0.35, 0.5)
        else: bend = vib(0.18, 5.5, 0.25, 0.3)
        T.add('lead', string(r, mf(m), d * T.spb, t60=6, bright=0.85, pick=0.12, rel=0.1, bend=bend), st, 0.004)
    # bass
    for st, d, m in events:
        bm = m - 12 if m - 12 >= 28 else m
        T.add('bass', string(r, mf(bm), d * T.spb, t60=4, bright=0.35, pick=0.25, rel=0.06), st, 0.004)
    # drums
    K = Kit(r, kick={'hi': 120, 'lo': 42, 'dec': 0.45}, snare={'tone': 165, 'dec': 0.25},
            crash={'dec': 2.4}, toms=(150, 110, 85, 62))
    for b in range(16):
        B = b * 4
        K.hit(T, 'kick', B); K.hit(T, 'kick', B + 2.5, 0.85)
        if b % 2: K.hit(T, 'kick', B + 3.5, 0.7)
        if b in (0, 4, 8, 12): K.hit(T, 'crash', B)
        if 8 <= b < 12:
            K.hit(T, 'snare', B + 1); K.hit(T, 'snare', B + 3)
            for q in range(4): K.hit(T, 'ride', B + q, 0.7)
        else:
            if b not in (7, 15): K.hit(T, 'snare', B + 2)
            for e in range(8): K.hit(T, 'ohat' if e == 7 else 'hat', B + e * 0.5, 0.55 if e % 2 else 0.8)
    for b in (7, 15):                                            # tom fills into the next phrase / the loop start
        B = b * 4; K.hit(T, 'snare', B + 2)
        for i, tm in enumerate(['tom0', 'tom0', 'tom1', 'tom1', 'tom2', 'tom2', 'tom3', 'tom3']):
            K.hit(T, tm, B + 2 + i * 0.25, 0.7 + 0.04 * i, track='dr_tom')
    # process
    gL = amp(T.tracks['gL'], 9, 0.3, 90, 3.0, CAB_DOOM); gR = amp(T.tracks['gR'], 9, 0.3, 90, 3.0, CAB_DOOM)
    ld = amp(T.tracks['lead'], 12, 0.25, 250, 3.5, CAB_METAL)
    bass = cfilt(np.tanh(2.0 * T.tracks['bass'] / rms_active(T.tracks['bass'])), chain(G_hp(32, 2), G_lp(1800, 2)))
    hall = [room_ir(np.random.default_rng(11 + i), 3.2, 4.0, 200, 5000, 0.03) for i in range(2)]
    room = [room_ir(np.random.default_rng(21 + i), 1.4, 2.0, 150, 7000, 0.015) for i in range(2)]
    drums = np.zeros((2, T.N))
    for nm, p, db in (('dr_kick', 0, 0), ('dr_snare', 0.05, -1.5), ('dr_hat', 0.35, -13), ('dr_ohat', 0.35, -14),
                      ('dr_crash', -0.4, -12), ('dr_ride', 0.4, -12), ('dr_tom', -0.15, -4)):
        if nm in T.tracks: drums += 10 ** (db / 20) * pan(T.tracks[nm] / rms(T.tracks[nm]), p)
    drums += np.stack([send(drums.sum(0), room[i], 0.35) for i in range(2)])
    ldw = ld + 0.4 * delay(ld, 1.5 * T.spb, 0.3)
    parts = [(pan(gL, -0.85), -2.5), (pan(gR, 0.85), -2.5),
             (np.stack([send(gL + gR, hall[i], 1) for i in range(2)]), -14),
             (pan(ldw, 0.1) + np.stack([send(ldw, hall[i], 0.6) for i in range(2)]), -6.5),
             (pan(bass, 0), -3), (drums, -2.5)]
    return T, mixdown(T, parts)

# =====================================================================================
# B  SURF HORROR  (110 BPM, 24 bars)
# =====================================================================================
CH = {'Em': [52, 55, 59, 64], 'Am': [57, 60, 64, 69], 'C': [48, 55, 60, 64], 'F': [53, 57, 60, 65],
      'E': [52, 56, 59, 64], 'B7': [47, 51, 57, 59]}
ROOT = {'Em': 40, 'Am': 45, 'C': 36, 'F': 41, 'E': 40, 'B7': 35}

def song_B():
    T = Timeline(110, 24, 202); r = T.r
    trem = {0: [(0, 2, 64), (2, 1, 65), (3, 1, 67)], 1: [(0, 2, 69), (2, 1, 67), (3, 1, 65)],
            2: [(0, 3, 64), (3, 1, 63)], 3: [(0, 2, 64)],
            4: [(0, 2, 71), (2, 1, 72), (3, 1, 71)], 5: [(0, 2, 69), (2, 1, 71), (3, 1, 72)],
            6: [(0, 1, 71), (1, 1, 69), (2, 1, 67), (3, 1, 65)], 7: [(0, 2, 64)],
            8: [(0, 2, 76), (2, 2, 75)], 9: [(0, 2, 74), (2, 2, 73)], 10: [(0, 2, 72), (2, 2, 71)],
            11: [(0, 2, 70), (2, 2, 69)], 12: [(0, 4, 68)], 13: [(0, 2, 67), (2, 2, 66)], 14: [(0, 4, 65)],
            15: [(0, 2, 64)], 22: [(0, 2, 64), (2, 2, 67)], 23: [(0, 2, 66), (2, 2, 65)]}
    twang = {3: [(2.5, .5, 40), (3, .5, 41), (3.5, .5, 40)], 7: [(2, .5, 40), (2.5, .5, 43), (3, .5, 46), (3.5, .5, 45)],
             15: [(2, .5, 52), (2.5, .5, 51), (3, .5, 50), (3.5, .5, 47)],
             16: [(0, 1, 52), (1, .5, 52), (1.5, .5, 55), (2, 1, 57), (3, 1, 58)], 17: [(0, 2, 59), (2, 1, 57), (3, 1, 55)],
             18: [(0, 1, 52), (1, .5, 53), (1.5, .5, 52), (2, 2, 51)], 19: [(0, 3, 52), (3, 1, 47)],
             20: [(0, 1, 60), (1, 1, 59), (2, 1, 58), (3, 1, 57)], 21: [(0, 1, 55), (1, 1, 54), (2, 1, 53), (3, 1, 52)]}
    chords = ['Em', 'Am', 'Em', 'Em', 'C', 'Am', 'F', 'Em',
              'Em', 'Em', 'Am', 'Am', 'E', 'Em', 'F', 'Em',
              'Em', 'Em', 'Em', 'B7', 'C', 'Em', 'Em', 'F']
    sub = 0.125                                                   # 32nd-note tremolo picking
    for b, ev in trem.items():
        for bt, d, m in ev:
            for k in range(int(round(d / sub))):
                st = b * 4 + bt + k * sub; acc = 1.0 if k % 8 == 0 else (0.8 if k % 2 == 0 else 0.68)
                sig = string(r, mf(m) * 2 ** (r.normal(0, 2) / 1200), sub * T.spb + 0.012, t60=1.6,
                             bright=0.9 if k % 2 == 0 else 0.78, pick=0.11, vel=acc, rel=0.006)
                T.add('lead', sig, st, 0.002)
                if 8 <= b <= 15:                                 # octave-down double in the chromatic descent
                    T.add('lead8', string(r, mf(m - 12), sub * T.spb + 0.012, t60=1.6, bright=0.75, pick=0.13,
                                          vel=acc, rel=0.006), st, 0.002)
    for b, ev in twang.items():
        for bt, d, m in ev:
            T.add('twang', string(r, mf(m), d * T.spb, t60=3.5, bright=0.85, pick=0.1, rel=0.05,
                                  bend=vib(0.22, 6.0, 0.15, 0.2)), b * 4 + bt, 0.004)
    for b, c in enumerate(chords):
        B = b * 4
        T.add('rhy', strum(r, CH[c], T.spb * 0.95, gap=0.009, t60=2.5, bright=0.75), B, 0.004)
        for bt in (1.5, 2.5, 3.5):
            T.add('rhy', strum(r, CH[c][1:], T.spb * 0.3, gap=0.005, up=bt == 2.5, t60=2.0, bright=0.8, vel=0.8), B + bt, 0.004)
        rt = ROOT[c]
        for q, off in enumerate((0, 7, 12, 7)):
            T.add('bass', string(r, mf(rt + off), T.spb * 0.9, t60=1.5, bright=0.4, pick=0.2, rel=0.03), B + q, 0.003)
    K = Kit(r, kick={'hi': 140, 'lo': 55, 'dec': 0.22}, snare={'tone': 210, 'dec': 0.14, 'snap': 1.2},
            ride={'dec': 0.7}, toms=(220, 165, 120, 95))
    for b in range(24):
        B = b * 4
        if b in (0, 8, 16, 22): K.hit(T, 'crash', B, 0.8)
        K.hit(T, 'kick', B); K.hit(T, 'kick', B + 2, 0.9)
        if b % 2: K.hit(T, 'kick', B + 2.5, 0.6)
        if 16 <= b < 22:                                           # tom groove (Wipe-Out style) under the twang
            for s in range(16):
                K.hit(T, 'tom3' if s % 4 == 0 else ('tom2' if s % 2 == 0 else 'tom1'), B + s * 0.25,
                      1.0 if s % 4 == 0 else 0.55, track='dr_tom')
            K.hit(T, 'snare', B + 1, 0.8); K.hit(T, 'snare', B + 3, 0.8)
        else:
            K.hit(T, 'snare', B + 1); K.hit(T, 'snare', B + 3)
            for e in range(8): K.hit(T, 'ride', B + e * 0.5, 0.75 if e % 2 == 0 else 0.5)
        if b in (7, 15, 23):
            for s in range(4): K.hit(T, 'snare', B + 3 + s * 0.25, 0.55 + 0.12 * s)
    sp = [spring_ir(np.random.default_rng(31 + i)) for i in range(2)]
    room = [room_ir(np.random.default_rng(41 + i), 0.8) for i in range(2)]
    lead = amp(T.tracks['lead'], 2.2, 0.2, 150, 0, CAB_SURF)
    l8 = amp(T.tracks['lead8'], 2.0, 0.2, 100, 0, CAB_SURF)
    tw = amp(T.tracks['twang'], 2.0, 0.25, 80, 0, CAB_SURF)
    rc = T.lfo_cycles(2)
    rhy = amp(T.tracks['rhy'], 1.8, 0.2, 120, 0, CAB_SURF) * (1 - 0.45 * (0.5 + 0.5 * np.sin(2 * np.pi * rc * np.arange(T.N) / T.N)))
    bass = cfilt(np.tanh(1.5 * T.tracks['bass'] / rms_active(T.tracks['bass'])), chain(G_hp(38, 2), G_lp(2200, 2)))
    drums = np.zeros((2, T.N))
    for nm, p, db in (('dr_kick', 0, 0), ('dr_snare', 0.05, -2), ('dr_ride', 0.45, -11), ('dr_crash', -0.4, -12),
                      ('dr_tom', -0.2, -3)):
        if nm in T.tracks: drums += 10 ** (db / 20) * pan(T.tracks[nm] / rms(T.tracks[nm]), p)
    drums += np.stack([send(drums.sum(0), room[i], 0.3) for i in range(2)])
    wet = lambda x, lv: np.stack([send(x, sp[i], lv) for i in range(2)])
    lead = lead / rms_active(lead) + 0.55 * l8 / rms_active(l8)
    parts = [(pan(lead, 0.05) + wet(lead, 0.75), -3.5), (pan(tw, -0.35) + wet(tw, 0.85), -5),
             (pan(rhy, 0.55) + wet(rhy, 0.6), -9), (pan(bass, 0), -4.5), (drums, -4.5)]
    return T, mixdown(T, parts)

# =====================================================================================
# C  THRASH  (160 BPM, 36 bars, E standard)
# =====================================================================================
def song_C():
    T = Timeline(160, 36, 303); r = T.r
    gtr, bassv = [], []                                           # (beat, dur, root, kind)  kind: pm / ch
    def gallop(B, root=40):
        for o, d in ((0, .5), (.5, .25), (.75, .25)): gtr.append((B + o, d, root, 'pm'))
    def riff_a(B):
        for q in range(3): gallop(B + q)
        gtr.extend([(B + 3, .5, 43, 'ch'), (B + 3.5, .5, 46, 'ch')])
    def riff_b(B):
        for q in range(2): gallop(B + q)
        gtr.extend([(B + 2, .5, 45, 'ch'), (B + 2.5, .5, 43, 'ch'), (B + 3, .5, 42, 'ch'), (B + 3.5, .5, 41, 'ch')])
    def riff2(B, seq):
        for i, m in enumerate(seq):
            if m == 0: gtr.extend([(B + i * .5, .25, 40, 'pm'), (B + i * .5 + .25, .25, 40, 'pm')])
            else: gtr.append((B + i * .5, .5, m, 'ch'))
    def breakdown(B, alt):
        for o in (0, .75, 1.5, 2, 2.75):
            gtr.append((B + o, .5 if o == 0 else .25, 40, 'ch' if o == 0 else 'pm'))
        if alt: gtr.extend([(B + 3, .5, 46, 'ch'), (B + 3.5, .5, 45, 'ch')])
        else: gtr.append((B + 3.5, .25, 40, 'pm'))
    for b in range(36):
        B = b * 4
        if b < 8 or 16 <= b < 24 or b >= 32: (riff_a if b % 2 == 0 else riff_b)(B)
        elif b < 16: riff2(B, [0, 0, 41, 0, 0, 43, 0, 41] if b % 2 == 0 else [0, 0, 46, 45, 43, 42, 41, 0])
        elif b < 31: breakdown(B, b % 2 == 1)
        else:
            for s in range(8): gtr.append((B + s * .25, .25, 40, 'pm'))
            gtr.extend([(B + 2, .5, 43, 'ch'), (B + 2.5, .5, 42, 'ch'), (B + 3, 1, 41, 'ch')])
    for side in ('gL', 'gR'):
        for st, d, m, k in gtr:
            if k == 'pm': sig = strum(r, [m, m + 7], d * T.spb, gap=0.003, t60=0.16, bright=0.35, pick=0.2, rel=0.01)
            else: sig = strum(r, power(m), d * T.spb, gap=0.005, t60=4, bright=0.85, rel=0.015)
            T.add(side, sig, st, 0.003)
    for st, d, m, k in gtr:
        T.add('bass', string(r, mf(m - 12), d * T.spb, t60=0.5 if k == 'pm' else 2, bright=0.5, pick=0.2, rel=0.01), st, 0.002)
    # lead (bars 17-24 -> 0-index 16..23)
    def run(B, notes, step=.25):
        return [(B + i * step, step, m, None) for i, m in enumerate(notes)]
    L = []
    L += run(64, [64, 66, 67, 69, 71, 72, 75, 76, 79, 78, 76, 75, 72, 71, 69, 67])
    L += [(68, 1, 76, 'b2'), (69, 1, 76, None), (70, 2, 71, 'vib')]
    L += run(72, [71, 72, 71, 69, 67, 69, 67, 66, 64, 66, 67, 69, 71, 75, 76, 79])
    L += [(76, 2, 83, 'vib'), (78, .5, 81, None), (78.5, .5, 79, None), (79, 1, 78, 'vib')]
    L += run(80, [76] * 8 + [75] * 4 + [72] * 4)
    L += run(84, [71] * 4 + [72] * 4 + [71] * 4 + [70] * 4)
    L += run(88, [64, 67, 71, 76, 67, 71, 76, 79, 71, 76, 79, 83, 76, 79, 83, 88])
    L += [(92, 3, 88, 'dive')]
    for st, d, m, k in L:
        low = 1.0
        if k == 'b2': bend = lambda t: 2 * min(1, t / 0.1) + vib(0.15, 6.5, 0.15, 0.1)(t)
        elif k == 'vib': bend = vib(0.3, 6.5, 0.1, 0.2)
        elif k == 'dive': bend, low = (lambda t: -24 * min(1, max(0, t - 0.3) / 0.8) ** 1.5), 0.24
        else: bend = None
        T.add('lead', string(r, mf(m), d * T.spb, t60=3, bright=0.9, pick=0.1, rel=0.02, bend=bend, low=low), st, 0.002)
    K = Kit(r, kick={'hi': 170, 'lo': 55, 'dec': 0.12, 'click': 1.2}, snare={'tone': 220, 'dec': 0.13, 'snap': 1.1},
            crash={'dec': 1.3}, toms=(210, 160, 120, 90))
    for b in range(36):
        B = b * 4
        if b < 8 or 16 <= b < 24 or b >= 32:
            for s in range(16): K.hit(T, 'kick', B + s * .25, 0.85 if s % 2 == 0 else 0.7, jitter=0.002)
            if b != 35: K.hit(T, 'snare', B + 1); K.hit(T, 'snare', B + 3)
            if b % 2 == 0: K.hit(T, 'crash', B, 0.9)
            for e in range(8): K.hit(T, 'hat', B + e * .5, 0.7)
        elif b < 16:
            for q in range(4):
                K.hit(T, 'kick', B + q); K.hit(T, 'snare', B + q + .5, 0.9); K.hit(T, 'ride', B + q, 0.8)
            if b % 4 == 0: K.hit(T, 'crash', B)
        else:
            for o in (0, .75, 1.5, 2.75): K.hit(T, 'kick', B + o)
            K.hit(T, 'snare', B + 2)
            for q in range(4): K.hit(T, 'china', B + q, 0.75)
        if b == 35:
            K.hit(T, 'snare', B + 1)
            for s in range(8): K.hit(T, 'snare', B + 2 + s * .25, 0.5 + 0.06 * s)
    gL = amp(T.tracks['gL'], 10, 0.3, 280, 4.0, CAB_METAL); gR = amp(T.tracks['gR'], 10, 0.3, 280, 4.0, CAB_METAL)
    ld = amp(T.tracks['lead'], 14, 0.25, 350, 4.0, CAB_METAL)
    bass = cfilt(np.tanh(2.5 * T.tracks['bass'] / rms_active(T.tracks['bass'])), chain(G_hp(38, 2), G_pk(900, 4, 0.8), G_lp(3000, 2)))
    hall = [room_ir(np.random.default_rng(51 + i), 1.8, 2.4, 250, 6000, 0.02) for i in range(2)]
    room = [room_ir(np.random.default_rng(61 + i), 0.6) for i in range(2)]
    drums = np.zeros((2, T.N))
    for nm, p, db in (('dr_kick', 0, -1), ('dr_snare', 0.05, 0), ('dr_hat', 0.4, -17), ('dr_ride', 0.4, -14),
                      ('dr_crash', -0.4, -11), ('dr_china', 0.3, -12)):
        if nm in T.tracks: drums += 10 ** (db / 20) * pan(T.tracks[nm] / rms(T.tracks[nm]), p)
    drums += np.stack([send(drums.sum(0), room[i], 0.22) for i in range(2)])
    ldw = ld + 0.35 * delay(ld, 0.75 * T.spb, 0.3)
    parts = [(pan(gL, -0.9), -2), (pan(gR, 0.9), -2),
             (pan(ldw, 0.05) + np.stack([send(ldw, hall[i], 0.5) for i in range(2)]), -6),
             (pan(bass, 0), -4.5), (drums, -2.5)]
    return T, mixdown(T, parts)

# =====================================================================================
# D  WAH BLUES  (96 BPM, 24 bars = two 12-bar minor blues, swung 16ths)
# =====================================================================================
VD = {'Em': [52, 55, 62, 66], 'E7#9': [52, 56, 62, 67], 'Am': [57, 60, 64, 67], 'C9': [48, 52, 58, 62], 'B7#9': [47, 51, 57, 62]}
RD = {'Em': 28, 'E7#9': 28, 'Am': 33, 'C9': 36, 'B7#9': 35}

def song_D():
    T = Timeline(96, 24, 404); r = T.r
    form = ['Em', 'E7#9', 'Em', 'E7#9', 'Am', 'Am', 'Em', 'E7#9', 'C9', 'B7#9', 'Em', 'B7#9'] * 2
    sw = lambda s: s * 0.25 + (0.05 if s % 2 else 0.0)            # swung 16th position in beats
    P1 = {0: 'C', 2: 'x', 3: 'C', 4: 'x', 6: 'C', 7: 'x', 8: 'x', 10: 'C', 11: 'C', 12: 'x', 14: 'C', 15: 'x'}
    P2 = {0: 'C', 1: 'x', 3: 'C', 5: 'x', 6: 'C', 8: 'x', 9: 'C', 11: 'x', 12: 'C', 13: 'x', 14: 'x', 15: 'C'}
    for b, c in enumerate(form):
        for s, k in (P1 if b % 2 == 0 else P2).items():
            st = b * 4 + sw(s); up = s % 2 == 1
            if k == 'C': sig = strum(r, VD[c], 0.22 * T.spb, gap=0.004, up=up, t60=1.2, bright=0.85, vel=1.0, rel=0.02)
            else: sig = strum(r, VD[c], 0.05, gap=0.002, up=up, t60=0.02, bright=0.95, vel=0.7, rel=0.01)
            T.add('wah', sig, st, 0.002)
        rt = RD[c]
        for s, d, off in ((0, 2, 0), (3, 1, 12), (4, 1, 0), (6, 1, 7), (7, 1, 10), (8, 2, 0), (11, 1, 12), (12, 1, 0), (14, 1, 7), (15, 1, 10)):
            T.add('bass', string(r, mf(rt + off), d * 0.25 * T.spb * 0.9, t60=1.2, bright=0.8 if off == 12 else 0.45,
                                 pick=0.08 if off == 12 else 0.2, rel=0.015, vel=1.0 if off != 12 else 0.9), b * 4 + sw(s), 0.002)
    # slide lead: (bar, beat, dur, from, to, glide beats)
    S = [(1, 1, 1, 74, 76, .25), (1, 2, .5, 76, 74, .15), (1, 2.5, 1.5, 71, 71, 0),
         (3, .5, .5, 67, 67, 0), (3, 1, .5, 69, 69, 0), (3, 1.5, .5, 70, 70, 0), (3, 2, 2, 69, 71, .5),
         (5, 0, 2, 76, 81, .6), (5, 2, .5, 79, 79, 0), (5, 2.5, .5, 76, 76, 0), (5, 3, 1, 74, 74, 0),
         (7, 1, .5, 64, 67, .2), (7, 1.5, .5, 69, 69, 0), (7, 2, .5, 70, 70, 0), (7, 2.5, 1.5, 71, 71, 0),
         (8, 0, 2, 70, 72, .3), (8, 2, 2, 70, 70, 0), (9, 0, 1, 69, 69, 0), (9, 1, 1, 71, 75, .5), (9, 2, 2, 75, 75, 0),
         (10, 0, .5, 76, 76, 0), (10, .5, .5, 74, 74, 0), (10, 1, .5, 71, 71, 0), (10, 1.5, .5, 69, 69, 0), (10, 2, 2, 67, 64, 1.0),
         (11, 2, 1, 63, 66, .3), (11, 3, 1, 66, 71, .5),
         (12, 0, 1, 64, 76, .5), (12, 1, 1, 76, 76, 0), (12, 2, .5, 74, 74, 0), (12, 2.5, .5, 76, 76, 0), (12, 3, .5, 79, 79, 0), (12, 3.5, .5, 76, 76, 0),
         (13, 0, 2, 74, 76, .2), (13, 2, 1, 71, 71, 0), (13, 3, 1, 74, 74, 0),
         (14, 0, .5, 76, 76, 0), (14, .5, .5, 79, 79, 0), (14, 1, .5, 81, 81, 0), (14, 1.5, .5, 82, 82, 0), (14, 2, 2, 83, 83, 0),
         (15, 0, 1, 81, 81, 0), (15, 1, 1, 79, 79, 0), (15, 2, 2, 76, 76, 0),
         (16, 0, 2, 69, 72, .3), (16, 2, 1, 76, 76, 0), (16, 3, 1, 72, 72, 0),
         (17, 0, 1, 69, 69, 0), (17, 1, .5, 67, 67, 0), (17, 1.5, .5, 64, 64, 0), (17, 2, 2, 60, 64, .4),
         (18, 0, 2, 76, 79, .3), (18, 2, 1, 76, 76, 0), (18, 3, 1, 74, 74, 0),
         (19, 0, 1, 71, 71, 0), (19, 1, 1, 70, 70, 0), (19, 2, 2, 69, 67, .6),
         (20, 0, 2, 70, 72, .3), (20, 2, 1, 76, 76, 0), (20, 3, 1, 79, 79, 0),
         (21, 0, 2, 75, 75, 0), (21, 2, 1, 78, 78, 0), (21, 3, 1, 81, 81, 0),
         (22, 0, 1, 83, 88, .3), (22, 1, 3, 88, 76, 2.5),
         (23, 0, 1, 75, 75, 0), (23, 1, 1, 74, 74, 0), (23, 2, 1, 71, 71, 0), (23, 3, 1, 70, 71, .3)]
    for b, bt, d, a, z, gl in S:
        glide_s = gl * T.spb; span = z - a
        def bend(t, span=span, glide_s=glide_s, d=d):
            g = 0.0 if glide_s <= 0 else 0.5 - 0.5 * np.cos(np.pi * min(1.0, t / glide_s))
            base = span * (g if glide_s > 0 else 1.0)
            return base + vib(0.2, 5.2, glide_s + 0.12, 0.3)(t) * (1 if d >= 1 else 0.4)
        low = 2 ** (min(0, z - a) / 12)
        T.add('slide', string(r, mf(a), d * T.spb, t60=4, bright=0.9, pick=0.13, rel=0.06, bend=bend, low=low),
              b * 4 + bt, 0.004)
    K = Kit(r, kick={'hi': 130, 'lo': 50, 'dec': 0.25}, snare={'tone': 200, 'dec': 0.15},
            ohat={'dec': 0.15}, crash={'dec': 1.8})
    for b in range(24):
        B = b * 4
        for s in ((0, 6, 10) if b % 2 == 0 else (0, 3, 8, 10)): K.hit(T, 'kick', B + sw(s))
        K.hit(T, 'snare', B + 1); K.hit(T, 'snare', B + 3)
        for s in (7, 9, 15): K.hit(T, 'ghost', B + sw(s), 0.22, track='dr_snare')
        for s in range(16):
            if s == 14: K.hit(T, 'ohat', B + sw(s), 0.7)
            else: K.hit(T, 'hat', B + sw(s), 0.8 if s % 2 == 0 else 0.45)
        if b in (0, 12): K.hit(T, 'crash', B)
        if b in (11, 23):
            for s in range(4): K.hit(T, 'snare', B + 3 + sw(s), 0.5 + 0.13 * s)
    # wah: toe on every swung 16th upbeat, heel on 8ths; slow drift adds variation per bar
    c = T.lfo_cycles(2); c2 = T.lfo_cycles(0.25); dur = T.N / SR
    pos = lambda tt: np.clip(0.08 + 0.8 * (0.5 - 0.5 * np.cos(2 * np.pi * c * tt / dur)) + 0.08 * np.sin(2 * np.pi * c2 * tt / dur), 0, 1)
    wg = amp(wah(T.tracks['wah'], pos), 3.5, 0.3, 120, 0, CAB_CRUNCH)
    sl = amp(T.tracks['slide'], 5, 0.3, 200, 2.0, CAB_CRUNCH)
    bass = cfilt(np.tanh(1.6 * T.tracks['bass'] / rms_active(T.tracks['bass'])), chain(G_hp(34, 2), G_pk(1200, 3, 0.8), G_lp(3500, 2)))
    room = [room_ir(np.random.default_rng(71 + i), 0.9) for i in range(2)]
    hall = [room_ir(np.random.default_rng(81 + i), 2.2, 2.8, 250, 6000, 0.025) for i in range(2)]
    drums = np.zeros((2, T.N))
    for nm, p, db in (('dr_kick', 0, -0.5), ('dr_snare', 0.05, -1), ('dr_hat', 0.35, -10), ('dr_ohat', 0.35, -12),
                      ('dr_crash', -0.4, -13)):
        if nm in T.tracks: drums += 10 ** (db / 20) * pan(T.tracks[nm] / rms(T.tracks[nm]), p)
    drums += np.stack([send(drums.sum(0), room[i], 0.25) for i in range(2)])
    slw = sl + 0.3 * delay(sl, 0.75 * T.spb, 0.3)
    parts = [(pan(wg, -0.5) + np.stack([send(wg, room[i], 0.4) for i in range(2)]), -3),
             (pan(slw, 0.35) + np.stack([send(slw, hall[i], 0.55) for i in range(2)]), -5),
             (pan(bass, 0), -2.5), (drums, -3.5)]
    return T, mixdown(T, parts)

SONGS = {'A': ('HellGuitar_A_Doom', song_A), 'B': ('HellGuitar_B_Surf', song_B),
         'C': ('HellGuitar_C_Thrash', song_C), 'D': ('HellGuitar_D_Wah', song_D)}

if __name__ == '__main__':
    for key in (sys.argv[1:] or list(SONGS)):
        name, fn = SONGS[key]
        T, mix = fn()
        y, gr = master(mix)
        path = write_ogg(name, y)
        print('%s  %.2f s  %d BPM  %d bars  max limiter GR %.1f dB  -> %s' % (name, T.N / SR, T.bpm, T.bars, gr, path))
