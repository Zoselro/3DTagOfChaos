# §92-1 (2nd round) HeavenOfBakery BGM — 5 harp-led loops. Plucked-string (Karplus–Strong, 4x oversampled) harp,
# soundboard resonance, glissandi; light accompaniment kept quiet so the harp is clearly in front.
import numpy as np, wave, os, sys, subprocess
from scipy.signal import lfilter, butter, sosfilt, fftconvolve, resample_poly
SR = 44100
OUT = os.path.dirname(os.path.abspath(__file__))

def mf(m): return 440.0 * 2 ** ((m - 69) / 12.0)

class Mix:
    def __init__(self, seconds, seed):
        self.L = int(seconds * SR); self.tail = int(6 * SR)
        self.harp = np.zeros((2, self.L + self.tail)); self.acc = np.zeros((2, self.L + self.tail))
        self.rng = np.random.default_rng(seed); self.cache = {}
    def put(self, buf, x, at, pan, gain):
        s = int(round(at * SR))
        if s < 0 or s >= buf.shape[1]: return
        e = min(buf.shape[1], s + len(x))
        gl = np.cos((pan + 1) * np.pi / 4); gr = np.sin((pan + 1) * np.pi / 4)
        buf[0, s:e] += x[:e - s] * gl * gain; buf[1, s:e] += x[:e - s] * gr * gain

    # ---- harp string: KS with loop lowpass, pluck-position comb, brightness by velocity
    def harp_note(self, m, vel):
        key = (m, round(vel, 1))
        if key in self.cache: return self.cache[key]
        OS = 4; sr = SR * OS; f = mf(m)
        N = int(round(sr / f))
        T60 = float(np.clip(7.5 * (130.0 / f) ** 0.55, 1.2, 9.0))
        dur = min(T60 * 0.9, 8.0); n = int(dur * sr)
        g = 10 ** (-3.0 / (f * T60))                       # loop gain per period
        # excitation: one period of filtered noise, brighter for louder plucks
        # 손가락으로 당긴 줄 모양(삼각형, 꼭짓점 = 튕긴 자리) → 배음이 1/n²로 줄어 기음이 뚜렷하고 따뜻하다 + 손끝 소리 약간
        k = np.arange(N) / N; p = 0.16
        exc = np.where(k < p, k / p, (1 - k) / (1 - p))
        exc = exc - exc.mean()
        noise = sosfilt(butter(2, min(sr * 0.45, f * (6 + 10 * vel)), "low", fs=sr, output="sos"), np.tile(self.rng.uniform(-1, 1, N), 3))[N:2 * N]
        exc = exc + noise * (0.08 + 0.12 * vel)
        exc = sosfilt(butter(1, min(sr * 0.45, f * (14 + 30 * vel)), "low", fs=sr, output="sos"), np.tile(exc, 3))[N:2 * N]   # 세게 뜯을수록 밝게
        x = np.zeros(n); x[:N] = exc
        # y[n] = x[n] + g/2 (y[n-N] + y[n-N-1]) — computed one period at a time (each period depends only on earlier ones)
        y = np.zeros(n + N + 1); y[N + 1:] = x; h = g * 0.5
        for s0 in range(N + 1, n + N + 1, N):
            e0 = min(s0 + N, n + N + 1)
            y[s0:e0] += h * (y[s0 - N:e0 - N] + y[s0 - N - 1:e0 - N - 1])
        y = y[N + 1:]
        y = resample_poly(y, 1, OS)
        # soundboard: two soft resonances + slight high cut
        body = sosfilt(butter(2, [180, 420], "band", fs=SR, output="sos"), y) * 0.35 + sosfilt(butter(2, [700, 1600], "band", fs=SR, output="sos"), y) * 0.15
        y = y + body
        y = sosfilt(butter(1, 7500, "low", fs=SR, output="sos"), y)
        t = np.arange(len(y)) / SR; y *= 1 - np.exp(-t / 0.0008)
        fade = int(0.08 * SR); y[-fade:] *= np.linspace(1, 0, fade)
        y /= np.max(np.abs(y)) + 1e-9
        self.cache[key] = y
        return y
    def pluck(self, m, at, vel=0.6):
        vel = float(np.clip(vel * self.rng.uniform(0.9, 1.08), 0.1, 1.0))
        pan = float(np.clip((m - 66) / 30.0, -0.75, 0.75))
        self.put(self.harp, self.harp_note(m, vel), at + self.rng.normal(0, 0.005), pan, vel)
    def gliss(self, lo, hi, at, length, scale_pcs, vel=0.45, down=False):
        notes = [n for n in range(lo, hi + 1) if n % 12 in scale_pcs]
        if down: notes = notes[::-1]
        for i, n in enumerate(notes):
            self.pluck(n, at + length * i / len(notes), vel * (0.75 + 0.35 * i / len(notes)))

    # ---- quiet accompaniment voices
    def pad(self, notes, at, length, gain, bright=1400):
        n = int((length + 1.2) * SR); t = np.arange(n) / SR
        env = np.minimum(1, t / 0.9) * np.where(t < length, 1.0, np.exp(-(t - length) / 0.5))
        x = np.zeros(n)
        for m in notes:
            for d in (-0.06, 0.0, 0.07):
                f = mf(m) * 2 ** (d / 12)
                for k in range(1, 6): x += np.sin(2 * np.pi * f * k * t + self.rng.uniform(0, 6.28)) / k ** 1.7
        x = sosfilt(butter(2, bright, "low", fs=SR, output="sos"), x) * env * gain / max(1, len(notes))
        self.put(self.acc, x, at, self.rng.uniform(-0.3, 0.3), 1.0)
    def bell(self, m, at, gain):
        f = mf(m); n = int(2.0 * SR); t = np.arange(n) / SR
        x = (np.sin(2 * np.pi * f * t) + 0.3 * np.sin(2 * np.pi * f * 4.07 * t) * np.exp(-t / 0.12)) * np.exp(-t / 0.6) * (1 - np.exp(-t / 0.002))
        self.put(self.acc, x, at, self.rng.uniform(-0.5, 0.5), gain)
    def flute(self, m, at, length, gain):
        f = mf(m); n = int((length + 0.3) * SR); t = np.arange(n) / SR
        vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.minimum(1, t / 0.4)
        ph = 2 * np.pi * np.cumsum(f * vib) / SR
        x = np.sin(ph) + 0.18 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)
        x += 0.03 * sosfilt(butter(2, [f * 0.8, f * 3], "band", fs=SR, output="sos"), self.rng.standard_normal(n))   # breath
        env = np.minimum(1, t / 0.08) * np.where(t < length, 1.0, np.exp(-(t - length) / 0.12))
        self.put(self.acc, x * env, at, 0.15, gain)
    def pizz(self, m, at, gain):
        f = mf(m); n = int(0.6 * SR); t = np.arange(n) / SR
        x = (np.sin(2 * np.pi * f * t) + 0.4 * np.sin(4 * np.pi * f * t) * np.exp(-t / 0.05)) * np.exp(-t / 0.18) * (1 - np.exp(-t / 0.003))
        self.put(self.acc, x, at, -0.2, gain)

    def render(self, name, acc_gain=0.5, wet=0.45):
        mix = self.harp + self.acc * acc_gain
        ir_n = int(3.2 * SR); t = np.arange(ir_n) / SR; rng = np.random.default_rng(7)
        wetsig = []
        for c in range(2):
            r = sosfilt(butter(2, 4500, "low", fs=SR, output="sos"), rng.standard_normal(ir_n)) * np.exp(-t / 0.62) * (1 - np.exp(-t / 0.015))
            r[:int(0.015 * SR)] = 0; r /= np.sqrt(np.sum(r ** 2))
            wetsig.append(fftconvolve(mix[c], r)[:mix.shape[1]])
        out = mix * 0.85 + np.stack(wetsig) * wet
        loop = out[:, :self.L].copy(); loop[:, :self.tail] += out[:, self.L:self.L + self.tail]
        loop /= np.max(np.abs(loop)) + 1e-9; loop *= 0.85
        raw = os.path.join(OUT, name + "_raw.wav")
        with wave.open(raw, "wb") as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((loop.T * 32767).astype("<i2").tobytes())
        # linear gain to -18 LUFS (seamless loop stays intact)
        r = subprocess.run(["ffmpeg", "-hide_banner", "-i", raw, "-af", "loudnorm=print_format=json", "-f", "null", "-"], capture_output=True, text=True)
        I = float(r.stderr.split('"input_i" : "')[1].split('"')[0])
        g = -18.0 - I
        subprocess.run(["ffmpeg", "-hide_banner", "-y", "-i", raw, "-af", "volume=%.2fdB" % g, os.path.join(OUT, name + ".wav")], capture_output=True)
        print(name, "len %.1f s" % (self.L / SR), "gain %.1f dB" % g)

