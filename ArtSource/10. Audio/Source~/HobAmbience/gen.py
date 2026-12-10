# Synthesizes four 60 s seamless-loop ambience previews (numpy only).
# Every layer is built circularly (FFT noise, LFOs with integer cycles per loop,
# events wrapped modulo N, circular reverb) so the loop point has no seam.
import numpy as np, wave
SR = 44100
DUR = 60
N = SR * DUR
t = np.arange(N) / SR
F = np.fft.rfftfreq(N, 1 / SR)

def rng(seed): return np.random.default_rng(seed)

def shaped_noise(r, gain_fn):
    X = np.fft.rfft(r.standard_normal(N))
    g = gain_fn(np.maximum(F, 1e-3)); g[0] = 0
    y = np.fft.irfft(X * g, N)
    return y / (np.sqrt(np.mean(y ** 2)) + 1e-12)

def band(lo, hi, tilt=0.5, soft=1.0):
    def g(f):
        hp = 1 / np.sqrt(1 + (lo / f) ** (4 * soft))
        lp = 1 / np.sqrt(1 + (f / hi) ** (4 * soft))
        return hp * lp / f ** tilt
    return g

def circ_filter(x, gain_fn):
    g = gain_fn(np.maximum(F, 1e-3)); g[0] = 0
    return np.fft.irfft(np.fft.rfft(x) * g, N)

def lfo(r, kmin, kmax, terms=6):
    # sum of sinusoids with integer cycles per loop -> periodic, non-obvious
    y = np.zeros(N)
    for _ in range(terms):
        k = r.integers(kmin, kmax + 1)
        y += r.uniform(0.4, 1.0) * np.sin(2 * np.pi * k * t / DUR + r.uniform(0, 2 * np.pi))
    y -= y.min(); return y / y.max()

def qf(f): return round(f * DUR) / DUR  # frequency with integer cycles per loop

def add_event(buf, ev, pos):
    idx = (np.arange(len(ev)) + pos) % N
    np.add.at(buf, idx, ev)

def reverb(x, r, secs=1.2, mix=0.35, lp=5000):
    n = int(SR * secs)
    ir = r.standard_normal(n) * np.exp(-np.arange(n) / SR * 6.9 / secs)
    ir = np.concatenate([ir, np.zeros(N - n)])
    H = np.fft.rfft(ir) * (1 / np.sqrt(1 + (np.maximum(F, 1e-3) / lp) ** 2))
    wet = np.fft.irfft(np.fft.rfft(x) * H, N)
    wet *= np.sqrt(np.mean(x ** 2)) / (np.sqrt(np.mean(wet ** 2)) + 1e-12)
    return (1 - mix) * x + mix * wet

def event_filter(ev, gain_fn):
    m = 1 << int(np.ceil(np.log2(len(ev) * 2)))
    f = np.fft.rfftfreq(m, 1 / SR); g = gain_fn(np.maximum(f, 1e-3)); g[0] = 0
    return np.fft.irfft(np.fft.rfft(ev, m) * g, m)[:len(ev)]

def lp_fn(fc): return lambda f: 1 / np.sqrt(1 + (f / fc) ** 4)
def hp_fn(fc): return lambda f: 1 / np.sqrt(1 + (fc / f) ** 4)

def scatter_times(r, mean_gap, jitter=0.5, start=None):
    times, x = [], r.uniform(0, mean_gap) if start is None else start
    while x < DUR:
        times.append(x); x += mean_gap * r.uniform(1 - jitter, 1 + jitter)
    return times

def wind(r, lo=90, hi=900, gust_k=(1, 9), depth=0.7):
    w = shaped_noise(r, band(lo, hi, 0.6))
    air = shaped_noise(r, band(1500, 5000, 0.3))
    g = lfo(r, *gust_k)
    g2 = lfo(r, gust_k[0] + 1, gust_k[1] * 2)
    return w * (1 - depth + depth * g) + 0.06 * air * (0.3 + 0.7 * g2 * g)

