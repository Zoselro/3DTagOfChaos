# §93-8b (60 s, two variants) HeavenOfBakery BGM — HarpFull3_TwinHands opening + HarpFull2_Cascade (short low intro) + fermata ending.
# harp8: harp7 + env NOB=1 drops the 2-bar low-only intro (B) so the glissando lands straight on the high cascades; env TOTAL sets the length
# Same Karplus-Strong harp as harp2/harp4 so the joins share tone, room and tuning.
#  A  0.0 - 7.3 s  TwinHands bars 1-2 (low hand asks, high hand answers), moved F -> G major (Cascade's key), 66 BPM
#     + rising G-major glissando on the last beat into Cascade
#  B  7.3 -13.0 s  Cascade low ostinato, 2 bars (was 8 bars / ~23 s), 84 BPM
#  C 13.0 -81.6 s  Cascade from the entry of the high cascades (original bar 9 = 22.9 s) to the end, 84 BPM
#  D 81.6 - end    fermata: last bar slows (ritardando), then a wide E minor(add9) chord rolled and left to ring
import sys, os, importlib.util, wave, subprocess
import numpy as np
from scipy.signal import butter, sosfilt
D = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("h2", os.path.join(D, "harp2.py")); h2 = importlib.util.module_from_spec(spec)
sys_argv = sys.argv; sys.argv = [sys.argv[0], "none"]; spec.loader.exec_module(h2); sys.argv = sys_argv
Mix, scale, SR = h2.Mix, h2.scale, h2.SR

def roll(M, notes, at, vel, spread=0.03):
    for i, n in enumerate(sorted(notes)): M.pluck(n, at + i * spread, vel * (1.0 if i == 0 else 0.85))

def finish(name):
    # harp4.finish 와 같은 EQ(웅웅거림 조금 줄이고 튕김 소리 살림) — 반복 이음새를 지키려고 3번 이어 붙여 거른 뒤 가운데 → −18 LUFS
    w = wave.open(os.path.join(D, name + "_raw.wav")); x = np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, 2).T / 32768.0
    L = x.shape[1]; y = []
    for c in x:
        t = np.tile(c, 3)
        t = sosfilt(butter(2, 40, "high", fs=SR, output="sos"), t)
        t = t - 0.25 * sosfilt(butter(2, 130, "low", fs=SR, output="sos"), t)
        t = t + 0.7 * sosfilt(butter(2, [1500, 6000], "band", fs=SR, output="sos"), t)
        y.append(t[L:2 * L])
    y = np.array(y); y /= np.max(np.abs(y)) + 1e-9; y *= 0.85
    eq = os.path.join(D, name + "_eq.wav")
    with wave.open(eq, "wb") as o: o.setnchannels(2); o.setsampwidth(2); o.setframerate(SR); o.writeframes((y.T * 32767).astype("<i2").tobytes())
    r = subprocess.run(["ffmpeg", "-hide_banner", "-i", eq, "-af", "loudnorm=print_format=json", "-f", "null", "-"], capture_output=True, text=True)
    I = float(r.stderr.split('"input_i" : "')[1].split('"')[0])
    subprocess.run(["ffmpeg", "-hide_banner", "-y", "-i", eq, "-af", "volume=%.2fdB" % (-18 - I), os.path.join(D, name + ".wav")], capture_output=True)
    print(name, "%.1f s" % (L / SR))

T = 2  # TwinHands F -> G major (+2 semitones)
# usage: harp7.py NAME barsA bpmA "c-bars" ; total is fixed at 60 s (fermata hold fills the rest)
NAME = sys.argv[1]; nA = int(sys.argv[2]); bpmA = float(sys.argv[3]); main_bars = [int(v) for v in sys.argv[4].split(",")]
TOTAL = float(os.environ.get("TOTAL", "60"))
bA = 60 / bpmA; barA = 4 * bA; lenA = nA * barA
bC = 60 / 84; barC = 4 * bC
lenB = (float(os.environ.get("GAP", "0")) if os.environ.get("NOB") else 2 * barC)   # env GAP: rest (s) between TwinHands and Cascade when NOB=1
lenC = len(main_bars) * barC
rit = [1.0, 1.06, 1.13, 1.22, 1.33, 1.47, 1.64, 1.85]
lenRit = sum(r * bC / 2 for r in rit)
hold = TOTAL - (lenA + lenB + lenC + lenRit)
assert hold > 7.5, hold
M = Mix(TOTAL, 667)

