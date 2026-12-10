"""Generate BazookaChargeBeep.wav (seeker bazooka pre-fire warning, "lock-on" design)
and BazookaChargeHold.wav (seamless loop of the final long beep, held until the shot).

BazookaChargeBeep: accelerating 1.3 kHz soft-square beeps followed by one long beep that
ends right before the shot. 44100 Hz, mono, 16-bit PCM, exactly 88200 frames (2.0 s).
BazookaChargeHold: the long beep tone (same timbre, pitch and level, no fades) cut to a
whole number of 1.3 kHz cycles (22050 frames = 650 cycles, 0.5 s) so it loops without a click.

Usage: python3 gen_bazooka_charge_beep.py
"""
from pathlib import Path
import wave

import numpy as np

SR = 44100
DURATION = 2.0
FRAMES = int(SR * DURATION)
PEAK = 0.6
FREQ = 1300.0
SHORT_BEEP = 0.07
SHORT_GAIN = 0.8
SHORT_TIMES = [0.0, 0.42, 0.76, 1.03, 1.24, 1.40, 1.52, 1.62]
LONG_START = 1.70
LONG_BEEP = 0.30
LONG_GAIN = 1.0
LONG_BRIGHT = 0.5
HOLD_FRAMES = 22050  # 0.5 s; 22050 * 1300 / 44100 = 650 whole cycles

ROOT = Path(__file__).resolve().parents[4]
OUT_DIR = ROOT / "TagOfChaos" / "Assets" / "10. Audio" / "SFX" / "Tool"
OUTPUT = OUT_DIR / "BazookaChargeBeep.wav"
HOLD_OUTPUT = OUT_DIR / "BazookaChargeHold.wav"


def envelope(n, attack=0.004, release=0.03):
    e = np.ones(n)
    ai = min(n, int(attack * SR))
    ri = min(n, int(release * SR))
    e[:ai] = np.linspace(0, 1, ai)
    e[n - ri:] *= np.linspace(1, 0, ri)
    return e


def soft_square(freq, dur, bright=0.35):
    n = int(dur * SR)
    f = np.full(n, freq)
    ph = 2 * np.pi * np.cumsum(f) / SR
    s = np.sin(ph) + bright * np.sin(3 * ph) / 3 + bright * 0.6 * np.sin(5 * ph) / 5
    return s * envelope(n)


def soft_square_loop(freq, frames, bright):
    # Phase from the sample index (not a running sum) so the last sample leads exactly into the first.
    assert (frames * freq / SR).is_integer(), "loop must hold a whole number of cycles"
    ph = 2 * np.pi * freq * np.arange(frames) / SR
    return np.sin(ph) + bright * np.sin(3 * ph) / 3 + bright * 0.6 * np.sin(5 * ph) / 5


def place(buf, sig, at, gain):
    i = int(at * SR)
    j = min(len(buf), i + len(sig))
    buf[i:j] += gain * sig[:j - i]


def build_raw():
    buf = np.zeros(FRAMES)
    for at in SHORT_TIMES:
        place(buf, soft_square(FREQ, SHORT_BEEP), at, SHORT_GAIN)
    place(buf, soft_square(FREQ, LONG_BEEP, bright=LONG_BRIGHT), LONG_START, LONG_GAIN)
    return buf


def build():
    buf = build_raw()
    return buf / np.abs(buf).max() * PEAK


def build_hold():
    # Same normalisation factor as the warning clip, so the held tone matches the long beep's level.
    scale = PEAK / np.abs(build_raw()).max()
    return LONG_GAIN * soft_square_loop(FREQ, HOLD_FRAMES, LONG_BRIGHT) * scale


def save(path, x):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())


if __name__ == "__main__":
    save(OUTPUT, build())
    print(f"wrote {OUTPUT} ({FRAMES} frames, {SR} Hz, mono, 16-bit)")
    save(HOLD_OUTPUT, build_hold())
    print(f"wrote {HOLD_OUTPUT} ({HOLD_FRAMES} frames, {SR} Hz, mono, 16-bit, loop)")