# ---------- sources ----------
def chirp(r):
    kind = r.integers(0, 3)
    d = r.uniform(0.05, 0.16); n = int(d * SR); tt = np.arange(n) / SR
    f0 = r.uniform(2800, 4600)
    if kind == 0: f = f0 + r.uniform(600, 1400) * tt / d
    elif kind == 1: f = f0 - r.uniform(500, 1200) * tt / d
    else: f = f0 + 350 * np.sin(2 * np.pi * r.uniform(25, 45) * tt)
    ph = 2 * np.pi * np.cumsum(f) / SR
    env = np.sin(np.pi * tt / d) ** 2
    return env * (np.sin(ph) + 0.15 * np.sin(2 * ph))

def bird_call(r):
    k = r.integers(2, 6); parts = []
    base = chirp(r)
    for i in range(k):
        c = base if r.random() < 0.6 else chirp(r)
        parts += [c * r.uniform(0.6, 1.0), np.zeros(int(SR * r.uniform(0.04, 0.14)))]
    return np.concatenate(parts)

def rustle(r):
    d = r.uniform(1.2, 2.6); n = int(d * SR); tt = np.arange(n) / SR
    env = np.sin(np.pi * tt / d) ** 1.5
    crack = (r.random(n) < 220 / SR) * r.uniform(0.3, 1.0, n)
    k = np.exp(-np.arange(int(0.004 * SR)) / (0.0008 * SR))
    crack = np.convolve(crack * r.choice([-1, 1], n), k)[:n]
    hiss = r.standard_normal(n) * 0.25
    ev = event_filter(crack + hiss, band(1800, 7000, 0.0))
    return env * ev

def bell(r, f0, decay=2.2, partials=((1, 1), (2.0, 0.5), (2.76, 0.35), (5.4, 0.15), (8.93, 0.06))):
    n = int(decay * 1.6 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for ratio, a in partials:
        y += a * np.sin(2 * np.pi * f0 * ratio * tt + r.uniform(0, 6.28)) * np.exp(-tt * ratio ** 0.6 * 3.0 / decay)
    y *= np.minimum(1, tt / 0.003)
    return y

def creak(r):
    d = r.uniform(0.6, 1.1); n = int(d * SR); tt = np.arange(n) / SR
    rate = r.uniform(28, 45) + 25 * np.sin(np.pi * tt / d)
    ph = np.cumsum(rate) / SR
    pulses = np.diff(np.floor(ph), prepend=0) * r.uniform(0.6, 1.0, n)
    env = np.sin(np.pi * tt / d) ** 0.8
    m = int(0.03 * SR); kt = np.arange(m) / SR
    ir = np.zeros(m)
    for fr, a in ((r.uniform(380, 520), 1.0), (r.uniform(900, 1200), 0.5), (r.uniform(180, 240), 0.6)):
        ir += a * np.sin(2 * np.pi * fr * kt) * np.exp(-kt / 0.006)
    y = np.convolve(pulses * env, ir)[:n]
    return event_filter(y, lp_fn(2500))

def thud(r, f0=62, d=0.35):
    n = int(d * SR); tt = np.arange(n) / SR
    f = f0 * (1 + 0.6 * np.exp(-tt / 0.02))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.09)
    y += 0.25 * r.standard_normal(n) * np.exp(-tt / 0.01)
    return event_filter(y, lp_fn(900))