# ---- A: TwinHands (original harp4.t3 bars, +2 to G major): low hand asks, high hand answers
chT = [(29, [53, 57, 60]), (34, [53, 58, 62]), (36, [52, 55, 60]), (29, [53, 57, 60])]
lowq = [(0, 41), (1, 45), (2, 48), (3, 46)]; lowq2 = [(0, 46), (1, 45), (2, 43), (3, 41)]
hia = [(0, 84), (0.5, 81), (1, 79), (2, 77), (3, 81)]; hia2 = [(0, 82), (1, 81), (1.5, 79), (2, 77), (3, 76)]
for k in range(nA):
    kk = (k % 2) if os.environ.get("REPA") else k   # env REPA=1: the 2-bar TwinHands phrase is played again note for note
    t0 = k * barA; bass, mid = chT[kk % 4]
    M.pluck(bass + T, t0, 0.85)
    roll(M, [n + T for n in mid], t0 + 1 * bA, 0.32); roll(M, [n + T for n in mid], t0 + 3 * bA, 0.28)
    if kk % 2 == 0:
        for (bb, m) in (lowq if kk % 4 == 0 else lowq2): M.pluck(m + T, t0 + bb * bA, 0.78)
    else:
        for (bb, m) in (hia if kk % 4 == 1 else hia2): M.pluck(m + T, t0 + bb * bA, 0.62)
G = scale(7, "major")
# env FERM=1: fermata on the last beat of TwinHands — the beat-4 G major(maj7) chord is held for GAP extra seconds
# (low G + rolled chord a little stronger, then a very soft bisbigliando on the top F#/D that fades) before Cascade comes in
if os.environ.get("FERM"):
    tf = lenA - bA; held = bA + lenB
    M.pluck(31, tf, 0.7); M.pluck(43, tf + 0.02, 0.45)
    roll(M, [55, 59, 62, 66, 71], tf + 0.05, 0.36, spread=0.07)
    nb = int((held - 0.6) / 0.11)
    for i in range(nb):
        M.pluck((78, 74)[i % 2], tf + 0.45 + i * 0.11, 0.17 * (1 - i / nb) ** 1.5 + 0.02)
if not os.environ.get("NOGL"): M.gliss(55, 91, lenA - 0.95, 0.9, G, vel=0.42)   # env NOGL=1: no glissando, TwinHands goes straight into Cascade
# ---- Cascade chords (E minor -> G major), same as harp4.t2
ch = [(28, [76, 79, 83, 88]), (24, [76, 79, 84, 88]), (31, [74, 79, 83, 86]), (35, [75, 78, 83, 87]),
      (28, [76, 79, 83, 88]), (33, [76, 81, 84, 88]), (26, [74, 78, 81, 86]), (35, [75, 78, 81, 87])]

def cascade_bar(k, t0, beat, steps=None):
    bass, hi = ch[k % 8]; sec = k // 8
    # 8th-note low ostinato (optionally stretched)
    times = [t0 + j * beat / 2 for j in range(8)] if steps is None else list(t0 + np.concatenate([[0], np.cumsum(steps[:-1])]))
    for j in range(8): M.pluck(bass + (12 if j % 2 else 0) + (7 if j in (3, 7) else 0), times[j], 0.62 if j % 2 == 0 else 0.42)
    if sec in (1, 2, 3):
        seq = sorted(hi, reverse=True) + [n - 12 for n in sorted(hi, reverse=True)]
        for j in range(16):
            tj = t0 + j * beat / 4 if steps is None else times[j // 2] + (j % 2) * steps[j // 2] / 2
            M.pluck(seq[j % 8], tj, 0.45 - 0.015 * (j % 8))
    if sec == 2:
        for q in range(2): roll(M, [bass + 12, bass + 19, bass + 24], t0 + q * 2 * beat, 0.55)

# ---- B: short low intro (2 bars of section 0)
for i in range(0 if os.environ.get("NOB") else 2): cascade_bar(i, lenA + i * barC, bC)
# ---- C: from the cascade entry
tC = lenA + lenB
for i, k in enumerate(main_bars): cascade_bar(k, tC + i * barC, bC)
# ---- D: ritardando last bar (B7) + fermata chord
tR = tC + lenC
steps = [r * bC / 2 for r in rit]
cascade_bar(31, tR, bC, steps)
tF = tR + lenRit + 0.15
final = [28, 40, 47, 52, 55, 59, 64, 66, 67, 71, 76, 78, 83]      # E minor(add9) over three octaves
for i, n in enumerate(final): M.pluck(n, tF + i * 0.11, 0.62 if i < 3 else 0.5 - 0.012 * i)
M.pluck(88, tF + 2.2, 0.32); M.pluck(90, tF + 3.4, 0.24)              # 높은 E·F# 반짝임이 울림 위로
# 페르마타를 길게: 굴린 화음 뒤 위 성부를 아주 여리게 떨어(비스비글리안도) 5초 동안 점점 작아지게 머문다, 낮은 E 한 번 더
bis = [64, 67, 71, 76, 71, 67]
nb_ = int(5.2 / 0.085)
for i in range(nb_):
    f = i / nb_
    M.pluck(bis[i % len(bis)], tF + 1.4 + i * 0.085, 0.30 * (1 - f) ** 1.6 + 0.04)
M.pluck(28, tF + 2.8, 0.42); M.pluck(40, tF + 2.82, 0.3)
M.render(NAME, acc_gain=0.0, wet=0.55)
finish(NAME)
print("sections: A %.1f  B %.1f  C %.1f  rit %.1f  fermata at %.1f  hold %.1f  total %.1f s" % (lenA, lenB, lenC, lenRit, tF, hold, TOTAL))
