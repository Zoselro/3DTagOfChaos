# Hell ambience previews (numpy only). Pitched elements follow E minor (BGM key).
import numpy as np
from gen import (SR, DUR, N, t, F, rng, shaped_noise, band, circ_filter, lfo, qf, add_event,
                 reverb, event_filter, lp_fn, hp_fn, scatter_times, wind, thud, finalize, write)

E1, B1, E2, G2, B2, E3, G3, B3, E4 = 41.20, 61.74, 82.41, 98.00, 123.47, 164.81, 196.00, 246.94, 329.63

def narrow(r, fc, bw):
    return shaped_noise(r, lambda f: np.exp(-0.5 * ((f - fc) / bw) ** 2))

def soft_top(x, fc=5000):
    return circ_filter(x, lp_fn(fc))

def crackle_layer(r, rate_lfo, rate=60, lo=500, hi=3200, big=0.02):
    # sparse heavy-tailed impulses through short resonant decays
    amp = r.pareto(2.5, N) * 0.25
    hit = r.random(N) < (rate / SR) * (0.2 + 1.6 * rate_lfo)
    imp = np.where(hit, amp * r.choice([-1, 1], N), 0.0)
    big_hit = r.random(N) < big / SR * 60
    imp += np.where(big_hit, r.uniform(1.5, 3.0, N) * r.choice([-1, 1], N), 0.0)
    k = int(0.006 * SR); kt = np.arange(k) / SR
    ir = np.exp(-kt / 0.0012)
    y = np.fft.irfft(np.fft.rfft(imp) * np.fft.rfft(np.concatenate([ir, np.zeros(N - k)])), N)
    return circ_filter(y, band(lo, hi, 0.0))

def flame_roar(r, lo=60, hi=700):
    roar = shaped_noise(r, band(lo, hi, 0.7))
    flick = lfo(r, 40, 200, 10)
    return roar * (0.55 + 0.45 * lfo(r, 2, 10)) * (0.75 + 0.25 * flick)

def rumble(r, depth=0.5):
    sub = shaped_noise(r, band(22, 75, 0.3))
    tone = np.sin(2 * np.pi * qf(E1) * t) + 0.35 * np.sin(2 * np.pi * qf(B1) * t + 1.0)
    return (sub + 0.35 * tone) * (1 - depth + depth * lfo(r, 1, 6))

def lava_burst(r):
    parts = []
    for _ in range(r.integers(3, 8)):
        d = r.uniform(0.05, 0.16); n = int(d * SR); tt = np.arange(n) / SR
        f0 = r.uniform(110, 300); f = f0 * (1 + 1.2 * tt / d)
        b = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * tt / d) ** 2
        parts += [b * r.uniform(0.4, 1.0), np.zeros(int(SR * r.uniform(0.02, 0.12)))]
    y = np.concatenate(parts)
    pop = thud(r, r.uniform(45, 70), 0.5) * 0.9
    sl = np.concatenate([y, np.zeros(len(pop))]); sl[len(y) - int(0.05 * SR):len(y) - int(0.05 * SR) + len(pop)] += pop
    return event_filter(sl, lp_fn(1500))

def groan(r):
    d = r.uniform(1.4, 2.6); n = int(d * SR); tt = np.arange(n) / SR
    rate = r.uniform(14, 22) + r.uniform(-6, 10) * tt / d + 4 * np.sin(2 * np.pi * 0.7 * tt)
    ph = np.cumsum(rate) / SR
    pulses = np.diff(np.floor(ph), prepend=0) * r.uniform(0.5, 1.0, n)
    env = np.sin(np.pi * tt / d) ** 0.7
    m = int(0.06 * SR); kt = np.arange(m) / SR; ir = np.zeros(m)
    for fr, a in ((qf(B2 * 2), 1.0), (qf(E3 * 2) * r.choice([1, 1.5]), 0.6), (qf(G2 * 2), 0.5)):
        ir += a * np.sin(2 * np.pi * fr * kt) * np.exp(-kt / 0.02)
    return event_filter(np.convolve(pulses * env, ir)[:n], lp_fn(1800))

def bread_crack(r):
    n = int(r.uniform(0.3, 0.9) * SR); tt = np.arange(n) / SR
    imp = (r.random(n) < 400 / SR) * r.uniform(0.3, 1.0, n) * np.exp(-tt / (len(tt) / SR * 0.35))
    imp[0] = 2.0
    k = np.exp(-np.arange(int(0.008 * SR)) / (0.0025 * SR))
    return event_filter(np.convolve(imp * r.choice([-1, 1], n), k)[:n], band(250, 2200, 0.0))

def metal_bell(r, f0, decay):
    n = int(decay * 1.8 * SR); tt = np.arange(n) / SR; y = np.zeros(n)
    for ratio, a in ((0.5, 0.5), (1, 1), (1.19, 0.4), (1.5, 0.35), (2.0, 0.3), (2.74, 0.15)):
        y += a * np.sin(2 * np.pi * f0 * ratio * tt + r.uniform(0, 6.3)) * np.exp(-tt * ratio ** 0.5 * 3 / decay)
    return y * np.minimum(1, tt / 0.004)

