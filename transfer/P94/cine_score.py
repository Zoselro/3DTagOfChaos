# §94 TagOfChaos 90 s cinematic score + sound effects (storyboard doc, music table)
#  0-10  harp TwinHands (G major) -> fermata as the door shuts (9.7 s)
# 10-28  chase: low drums + pizzicato E minor ostinato, 120 BPM (beat 0.5 s); hits on dash 19.3, balloon 22.3, flash 23.55 (drums drop out), grab 26.1
# 28-38  rising harp glissando into the rocket launch (31 s), then air
# 38-50  dark strings drone + low choir; witch burst 47.0 -> 0.5 s silence
# 50-70  climax: big drums + brass stabs; giant 50.5, stomp 55.1, collapse 58.3, montage 61-65, sky-island chase 65-70
# 70-90  harp Cascade, bright G major -> fermata, logo at 86
# Game sound effects (pulled from the Unity project) are laid on the same timeline.
import sys, os, importlib.util, wave, subprocess
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve, resample_poly
D = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("h2", os.path.join(D, "harp2.py")); h2 = importlib.util.module_from_spec(spec)
argv = sys.argv; sys.argv = [argv[0], "none"]; spec.loader.exec_module(h2); sys.argv = argv
Mix, scale, SR, mf = h2.Mix, h2.scale, h2.SR, h2.mf
SFX = sys.argv[1]; OUT = sys.argv[2]
T = 90.0; N = int(T * SR) + int(6 * SR)
M = Mix(T, 94)
rng = np.random.default_rng(94)
drums = np.zeros((2, N)); brass = np.zeros((2, N)); choir = np.zeros((2, N)); sfx = np.zeros((2, N))

def put(buf, x, at, pan=0.0, gain=1.0):
    s = int(round(at * SR))
    if s >= buf.shape[1] or len(x) == 0: return
    if x.ndim == 1:
        e = min(buf.shape[1], s + len(x)); gl = np.cos((pan + 1) * np.pi / 4); gr = np.sin((pan + 1) * np.pi / 4)
        buf[0, s:e] += x[:e - s] * gl * gain; buf[1, s:e] += x[:e - s] * gr * gain
    else:
        e = min(buf.shape[1], s + x.shape[1]); buf[:, s:e] += x[:, :e - s] * gain

def roll(notes, at, vel, spread=0.035):
    for i, n in enumerate(sorted(notes)): M.pluck(n, at + i * spread, vel * (1.0 if i == 0 else 0.85))

# ---------------- instruments (numpy)
def taiko(at, gain=1.0, f0=70):
    n = int(1.4 * SR); t = np.arange(n) / SR
    body = np.sin(2 * np.pi * (f0 * t + 30 * (1 - np.exp(-t / 0.04)) * 0.04)) * np.exp(-t / 0.35)
    skin = sosfilt(butter(2, [150, 900], "band", fs=SR, output="sos"), rng.standard_normal(n)) * np.exp(-t / 0.05)
    put(drums, (body + 0.35 * skin) * (1 - np.exp(-t / 0.002)), at, rng.uniform(-0.2, 0.2), gain)

def tom(at, gain=0.5, f0=130):
    n = int(0.5 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f0 * t * (1 + 0.3 * np.exp(-t / 0.03))) * np.exp(-t / 0.15)
    x += sosfilt(butter(2, [300, 3000], "band", fs=SR, output="sos"), rng.standard_normal(n)) * np.exp(-t / 0.03) * 0.3
    put(drums, x, at, rng.uniform(-0.5, 0.5), gain)

def shaker(at, gain=0.12):
    n = int(0.12 * SR); t = np.arange(n) / SR
    x = sosfilt(butter(2, 5000, "high", fs=SR, output="sos"), rng.standard_normal(n)) * np.exp(-t / 0.03)
    put(drums, x, at, 0.4, gain)