def clank(r, f0):
    n = int(0.25 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for ratio, a in ((1, 1), (1.47, 0.6), (2.31, 0.4), (3.9, 0.2)):
        y += a * np.sin(2 * np.pi * f0 * ratio * tt + r.uniform(0, 6.28)) * np.exp(-tt / (0.05 / ratio ** 0.3))
    y += 0.4 * r.standard_normal(n) * np.exp(-tt / 0.004)
    return event_filter(y, lp_fn(3000))

def steam(r):
    d = r.uniform(1.0, 2.4); n = int(d * SR); tt = np.arange(n) / SR
    att = 0.06
    env = np.minimum(1, tt / att) * np.exp(-np.maximum(0, tt - att) / (d * 0.35))
    env *= 1 + 0.15 * np.sin(2 * np.pi * r.uniform(5, 9) * tt)
    y = event_filter(r.standard_normal(n), band(2200, 9000, 0.2))
    return env * y

# ---------- candidates ----------
def make_A():
    r = rng(101)
    out = 1.0 * wind(r, 80, 800, (1, 7), 0.65)
    birds = np.zeros(N)
    for tm in scatter_times(r, 4.2, 0.6):
        add_event(birds, bird_call(r) * r.uniform(0.25, 0.6), int(tm * SR))
    birds = reverb(circ_filter(birds, lp_fn(6500)), r, 1.4, 0.5, 6000)
    rus = np.zeros(N)
    for tm in scatter_times(r, 9.5, 0.5):
        add_event(rus, rustle(r) * r.uniform(0.5, 1.0), int(tm * SR))
    rus = reverb(rus, r, 0.6, 0.25)
    return out + 1.6 * birds + 1.4 * rus

def make_B():
    r = rng(202)
    out = 0.55 * wind(r, 90, 700, (1, 6), 0.6)
    # oven: warm low hum + soft roar
    hum = np.zeros(N)
    for h, a in ((1, 1), (2, 0.45), (3, 0.2), (4, 0.08)):
        hum += a * np.sin(2 * np.pi * qf(58 * h) * t + r.uniform(0, 6.28))
    hum *= 0.85 + 0.15 * lfo(r, 2, 8)
    roar = shaped_noise(r, band(70, 320, 0.5)) * (0.7 + 0.3 * lfo(r, 1, 5))
    out += 0.22 * hum + 0.35 * roar
    # windmill: slow creak per rotation, blade swoosh
    mill = np.zeros(N); period = 60 / 9  # 9 rotations per loop
    for i in range(9):
        base = i * period
        add_event(mill, creak(r) * r.uniform(0.6, 1.0), int((base + r.uniform(-0.3, 0.3)) % DUR * SR))
        if r.random() < 0.6:
            add_event(mill, creak(r) * r.uniform(0.3, 0.6), int((base + period * 0.5 + r.uniform(-0.4, 0.4)) % DUR * SR))
    blade_rate = 4 * 9 / DUR  # 4 blades
    sw = shaped_noise(r, band(200, 1400, 0.4)) * (0.5 + 0.5 * np.sin(2 * np.pi * blade_rate * t)) ** 3
    mill = reverb(circ_filter(mill, lp_fn(2200)), r, 1.0, 0.4, 3000) + 0.25 * sw
    out += 0.9 * mill
    # distant small bells
    bells = np.zeros(N)
    notes = [qf(f) for f in (784.0, 987.8, 1174.7, 1318.5)]
    for tm in scatter_times(r, 13.0, 0.4):
        k = r.integers(1, 4); f0 = notes[r.integers(0, len(notes))]
        for j in range(k):
            add_event(bells, bell(r, f0 * (1 if j == 0 else r.choice([1, 1.122, 0.891]))) * r.uniform(0.5, 0.9), int((tm + j * 0.55) % DUR * SR))
    bells = reverb(circ_filter(bells, lp_fn(4000)), r, 2.0, 0.55, 4000)
    return out + 0.6 * bells

def make_C():
    r = rng(303)
    out = 0.8 * wind(r, 100, 1000, (1, 6), 0.55)
    # pad: I (C) <-> IV (F) <-> vi-ish add9, slow crossfade, periodic
    chords = [(130.81, 164.81, 196.0, 293.66), (174.61, 220.0, 261.63, 392.0), (130.81, 196.0, 246.94, 329.63), (146.83, 196.0, 246.94, 293.66)]
    nC = len(chords); pad = np.zeros(N)
    for ci, ch in enumerate(chords):
        w = (0.5 + 0.5 * np.cos(np.clip(((t / DUR * nC - ci + nC / 2) % nC) - nC / 2, -1, 1) * np.pi))
        layer = np.zeros(N)
        for f in ch:
            for det in (-0.12, 0.0, 0.12):
                fq = qf(f * 2 ** (det / 12))
                layer += np.sin(2 * np.pi * fq * t + r.uniform(0, 6.28)) + 0.25 * np.sin(2 * np.pi * qf(2 * fq) * t + r.uniform(0, 6.28))
        pad += w * layer
    pad = circ_filter(pad, lp_fn(1800))
    pad *= 0.8 + 0.2 * lfo(r, 2, 7)
    pad /= np.sqrt(np.mean(pad ** 2))
    out += 0.28 * reverb(pad, r, 2.5, 0.5, 3000)
    # sparkle chimes (pentatonic, high)
    ch = np.zeros(N)
    pent = [qf(f) for f in (1046.5, 1174.7, 1318.5, 1568.0, 1760.0, 2093.0, 2349.3)]
    for tm in scatter_times(r, 7.0, 0.5):
        k = r.integers(3, 7); s = r.integers(0, 3); up = r.random() < 0.6
        for j in range(k):
            idx = min(len(pent) - 1, s + (j if up else k - 1 - j) + r.integers(0, 2))
            add_event(ch, bell(r, pent[idx], 1.6, ((1, 1), (2.0, 0.25), (3.0, 0.08))) * r.uniform(0.4, 0.8), int((tm + j * r.uniform(0.09, 0.16)) % DUR * SR))
    ch = reverb(ch, r, 2.2, 0.55, 7000)
    return out + 1.0 * ch

def make_D():
    r = rng(404)
    out = 0.75 * wind(r, 80, 800, (1, 7), 0.6)
    # machine rhythm: 96 BPM, 96 beats per loop, 8th-note grid
    beat = 60 / 96; mech = np.zeros(N)
    patt_thud = [1, 0, 0, 0.5, 1, 0, 0.35, 0]
    patt_clank = [0, 0, 1, 0, 0, 0.6, 0, 0.8]
    th = [thud(r) for _ in range(4)]; cl = [clank(r, r.uniform(520, 700)) for _ in range(4)]
    steps = 96 * 2
    for s in range(steps):
        tm = s * beat / 2 + r.normal(0, 0.004)
        v = 0.85 + 0.15 * np.sin(2 * np.pi * s / steps * 3)
        if patt_thud[s % 8]: add_event(mech, th[r.integers(0, 4)] * patt_thud[s % 8] * v * r.uniform(0.85, 1.0), int(tm % DUR * SR))
        if patt_clank[s % 8]: add_event(mech, 0.35 * cl[r.integers(0, 4)] * patt_clank[s % 8] * v * r.uniform(0.7, 1.0), int(tm % DUR * SR))
    # rotating drive hum (pulsing with beat), not eerie: consonant fifth
    hum = (np.sin(2 * np.pi * qf(55) * t) + 0.5 * np.sin(2 * np.pi * qf(82.5) * t) + 0.2 * np.sin(2 * np.pi * qf(110) * t))
    hum *= 0.75 + 0.25 * np.sin(2 * np.pi * (96 / 2) / DUR * t) ** 2
    grind = shaped_noise(r, band(150, 600, 0.3)) * (0.6 + 0.4 * np.sin(2 * np.pi * (96 * 2) / DUR * t) ** 4)
    mech = circ_filter(mech, lp_fn(1800))
    mech = reverb(mech, r, 1.3, 0.45, 2500)
    out += 1.0 * mech + 0.18 * hum + 0.12 * grind
    st = np.zeros(N)
    for tm in scatter_times(r, 11.0, 0.45):
        add_event(st, steam(r) * r.uniform(0.6, 1.0), int(tm * SR))
    st = reverb(circ_filter(st, lp_fn(7000)), r, 1.0, 0.4, 6000)
    return out + 1.5 * st

def finalize(x, target_rms_db=-19.5, peak_db=-4.5):
    x = x - x.mean()
    x *= 10 ** (target_rms_db / 20) / np.sqrt(np.mean(x ** 2))
    lim = 10 ** (peak_db / 20)
    for _ in range(4):
        x = lim * np.tanh(x / lim) if np.abs(x).max() > lim * 0.98 else x
        x *= 10 ** (target_rms_db / 20) / np.sqrt(np.mean(x ** 2))
    pk = np.abs(x).max()
    if pk > 10 ** (-3 / 20): x *= 10 ** (-3 / 20) / pk
    return x

def write(name, x):
    d = np.clip(np.round(x * 32767), -32768, 32767).astype('<i2')
    with wave.open(name, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())

if __name__ == '__main__':
    for fn, name in ((make_A, 'preview_A_skybreeze.wav'), (make_B, 'preview_B_bakeryvillage.wav'),
                     (make_C, 'preview_C_heavenpad.wav'), (make_D, 'preview_D_factoryisle.wav')):
        write(name, finalize(fn())); print('wrote', name)