def chain_rattle(r):
    parts = np.zeros(int(1.2 * SR)); pos = 0
    for _ in range(r.integers(6, 14)):
        n = int(0.06 * SR); tt = np.arange(n) / SR; f0 = r.uniform(900, 1700)
        c = sum(a * np.sin(2 * np.pi * f0 * q * tt) for q, a in ((1, 1), (1.6, 0.5), (2.3, 0.3))) * np.exp(-tt / 0.012)
        pos += int(SR * r.uniform(0.03, 0.09))
        if pos + n < len(parts): parts[pos:pos + n] += c * r.uniform(0.3, 1.0)
    return event_filter(parts, lp_fn(3000))

def caw(r):
    out = []
    for _ in range(r.integers(1, 4)):
        d = r.uniform(0.25, 0.42); n = int(d * SR); tt = np.arange(n) / SR
        f = r.uniform(420, 560) * (1 - 0.18 * tt / d) * (1 + 0.03 * np.sin(2 * np.pi * 30 * tt))
        ph = np.cumsum(f) / SR
        saw = 2 * (ph % 1) - 1 + 0.2 * r.standard_normal(n)
        env = np.minimum(1, tt / 0.02) * np.exp(-np.maximum(0, tt - d * 0.5) / (d * 0.25))
        y = event_filter(saw * env, lambda fr: np.exp(-0.5 * ((fr - 1200) / 500) ** 2) + 0.6 * np.exp(-0.5 * ((fr - 2300) / 400) ** 2))
        out += [y, np.zeros(int(SR * r.uniform(0.12, 0.3)))]
    return event_filter(np.concatenate(out), lp_fn(3500))

def events(r, mean_gap, maker, gain=(0.5, 1.0), jitter=0.5):
    buf = np.zeros(N)
    for tm in scatter_times(r, mean_gap, jitter):
        add_event(buf, maker(r) * r.uniform(*gain), int(tm * SR))
    return buf

def make_E():
    r = rng(505)
    roar = flame_roar(r)
    cr = crackle_layer(r, lfo(r, 3, 20), 70)
    lava = reverb(events(r, 8.0, lava_burst), r, 1.6, 0.4, 2000)
    return 0.8 * roar + 0.5 * rumble(r) + 6.0 * cr + 3.0 * lava

def make_F():
    r = rng(606)
    hum = sum(a * np.sin(2 * np.pi * qf(f) * t + r.uniform(0, 6.3)) for f, a in ((E1, 1), (E2, 0.6), (B2, 0.25), (E3, 0.1)))
    hum *= 0.8 + 0.2 * lfo(r, 2, 9)
    oven = shaped_noise(r, band(60, 350, 0.6)) * (0.7 + 0.3 * lfo(r, 1, 6))
    hot = wind(r, 70, 600, (1, 6), 0.6)
    crack = reverb(events(r, 3.0, bread_crack, (0.3, 1.0), 0.7), r, 0.7, 0.3, 2500)
    cr = crackle_layer(r, lfo(r, 2, 12), 20, 300, 2200, 0.0)
    gr = reverb(events(r, 12.0, groan, (0.6, 1.0), 0.4), r, 1.8, 0.45, 2000)
    return 0.2 * hum + 0.4 * oven + 0.6 * hot + 6.0 * crack + 4.0 * cr + 2.5 * gr

def make_G():
    r = rng(707)
    howl = np.zeros(N)
    for fc in (E2, B2, E3, G3, B3):
        howl += narrow(r, fc, fc * 0.04) * lfo(r, 1, 7) ** 2
    howl /= np.sqrt(np.mean(howl ** 2))
    base = wind(r, 50, 500, (1, 8), 0.75)
    met = events(r, 9.0, chain_rattle, (0.4, 0.9))
    bells = np.zeros(N)
    for tm in scatter_times(r, 17.0, 0.4):
        add_event(bells, metal_bell(r, qf(r.choice([E3, B2, E4 / 2 * 2])), 3.5) * r.uniform(0.5, 0.9), int(tm * SR))
    metal = reverb(circ_filter(met + 0.8 * bells, lp_fn(3000)), r, 2.5, 0.6, 2500)
    boom = reverb(events(r, 14.0, lambda q: thud(q, q.uniform(34, 48), 1.4), (0.6, 1.0)), r, 3.0, 0.6, 600)
    return 0.8 * base + 0.6 * howl + 0.25 * rumble(r, 0.4) + 5.0 * metal + 1.5 * boom

def make_H():
    # same seed/draw order as make_A for the wind so gusts line up with the sky loop
    r = rng(101)
    w = wind(r, 45, 450, (1, 7), 0.65)
    r2 = rng(808)
    heat = flame_roar(r2, 70, 500)
    crows = reverb(events(r2, 6.5, caw, (0.4, 0.8)), r2, 1.4, 0.5, 3000)
    burn_env = np.zeros(N)
    for tm in scatter_times(r2, 9.5, 0.5):
        d = r2.uniform(2.0, 3.5); n = int(d * SR)
        add_event(burn_env, np.sin(np.pi * np.arange(n) / n) ** 1.5 * r2.uniform(0.5, 1.0), int(tm * SR))
    cr = crackle_layer(r2, np.clip(burn_env, 0, 1), 140, 400, 3000, 0.0)
    cr = cr * (0.15 + burn_env)
    return 1.0 * w + 0.35 * heat + 0.3 * rumble(r2, 0.4) + 4.0 * crows + 6.0 * cr

if __name__ == '__main__':
    for fn, name in ((make_E, 'preview_E_hellfire.wav'), (make_F, 'preview_F_burntbakery.wav'),
                     (make_G, 'preview_G_hellwind.wav'), (make_H, 'preview_H_sky_to_hell.wav')):
        write(name, finalize(soft_top(fn()))); print('wrote', name)
