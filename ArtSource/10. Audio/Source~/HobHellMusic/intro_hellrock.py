# Builds BakeryHellRock = new hell intro (3.5 bars) + the guitar part of the original file.
# Supersedes trim_hellrock.py (which only cut the heaven harp intro). numpy + ffmpeg + git only.
#
# Source: the untrimmed file at commit SOURCE_COMMIT. The guitar part starts at its sample
# ATTACK_SAMPLE (9.700 s, G power chord / crash downbeat, measured in trim_hellrock.py).
# Riff tempo from its onsets: eighth 0.35692 s (11.833 s .. 21.113 s = 26 eighths) -> 84.05 BPM,
# bar 2.8554 s. Intro = 3 bars + 2-beat pickup = 3.5 bars = 9.994 s (closest bar-grid length to
# the 9.70 s that was cut), so its bar lines fall at 1.43 / 4.28 / 7.14 s and the riff downbeat
# lands exactly at INTRO samples.
#
# Intro layers (no heaven harp, melody or harmony):
#   0 s ..      overheated-oven drone E1 E2 B2 + hot wind (same palette as hell ambience F),
#               starts under the fermata at the end of the file, so the loop seam is continuous
#   1.43, 4.28  distant low bell on E (bar lines)
#   3.0 s ..    distorted guitar feedback swell on G (the riff's first chord), vibrato growing
#   7.14 s ..   last bar: palm-muted E eighths (crescendo) then a 16th tom fill on beats 3-4,
#               reversed cymbal (synth + high band of the real downbeat reversed) into the hit
# The riff part keeps its original samples and gain; intro tails (drone, bell, toms) overlap
# its first second and fade out under it.
#
# Usage: python3 intro_hellrock.py [--preview out.mp3]
import numpy as np, subprocess, os, sys, wave, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen
from gen import SR, mf, string, strum, amp, efilt, chain, G_hp, G_lp, G_bp, G_pk, room_ir, kick, tom, cymbal, rms

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..'))
ASSET = 'TagOfChaos/Assets/10. Audio/BGM/BakeryHellRock.ogg'
SOURCE_COMMIT = '986084cb'
ATTACK_SAMPLE = 427770
EIGHTH = 0.35692
BAR = 8 * EIGHTH
INTRO = int(round(3.5 * BAR * SR))          # samples before the riff downbeat
PRE = int(3.0 * SR)                          # drone starts this long before the end of the file
TAIL = int(2.0 * SR)                         # intro tails allowed to overlap the riff
CAB = chain(G_hp(80, 2), G_pk(120, 3, 0.5), G_pk(500, -3, 0.9), G_pk(2200, 2.5, 0.7), G_lp(3900, 4), G_lp(7000, 4))

def decode(data):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', 'pipe:0', '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'],
                       input=data, capture_output=True, check=True)
    return np.frombuffer(r.stdout, '<f4').reshape(-1, 2).T.astype(np.float64)

def conv(x, ir):
    n = len(x) + len(ir) - 1; m = 1 << int(np.ceil(np.log2(n)))
    return np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)[:len(x)]

def put(buf, sig, at):
    at = int(at); a = max(0, at); b = min(len(buf), at + len(sig))
    if b > a: buf[a:b] += sig[a - at:b - at]