def scale(root_pc, kind):
    steps = {"major": [0, 2, 4, 5, 7, 9, 11], "lydian": [0, 2, 4, 6, 7, 9, 11], "minor": [0, 2, 3, 5, 7, 8, 10]}[kind]
    return {(root_pc + s) % 12 for s in steps}

# ======================= 1. Heavenly Waltz (F major, 3/4, 84 BPM) =======================
def song1():
    bpm = 84; beat = 60 / bpm; bar = 3 * beat; nb = 32
    M = Mix(nb * bar, 11); F = scale(5, "major")
    chords = [(41, [53, 57, 60, 65, 69]), (38, [50, 57, 62, 65, 69]), (46, [53, 58, 62, 65, 70]), (36, [52, 55, 60, 64, 67]),
              (41, [53, 57, 60, 64, 69]), (45, [52, 57, 60, 64, 69]), (46, [53, 58, 62, 65, 70]), (48, [55, 60, 64, 67, 70])]
    mel = [[(0, 77, 2), (2, 76, 1)], [(0, 74, 3)], [(0, 74, 1), (1, 77, 1), (2, 82, 1)], [(0, 79, 3)],
           [(0, 81, 2), (2, 79, 1)], [(0, 76, 2), (2, 72, 1)], [(0, 74, 1), (1, 77, 1), (2, 74, 1)], [(0, 72, 2), (2, 76, 1)]]
    for b in range(nb):
        t0 = b * bar; bass, up = chords[b % 8]; sec = b // 8
        M.pluck(bass, t0, 0.7); M.pluck(bass + 12, t0 + 0.01, 0.4)
        for k in (1, 2): M.pluck(up[k], t0 + k * beat, 0.42); M.pluck(up[k + 1], t0 + k * beat + 0.01, 0.38)
        if sec in (1, 3):
            for j, n in enumerate([up[0], up[2], up[4], up[3], up[2], up[1]]): M.pluck(n + 12, t0 + j * beat / 2, 0.3)
        if sec >= 1:
            for (bb, m, ln) in mel[b % 8]:
                M.pluck(m, t0 + bb * beat, 0.75 if sec != 2 else 0.6)
                if sec == 2: M.pluck(m - 12, t0 + bb * beat + 0.01, 0.45)
        M.pad(up[1:4], t0, bar, 0.12 if sec != 2 else 0.2)
        if b % 8 == 7: M.gliss(57, 89, t0 + 1.2 * beat, 1.6 * beat, F, 0.42)
    M.render("Harp1_HeavenlyWaltz", acc_gain=0.35)

