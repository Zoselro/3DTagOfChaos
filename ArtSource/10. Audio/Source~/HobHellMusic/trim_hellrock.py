# Trims the harp intro (identical to the heaven BGM BakeryPrepare) off the hell BGM
# BakeryHellRock so the loop starts at the distorted-guitar entry. numpy + ffmpeg + git only.
#
# Measured on the original (2026-12-12):
#   - first 7.20 s: residual after subtracting BakeryPrepare (gain 1.13, lag 0) is about -45 dB
#     -> the same harp audio. 7.25 s..9.65 s: a clean tonal layer is added (1-5 kHz still low).
#   - 9.700 s (sample 427770): 1-5 kHz energy jumps from about -45 dB to -25 dB in one 64-sample
#     frame and spectral flatness goes 0.000 -> 0.05: the distorted guitar / crash downbeat.
#     The riff then runs on a 0.357 s eighth grid (84 BPM, bar 2.856 s) from this point.
#   - the end is a fermata decaying to silence (56.14 s), so the new loop goes
#     fermata tail -> guitar downbeat. Only a 5 ms fade-in inside a 10 ms pre-roll is added
#     to remove the click from the cut; the attack itself is untouched.
# Output keeps stereo / 44.1 kHz / Vorbis, no gain change. q7 instead of the original ~q6 (192 kbps):
# re-encoding the cut at q6 overshoots one sample to +0.11 dBFS (37.16 s); q7 decodes to -0.56 dBFS.
# The .ogg.meta is not touched.
#
# Usage: python3 trim_hellrock.py            (writes the Assets file in place)
import numpy as np, subprocess, os, wave, tempfile

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..'))
ASSET = 'TagOfChaos/Assets/10. Audio/BGM/BakeryHellRock.ogg'
SOURCE_COMMIT = '986084cb'          # last commit holding the untrimmed file
ATTACK_SAMPLE = 427770              # guitar downbeat (9.700 s)
PREROLL = int(0.010 * SR)           # keep 10 ms before the attack
FADE_IN = int(0.005 * SR)           # click-free start inside the pre-roll

def decode(data):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', 'pipe:0', '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'],
                       input=data, capture_output=True, check=True)
    return np.frombuffer(r.stdout, '<f4').reshape(-1, 2).T.astype(np.float64)

def main():
    src = subprocess.run(['git', '-C', ROOT, 'show', '%s:%s' % (SOURCE_COMMIT, ASSET)], capture_output=True, check=True).stdout
    x = decode(src)
    start = ATTACK_SAMPLE - PREROLL
    y = x[:, start:].copy()
    y[:, :FADE_IN] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(FADE_IN) / FADE_IN)
    d = np.clip(np.round(y.T * 32767), -32768, 32767).astype('<i2')
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, 'trim.wav')
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', wav, '-c:a', 'libvorbis', '-q:a', '7',
                        os.path.join(ROOT, ASSET)], check=True)
    print('cut at %.4f s (sample %d), new length %.3f s' % (start / SR, start, y.shape[1] / SR))

if __name__ == '__main__':
    main()