def boom(at, gain=1.0, length=3.0):
    n = int(length * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * 42 * t * (1 + 0.5 * np.exp(-t / 0.08))) * np.exp(-t / 0.9)
    x += sosfilt(butter(2, 220, "low", fs=SR, output="sos"), rng.standard_normal(n)) * np.exp(-t / 0.6) * 0.6
    put(drums, x * (1 - np.exp(-t / 0.003)), at, 0, gain)

def saw(f, t, detune=(0.0,)):
    x = np.zeros_like(t)
    for d in detune:
        ph = (f * 2 ** (d / 12) * t + rng.uniform()) % 1.0
        x += 2 * ph - 1
    return x / len(detune)

def brass_chord(notes, at, length, gain=0.35):
    n = int((length + 0.6) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for m in notes: x += saw(mf(m), t, (-0.08, 0.0, 0.09))
    env = np.minimum(1, t / 0.05) * np.where(t < length, 1 - 0.35 * np.minimum(1, t / length), 0.65 * np.exp(-(t - length) / 0.18))
    cut = 600 + 3500 * np.exp(-t / 0.25)          # bright attack, darker sustain (block filtered)
    y = np.zeros(n); B = 1024
    for s in range(0, n, B):
        y[s:s + B] = sosfilt(butter(2, float(cut[s]), "low", fs=SR, output="sos"), x[max(0, s - 256):s + B])[-len(x[s:s + B]):]
    put(brass, y * env / len(notes), at, rng.uniform(-0.25, 0.25), gain)

def strings(notes, at, length, gain=0.3, bright=1800, attack=1.2):
    n = int((length + 1.5) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for m in notes:
        vib = 1 + 0.003 * np.sin(2 * np.pi * 5.0 * t + rng.uniform(0, 6))
        for d in (-0.07, 0.0, 0.06):
            ph = np.cumsum(mf(m) * 2 ** (d / 12) * vib) / SR
            x += 2 * (ph % 1.0) - 1
    x = sosfilt(butter(2, bright, "low", fs=SR, output="sos"), x)
    env = np.minimum(1, t / attack) * np.where(t < length, 1.0, np.exp(-(t - length) / 0.6))
    put(choir, x * env / (3 * len(notes)), at, rng.uniform(-0.3, 0.3), gain)

def voices(notes, at, length, gain=0.25):
    # "ah" choir: saw through two formant bands (700 Hz, 1150 Hz)
    n = int((length + 1.5) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for m in notes:
        vib = 1 + 0.005 * np.sin(2 * np.pi * 5.4 * t + rng.uniform(0, 6))
        for d in (-0.1, 0.0, 0.11):
            ph = np.cumsum(mf(m) * 2 ** (d / 12) * vib) / SR
            x += 2 * (ph % 1.0) - 1
    y = sosfilt(butter(2, [550, 850], "band", fs=SR, output="sos"), x) + 0.6 * sosfilt(butter(2, [1000, 1300], "band", fs=SR, output="sos"), x)
    env = np.minimum(1, t / 1.5) * np.where(t < length, 1.0, np.exp(-(t - length) / 0.8))
    put(choir, y * env / (3 * len(notes)), at, rng.uniform(-0.3, 0.3), gain)

def riser(at, length, gain=0.25, f0=300, f1=4000):
    n = int(length * SR); t = np.arange(n) / SR
    x = rng.standard_normal(n); y = np.zeros(n); B = 2048
    for s in range(0, n, B):
        f = f0 * (f1 / f0) ** (s / n)
        y[s:s + B] = sosfilt(butter(2, [f * 0.7, f * 1.3], "band", fs=SR, output="sos"), x[s:s + B])
    put(drums, y * (t / length) ** 2, at, 0, gain)

# ---------------- score
G = scale(7, "major"); Em = scale(4, "minor")
Tw = 2
bA = 60 / 66; barA = 4 * bA
chT = [(29, [53, 57, 60]), (34, [53, 58, 62])]
lowq = [(0, 41), (1, 45), (2, 48), (3, 46)]; hia = [(0, 84), (0.5, 81), (1, 79), (2, 77), (3, 81)]
for k in range(2):
    t0 = 0.6 + k * barA; bass, mid = chT[k]
    M.pluck(bass + Tw, t0, 0.85)
    roll([n + Tw for n in mid], t0 + bA, 0.32); roll([n + Tw for n in mid], t0 + 3 * bA, 0.28)
    for (bb, m) in (lowq if k == 0 else hia): M.pluck(m + Tw, t0 + bb * bA, 0.78 if k == 0 else 0.62)
# fermata as the door closes
roll([31, 43, 55, 59, 62, 67, 71], 8.75, 0.55, spread=0.09)
for i in range(10): M.pluck((74, 71)[i % 2], 9.3 + i * 0.1, 0.16 * (1 - i / 10) + 0.03)
M.pad([55, 59, 62], 0.6, 9.0, 0.5, bright=1100)

# chase 10-28
beat = 0.5
M.pad([40, 47], 10.0, 18.0, 0.55, bright=600)
for i in range(int((28 - 10) / (beat / 2))):
    t = 10 + i * beat / 2
    if 23.55 <= t < 24.4: continue                       # flash: everything drops out
    if i % 2 == 0: M.pizz([40, 47, 52, 55, 52, 47, 43, 47][(i // 2) % 8], t, 0.5)
    if i % 4 == 0 and t >= 12: taiko(t, 0.55 + 0.25 * (t - 12) / 16, 65)
    if i % 4 == 2 and t >= 16: tom(t, 0.35)
    if t >= 14: shaker(t, 0.06 + 0.05 * (i % 2))
taiko(10.0, 1.0, 55); boom(10.05, 0.7, 2.0)                # seeker door
strings([64, 70], 16.0, 3.0, 0.22, bright=2500)            # tension cluster as the chase starts
boom(19.3, 0.9, 1.5); brass_chord([40, 47, 52], 19.3, 0.6, 0.45)
brass_chord([43, 50, 55], 22.3, 0.4, 0.35)
M.bell(96, 23.55, 0.5); M.bell(91, 23.6, 0.35)
taiko(24.4, 0.9, 60)
boom(26.1, 1.0, 1.8); brass_chord([35, 42, 47], 26.1, 1.2, 0.45)
# rocket 28-38
M.pad([52, 59, 64], 28.0, 3.0, 0.45, bright=900)
M.gliss(43, 91, 29.3, 1.7, G, vel=0.5)
roll([43, 55, 62, 67, 71, 74, 79], 31.0, 0.6, spread=0.05)
M.pad([67, 71, 74, 79], 31.2, 6.0, 0.35, bright=2600)
for i, n in enumerate([79, 83, 86, 91, 86, 83]): M.pluck(n, 33.5 + i * 0.6, 0.25)
# witch 38-50
strings([28, 40, 46], 38.0, 9.0, 0.45, bright=700, attack=2.5)
voices([52, 55, 58], 39.5, 7.3, 0.55)
for t in (40.0, 42.0, 44.0): taiko(t, 0.6, 45)
boom(44.8, 0.8, 2.0); brass_chord([28, 35, 40, 46], 44.8, 2.0, 0.4)
riser(45.0, 2.0, 0.22, 200, 3000)
boom(47.0, 1.1, 2.5)
# silence 47.2-47.7, then the giant 50-70
strings([28, 35, 40], 48.0, 2.5, 0.3, bright=500, attack=1.5)
progE = [(50.5, [28, 40, 47, 52]), (54.3, [24, 36, 43, 48]), (58.3, [26, 38, 45, 50]), (62.3, [23, 35, 42, 47]), (66.0, [28, 40, 47, 52])]
for (t0, ch) in progE: brass_chord([n + 12 for n in ch], t0, 3.2, 0.55)
voices([52, 55, 59, 64], 50.5, 19.0, 0.45)
for t in (50.5, 55.1, 58.3, 61.2, 62.3): boom(t, 1.0, 2.5)
beat = 0.5
for i in range(int((70 - 51.5) / (beat / 2))):
    t = 51.5 + i * beat / 2
    if i % 2 == 0: taiko(t, 0.5 + (0.3 if i % 4 == 0 else 0), 62)
    if i % 4 == 3: tom(t, 0.4, 160)
    if t > 63: shaker(t, 0.08)
    if i % 2 == 0 and t > 56: M.pizz([28, 35, 40, 35][(i // 2) % 4] + 12, t, 0.45)
riser(67.0, 3.4, 0.3, 300, 6000)
# escape 70-90: harp Cascade bright, G major
ch = [(31, [74, 79, 83, 86]), (24, [76, 79, 84, 88]), (26, [74, 78, 81, 86]), (31, [74, 79, 83, 86]),
      (28, [76, 79, 83, 88]), (24, [76, 79, 84, 88]), (26, [74, 78, 81, 86]), (31, [74, 79, 83, 86])]
bC = 60 / 84; barC = 4 * bC
roll([31, 43, 50, 55, 59, 62, 67], 70.6, 0.7, spread=0.05)
M.gliss(55, 91, 71.0, 1.4, G, vel=0.5)
t0 = 72.4; k = 0
while t0 + barC <= 86.2:
    bass, hi = ch[k % 8]
    for j in range(8): M.pluck(bass + (12 if j % 2 else 0) + (7 if j in (3, 7) else 0), t0 + j * bC / 2, 0.6 if j % 2 == 0 else 0.4)
    seq = sorted(hi, reverse=True) + [n - 12 for n in sorted(hi, reverse=True)]
    for j in range(16): M.pluck(seq[j % 8], t0 + j * bC / 4, 0.42 - 0.015 * (j % 8))
    M.pad([bass + 24, bass + 31, bass + 36], t0, barC, 0.3, bright=1600)
    t0 += barC; k += 1
M.bell(91, 77.4, 0.4); M.bell(95, 77.6, 0.3); M.bell(98, 77.8, 0.25)
# final fermata on G major(add9), logo 86-90
final = [31, 43, 50, 55, 59, 62, 67, 69, 71, 74, 79, 83]
for i, n in enumerate(final): M.pluck(n, t0 + 0.1 + i * 0.1, 0.6 if i < 3 else 0.45)
for i in range(36): M.pluck((74, 79, 83)[i % 3], t0 + 1.4 + i * 0.09, 0.22 * (1 - i / 36) + 0.03)
M.pad([55, 59, 62, 67], t0, 90 - t0, 0.45, bright=1500)

# ---------------- render music (reverb, no loop wrap)
music = M.harp + M.acc * 0.55
music = music[:, :N] if music.shape[1] >= N else np.pad(music, ((0, 0), (0, N - music.shape[1])))
music = music + drums * 0.9 + brass * 0.8 + choir * 0.9
ir_n = int(3.0 * SR); tt = np.arange(ir_n) / SR; r2 = np.random.default_rng(7)
wet = []
for c in range(2):
    r = sosfilt(butter(2, 4500, "low", fs=SR, output="sos"), r2.standard_normal(ir_n)) * np.exp(-tt / 0.7) * (1 - np.exp(-tt / 0.015))
    r[:int(0.015 * SR)] = 0; r /= np.sqrt(np.sum(r ** 2))
    wet.append(fftconvolve(music[c], r)[:N])
music = music * 0.85 + np.stack(wet) * 0.42

# ---------------- sound effects from the game
def load(name):
    w = wave.open(os.path.join(SFX, name + ".wav")); ch_ = w.getnchannels(); sr = w.getframerate(); sw = w.getsampwidth()
    raw = w.readframes(w.getnframes())
    x = np.frombuffer(raw, "<i2" if sw == 2 else "<i4").astype(np.float64) / (32768.0 if sw == 2 else 2 ** 31)
    x = x.reshape(-1, ch_).T
    if sr != SR: x = np.stack([resample_poly(c, SR, sr) for c in x])
    if x.shape[0] == 1: x = np.vstack([x, x])
    return x

cues = [("ChestOpen", 6.0, 0.5), ("DoorClose", 9.7, 0.6), ("DoorOpen", 10.2, 0.7), ("MonsterStep_1", 11.0, 0.4), ("MonsterStep_1", 11.8, 0.4),
        ("HeartBeat", 13.5, 0.6), ("HeartBeat", 14.5, 0.6), ("MonsterDash", 19.25, 0.9), ("CookieDodge", 19.55, 0.7),
        ("BalloonThrow", 21.5, 0.7), ("BalloonSplash", 22.3, 0.9), ("FlashBang", 23.5, 0.9), ("MonsterGrab", 26.05, 0.9),
        ("RocketHatch", 29.9, 0.7), ("RocketIgnite", 30.6, 0.9), ("RocketLiftoff", 31.0, 1.0),
        ("WitchAppear", 38.3, 1.0), ("WitchStep_1", 41.5, 0.6), ("WitchSlam", 45.6, 0.9), ("WitchShatter", 47.0, 1.0),
        ("CollapseBuilding", 50.5, 0.9), ("WitchSlam", 55.1, 0.8), ("CollapseBuilding", 58.3, 1.0), ("BreakWood", 61.2, 0.8), ("BreakCandy", 62.3, 0.8),
        ("CookieJump", 70.9, 0.7), ("GliderOpen", 72.3, 0.8), ("PortalFlash", 77.4, 0.8), ("EscapeSuccessSelf", 86.0, 0.6)]
for (name, at, g) in cues:
    try: put(sfx, load(name), at, 0, g)
    except Exception as e: print("skip", name, e)
# wind bed
n = N; t = np.arange(n) / SR
wind = sosfilt(butter(2, [200, 900], "band", fs=SR, output="sos"), rng.standard_normal(n)) * (0.5 + 0.5 * np.sin(2 * np.pi * t / 7.0))
wmask = np.clip(1 - t / 6, 0, 1) * 0.6 + np.clip((t - 34) / 1, 0, 1) * np.clip((38 - t) / 1, 0, 1) * 0.8 + np.clip((t - 71) / 1, 0, 1) * 0.5
sfx += np.stack([wind * wmask, np.roll(wind, 999) * wmask]) * 0.08

# duck music a little under the big hits, silence after the witch burst
duck = np.ones(N)
for (name, at, g) in cues:
    if g >= 0.9:
        s = int(at * SR); e = min(N, s + int(1.2 * SR)); duck[s:e] = np.minimum(duck[s:e], 0.65 + 0.35 * np.linspace(0, 1, e - s))
s0, s1 = int(47.25 * SR), int(47.75 * SR); duck[s0:s1] *= np.linspace(0.15, 0.4, s1 - s0)
music *= duck
end = int(T * SR)
fadeN = int(1.5 * SR); music[:, end - fadeN:end] *= np.linspace(1, 0, fadeN); sfx[:, end - fadeN:end] *= np.linspace(1, 0, fadeN)
music = music[:, :end]; sfx = sfx[:, :end]
music /= np.max(np.abs(music)) + 1e-9
mixed = music * 0.75 + sfx * 0.9
mixed /= np.max(np.abs(mixed)) + 1e-9; mixed *= 0.9

def write(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1).T * 32767).astype("<i2").tobytes())
write(OUT + "_music_raw.wav", music * 0.9)
write(OUT + "_mix_raw.wav", mixed)
for tag in ("music", "mix"):
    src = OUT + "_%s_raw.wav" % tag
    r = subprocess.run(["ffmpeg", "-hide_banner", "-i", src, "-af", "loudnorm=print_format=json", "-f", "null", "-"], capture_output=True, text=True)
    I = float(r.stderr.split('"input_i" : "')[1].split('"')[0])
    subprocess.run(["ffmpeg", "-hide_banner", "-y", "-i", src, "-af", "volume=%.2fdB,alimiter=limit=0.95" % (-14 - I), OUT + "_%s.wav" % tag], capture_output=True)
    print(tag, "LUFS in %.1f" % I)