# ======================= 2. Morning Bakery (G major, 4/4, 100 BPM, cheerful) =======================
def song2():
    bpm = 100; beat = 60 / bpm; bar = 4 * beat; nb = 32
    M = Mix(nb * bar, 22); G = scale(7, "major")
    prog = [(43, [55, 59, 62, 67]), (40, [55, 59, 64, 67]), (36, [55, 60, 64, 67]), (38, [54, 57, 62, 66])]
    mel = [(0, 79), (1, 81), (1.5, 83), (2, 86), (3, 83), (4, 84), (5, 83), (5.5, 81), (6, 79), (7, 76),
           (8, 76), (9, 79), (9.5, 81), (10, 84), (11, 83), (12, 81), (13, 79), (14, 78), (15, 79)]
    for b in range(nb):
        t0 = b * bar; bass, up = prog[b % 4]; sec = b // 8
        for k in range(4): M.pizz(bass if k % 2 == 0 else bass + 7, t0 + k * beat, 0.55)
        pat = [0, 2, 1, 3, 2, 1, 3, 2]
        for j, i in enumerate(pat): M.pluck(up[i] + (12 if sec >= 2 and j % 2 else 0), t0 + j * beat / 2, 0.4 if j % 2 else 0.5)
        if sec in (1, 2, 3):
            for (bb, m) in mel:
                bt = (b % 4) * 4
                if bt <= bb < bt + 4: M.pluck(m, t0 + (bb - bt) * beat, 0.78)
        if sec == 2 and b % 2 == 0:
            for q in range(4): M.bell(up[q % 4] + 24, t0 + (q + 0.5) * beat, 0.18)
        M.pad(up, t0, bar, 0.08)
        if b % 8 == 7: M.gliss(62, 91, t0 + 2 * beat, 2 * beat, G, 0.4)
    M.render("Harp2_MorningBakery", acc_gain=0.45)

# ======================= 3. Cloud Lullaby (D major, 6/8, slow & dreamy) =======================
def song3():
    bpm = 66 * 3; e8 = 60 / bpm; bar = 6 * e8; nb = 32
    M = Mix(nb * bar, 33); D = scale(2, "major")
    chords = [(38, [50, 57, 62, 66, 69, 74]), (35, [47, 54, 59, 62, 66, 71]), (43, [50, 55, 59, 62, 67, 71]), (45, [49, 57, 61, 64, 69, 73])]
    mel = [[(0, 78, 3), (3, 76, 3)], [(0, 74, 6)], [(0, 79, 2), (2, 78, 1), (3, 76, 3)], [(0, 73, 3), (3, 76, 3)]]
    for b in range(nb):
        t0 = b * bar; bass, up = chords[b % 4]; sec = b // 8
        M.pluck(bass, t0, 0.6)
        for j in range(6): M.pluck(up[j], t0 + j * e8, 0.34 + 0.06 * (j == 0))
        if sec >= 1:
            for (bb, m, ln) in mel[b % 4]: M.pluck(m + (12 if sec == 2 else 0), t0 + bb * e8, 0.62)
        M.pad(up[1:4], t0, bar, 0.18, bright=1100)
        if b % 4 == 3: M.gliss(62, 93, t0 + 3 * e8, 3 * e8, D, 0.33, down=(b % 8 == 7))
    M.render("Harp3_CloudLullaby", acc_gain=0.4, wet=0.6)