def build(orig, riff=None):
    """riff: optional replacement for the guitar part (same length/alignment as orig[:, ATTACK_SAMPLE:]);
    the intro itself is always derived from orig, so it stays identical."""
    r = np.random.default_rng(909)
    rr = rms(orig[:, ATTACK_SAMPLE:ATTACK_SAMPLE + int(4 * SR)])  # riff loudness reference
    if riff is None: riff = orig[:, ATTACK_SAMPLE:]
    db = lambda d: rr * 10 ** (d / 20)
    L = INTRO + TAIL; T0 = PRE                                    # intro buffer starts PRE before 0 s
    n = T0 + L; t = (np.arange(n) - T0) / SR                      # t = 0 at the start of the file
    beat = EIGHTH * 2

    # oven drone + hot wind (continuous from -PRE to INTRO+TAIL)
    env = np.interp(t, [-3.0, 0.0, 4.0, INTRO / SR, INTRO / SR + 1.5, L / SR], [0.0, 0.25, 0.55, 1.0, 0.25, 0.0])
    drone = sum(a * np.sin(2 * np.pi * mf(m) * (1 + 0.0007 * k) * t + k) for k, (m, a) in enumerate(((28, 1.0), (40, 0.55), (47, 0.3), (40, 0.25))))
    drone *= 0.85 + 0.15 * np.sin(2 * np.pi * 0.37 * t)
    wind = efilt(r.standard_normal(n), chain(G_hp(160, 2), G_lp(900, 2))) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.21 * t + 1.0))
    bed = (drone / rms(drone) + 0.35 * wind / rms(wind)) * env
    bed = np.stack([bed, np.roll(bed, 300)]) * db(-13) / rms(bed[env > 0.9])

    # distant low bells on the bar lines
    bells = np.zeros(n)
    for bt in (INTRO / SR - 3 * BAR, INTRO / SR - 2 * BAR):
        b1, b2 = gen.ding(r, mf(40), 3.5), gen.ding(r, mf(52) * 1.003, 2.0)
        bl = b1.copy(); bl[:len(b2)] += 0.5 * b2
        put(bells, bl, T0 + bt * SR)
    hall = [room_ir(np.random.default_rng(31 + i), 3.5, 4.0, 120, 3500, 0.05) for i in range(2)]
    bells = np.stack([0.4 * bells + conv(bells, hall[i]) for i in range(2)])
    bells *= db(-15) / rms(bells[:, T0:T0 + INTRO])

    # guitar feedback swell on G + palm-muted E count-in (same chain -> one amp)
    g = np.zeros(n)
    fs, fe = T0 + int(3.0 * SR), T0 + INTRO
    tt = np.arange(fe - fs) / SR; dur = tt[-1]
    vibr = 0.004 * np.clip((tt - 2.5) / 2, 0, 1) * np.sin(2 * np.pi * 5.2 * tt)
    ph = 2 * np.pi * np.cumsum(mf(55) * (1 + vibr)) / SR
    sw = (np.clip(tt / dur, 0, 1) ** 1.8) * np.minimum(1, (dur - tt) / 0.02)
    g[fs:fe] += 0.5 * sw * (np.sin(ph) + 0.5 * np.sin(2 * ph))
    last = INTRO / SR - BAR
    for k in range(4):                                            # beats 1-2 of the last bar: E chugs
        sig = strum(r, [40, 47], EIGHTH * 0.8, gap=0.003, t60=0.18, bright=0.35, pick=0.2, rel=0.01, vel=0.5 + 0.15 * k)
        put(g, sig, T0 + (last + k * EIGHTH) * SR)
    gl = amp(g, 8, 0.3, 140, 3.0, CAB)
    gl[T0 + INTRO + int(0.03 * SR):] = 0                          # guitar intro stops at the downbeat
    fade = np.ones(n); a0 = T0 + INTRO; fade[a0:a0 + int(0.03 * SR)] = np.linspace(1, 0, int(0.03 * SR)); fade[a0 + int(0.03 * SR):] = 0
    gl *= fade
    gl = np.stack([gl, np.roll(gl, 200)]) * db(-7) / rms(gl[T0 + INTRO - int(BAR * SR):T0 + INTRO])

    # tom fill (16ths on beats 3-4 of the last bar) + kick on beat 3
    dr = np.zeros(n)
    for i, f in enumerate((180, 180, 150, 150, 120, 120, 92, 92)):
        put(dr, tom(r, f, 0.35) * (0.55 + 0.06 * i), T0 + (last + 2 * beat + i * EIGHTH / 2) * SR)
    put(dr, kick(r, 130, 46, 0.035, 0.3), T0 + (last + 2 * beat) * SR)
    room = [room_ir(np.random.default_rng(41 + i), 1.2) for i in range(2)]
    dr = np.stack([dr + 0.35 * conv(dr, room[i]) * rms(dr) / rms(conv(dr, room[i])) for i in range(2)])
    dr *= db(-4) / rms(dr[:, T0 + INTRO - int(beat * 2 * SR):T0 + INTRO])

    # reversed cymbal into the downbeat: synth crash + high band of the real downbeat, reversed
    rl = int(BAR * SR)
    real = np.stack([efilt(orig[c, ATTACK_SAMPLE:ATTACK_SAMPLE + rl], G_hp(4500, 3))[::-1] for c in range(2)])
    syn = cymbal(r, 1.6, 3000, 1.3)[:rl]; syn = np.pad(syn, (0, rl - len(syn)))[::-1]
    rev = real / rms(real) + 0.7 * np.stack([syn, syn]) / rms(syn)
    rev *= np.linspace(0, 1, rl) ** 2
    rv = np.zeros((2, n)); rv[:, T0 + INTRO - rl:T0 + INTRO] = rev
    rv *= db(-9) / rms(rv[:, T0 + INTRO - int(0.5 * SR):T0 + INTRO])

    intro = bed + bells + gl + dr + rv
    out = np.zeros((2, INTRO + riff.shape[1]))
    out[:, INTRO:] = riff
    out[:, :INTRO + TAIL] += intro[:, T0:]
    out[:, -PRE:] += intro[:, :T0]                               # drone fades in under the final fermata
    return out, rr

def main():
    src = subprocess.run(['git', '-C', ROOT, 'show', '%s:%s' % (SOURCE_COMMIT, ASSET)], capture_output=True, check=True).stdout
    y, rr = build(decode(src))
    pk = np.abs(y).max()
    if pk > 10 ** (-0.55 / 20): raise SystemExit('peak %.2f dBFS too high' % (20 * np.log10(pk)))
    d = np.clip(np.round(y.T * 32767), -32768, 32767).astype('<i2')
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, 'h.wav')
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav, '-c:a', 'libvorbis', '-q:a', '7', os.path.join(ROOT, ASSET)], check=True)
        if '--preview' in sys.argv:
            out = sys.argv[sys.argv.index('--preview') + 1]; os.makedirs(os.path.dirname(out), exist_ok=True)
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav, '-c:a', 'libmp3lame', '-b:a', '192k', out], check=True)
    print('intro %.3f s (3.5 bars), total %.3f s, pre-encode peak %.2f dBFS' % (INTRO / SR, y.shape[1] / SR, 20 * np.log10(pk)))

if __name__ == '__main__':
    main()