# ======================= 4. Sky Garden (Bb lydian, 92 BPM, flowing 16ths + soft flute) =======================
def song4():
    bpm = 92; beat = 60 / bpm; bar = 4 * beat; nb = 32
    M = Mix(nb * bar, 44); B = scale(10, "lydian")
    chords = [(46, [58, 62, 65, 69, 72]), (48, [58, 62, 64, 69, 72]), (43, [58, 62, 65, 67, 70]), (41, [57, 60, 65, 69, 72])]
    fl = [[(0, 77, 1.5), (1.5, 76, 0.5), (2, 74, 2)], [(0, 72, 3), (3, 74, 1)], [(0, 74, 1), (1, 77, 1), (2, 81, 2)], [(0, 79, 4)]]
    for b in range(nb):
        t0 = b * bar; bass, up = chords[b % 4]; sec = b // 8
        M.pluck(bass, t0, 0.65); M.pluck(bass + 12, t0 + 2 * beat, 0.4)
        seq = up + [n + 12 for n in up[1:3]]; seq = seq + seq[-2:0:-1]
        for j in range(16): M.pluck(seq[j % len(seq)], t0 + j * beat / 4, 0.3 + 0.1 * (j % 4 == 0))
        if sec in (1, 3):
            for (bb, m, ln) in fl[b % 4]: M.flute(m, t0 + bb * beat, ln * beat, 0.12)
        if sec == 2:
            for (bb, m, ln) in fl[b % 4]: M.pluck(m + 12, t0 + bb * beat, 0.7)
        M.pad(up[:3], t0, bar, 0.08)
        if b % 8 == 7: M.gliss(58, 94, t0 + 2.5 * beat, 1.5 * beat, B, 0.38)
    M.render("Harp4_SkyGarden", acc_gain=0.5)

# ======================= 5. Sugar Fairy (E minor -> G major, 108 BPM, playful & a bit mysterious) =======================
def song5():
    bpm = 108; beat = 60 / bpm; bar = 4 * beat; nb = 32
    M = Mix(nb * bar, 55); Em = scale(4, "minor"); Gm = scale(7, "major")
    prog = [(40, [52, 55, 59, 64]), (36, [52, 55, 60, 64]), (43, [50, 55, 59, 62]), (35, [51, 54, 59, 63])]
    hook = [(0, 76), (0.5, 79), (1, 83), (1.5, 79), (2, 81), (2.5, 79), (3, 78), (3.5, 76)]
    for b in range(nb):
        t0 = b * bar; bass, up = prog[b % 4]; sec = b // 8
        if sec >= 2: bass, up = [(43, [55, 59, 62, 67]), (40, [55, 59, 64, 67]), (36, [55, 60, 64, 67]), (38, [54, 57, 62, 66])][b % 4]
        for k in range(4): M.pluck(bass + (12 if k % 2 else 0), t0 + k * beat, 0.5 if k % 2 == 0 else 0.35)
        for j in range(8):
            if j % 2: M.pluck(up[(j // 2) % 4] + 12, t0 + j * beat / 2, 0.3)
        if sec in (1, 3) or (sec == 2 and b % 2 == 0):
            for (bb, m) in hook: M.pluck(m + (0 if sec < 2 else -1 if m % 12 == 3 else 0), t0 + bb * beat, 0.7 if bb % 1 == 0 else 0.55)
        if sec >= 1 and b % 2 == 1:
            for q in range(3): M.bell(up[q] + 24, t0 + (q * 1.25 + 0.75) * beat, 0.15)
        M.pad(up[:3], t0, bar, 0.07, bright=1800)
        if b % 8 == 7: M.gliss(59, 88, t0 + 2 * beat, 2 * beat, Gm if sec >= 2 else Em, 0.4)
    M.render("Harp5_SugarFairy", acc_gain=0.5)

for i, fn in enumerate([song1, song2, song3, song4, song5], 1):
    if len(sys.argv) > 1 and str(i) not in sys.argv[1:]: continue
    fn()
