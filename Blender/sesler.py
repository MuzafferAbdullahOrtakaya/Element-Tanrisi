"""
Element Tanrısı - Bölüm 1 sesleri. Hepsi bu kodla sentezlenir (kayıt/örnek yok, lisans sorunu yok).
Python 3 + numpy + scipy.

Çıktı (Unity: Assets/_Project/Audio/...):
  Ortam/ortam_gece_ic, ortam_sabah, ortam_pazar, ortam_gece, ortam_yangin   (döngüye uygun, 32-40 sn)
  Muzik/muzik_huzun, muzik_anka, muzik_gerilim, muzik_lykiay                (lir: Karplus-Strong telli çalgı)
  Efekt/<ad>_<n>.wav  (masa_vurus, testi_al, para, kahkaha, savurma, vurus, dusus, adim, kilic_cek,
                       kapi_vurus, kapi_kirilma, tirmanma, gurleme, yukselis, ates_patlama, gorev)

Kullanım: python3 sesler.py <Audio_klasoru>
"""
import os
import sys
import wave

import numpy as np
from scipy import signal

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "Audio"
RNG = np.random.default_rng(11)


# ------------------------------------------------------------------ yardımcılar

def t_axis(sec):
    return np.arange(int(sec * SR)) / SR


def noise(sec):
    return RNG.standard_normal(int(sec * SR))


def brown(sec):
    x = np.cumsum(RNG.standard_normal(int(sec * SR)))
    x = signal.lfilter([1, -1], [1, -0.995], x)
    return x / (np.max(np.abs(x)) + 1e-9)


def pink(sec):
    n = int(sec * SR)
    w = RNG.standard_normal(n)
    b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
    a = [1, -2.494956002, 2.017265875, -0.522189400]
    x = signal.lfilter(b, a, w)
    return x / (np.max(np.abs(x)) + 1e-9)


def bp(x, lo, hi, order=2):
    sos = signal.butter(order, [lo, hi], btype="band", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def lp(x, f, order=2):
    sos = signal.butter(order, f, btype="low", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def hp(x, f, order=2):
    sos = signal.butter(order, f, btype="high", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def env_exp(sec, decay, attack=0.002):
    t = t_axis(sec)
    e = np.exp(-t / decay)
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return e * a


def resonator(x, f, q):
    """İkinci derece rezonatör (tahta/seramik gövde)."""
    w = 2 * np.pi * f / SR
    r = np.exp(-w / (2 * q))
    b = [1 - r]
    a = [1, -2 * r * np.cos(w), r * r]
    return signal.lfilter(b, a, x)


def place(dst, src, start_sec, gain=1.0):
    i = int(start_sec * SR)
    if i >= len(dst):
        return
    n = min(len(src), len(dst) - i)
    dst[i:i + n] += src[:n] * gain


def norm(x, peak=0.89):
    m = np.max(np.abs(x))
    return x * (peak / m) if m > 0 else x


def fade(x, fin=0.01, fout=0.05):
    n_in = int(fin * SR)
    n_out = int(fout * SR)
    if n_in > 0:
        x[:n_in] *= np.linspace(0, 1, n_in)
    if n_out > 0:
        x[-n_out:] *= np.linspace(1, 0, n_out)
    return x


def loopify(x, cross=2.0):
    """Sonunu başına çapraz geçişle bağlar: döngü dikişsiz olur."""
    n = int(cross * SR)
    head = x[:n].copy()
    tail = x[-n:].copy()
    w = np.linspace(0, 1, n)
    out = x[:-n].copy()
    out[:n] = tail * (1 - w) + head * w
    return out


def save(x, folder, name, stereo=None):
    d = os.path.join(OUT, folder)
    os.makedirs(d, exist_ok=True)
    path = os.path.join(d, name + ".wav")
    if stereo is not None:
        data = np.stack([x, stereo], axis=1)
        ch = 2
    else:
        data = x
        ch = 1
    pcm = (np.clip(data, -1, 1) * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(ch)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("yazıldı", path, "%.1f sn" % (len(x) / SR))


# ------------------------------------------------------------------ çalgılar

def pluck(freq, sec, bright=0.5, decay=0.996, pick=0.12):
    """Karplus-Strong telli (lir/kithara)."""
    n = int(sec * SR)
    period = SR / freq
    N = int(period)
    frac = period - N
    buf = RNG.uniform(-1, 1, N)
    buf = lp(buf, 1200 + 5000 * bright, 1)
    # mızrap konumu: tarak süzgeci
    p = max(1, int(N * pick))
    buf = buf - np.roll(buf, p) * 0.6
    out = np.zeros(n)
    idx = 0
    prev = 0.0
    s = 0.5 * (1 + bright * 0.4)
    for i in range(n):
        cur = buf[idx]
        nxt = buf[(idx + 1) % N]
        val = cur * (1 - frac) + nxt * frac
        out[i] = val
        buf[idx] = decay * (s * val + (1 - s) * prev)
        prev = val
        idx = (idx + 1) % N
    # gövde rezonansı
    body = resonator(out, 220, 3) * 0.4 + resonator(out, 480, 4) * 0.25
    out = out + body
    return out * env_exp(sec, sec * 0.6, 0.002)


def pluck_fast(freq, sec, bright=0.5, decay_t=2.5):
    """Uzun notalar için hızlı: harmonik toplamı + mızrap gürültüsü (Karplus-Strong'a yakın tını)."""
    t = t_axis(sec)
    out = np.zeros_like(t)
    for k in range(1, 14):
        f = freq * k * (1 + 0.0004 * k * k)
        if f > SR / 2.2:
            break
        amp = (1.0 / k) * (bright ** (k * 0.35)) * np.sin(np.pi * k * 0.13)
        dk = decay_t / (1 + 0.35 * (k - 1))
        out += amp * np.sin(2 * np.pi * f * t + RNG.uniform(0, 6.28)) * np.exp(-t / dk)
    att = noise(0.02) * np.exp(-t_axis(0.02) / 0.004)
    att = bp(att, freq * 2, min(freq * 12, 15000))
    out[:len(att)] += att * 0.3
    out *= np.clip(t / 0.003, 0, 1)
    return out


def flute(freq, sec, vib=5.2):
    """Aulos/ney benzeri nefesli: sinüs + hafif harmonik + nefes gürültüsü, vibrato."""
    t = t_axis(sec)
    vibrato = 1 + 0.006 * np.sin(2 * np.pi * vib * t) * np.clip((t - 0.25) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(freq * vibrato) / SR
    tone = np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph)
    breath = bp(noise(sec), freq * 0.8, freq * 3.5) * 0.08
    env = np.clip(t / 0.12, 0, 1) * np.clip((sec - t) / 0.25, 0, 1)
    return (tone + breath) * env


def drone(freqs, sec, cutoff=900):
    t = t_axis(sec)
    x = np.zeros_like(t)
    for f in freqs:
        for det in (-0.6, 0.0, 0.7):
            ph = 2 * np.pi * (f + det) * t
            x += signal.sawtooth(ph) * 0.3
    x = lp(x, cutoff, 2)
    lfo = 0.8 + 0.2 * np.sin(2 * np.pi * 0.09 * t)
    return x * lfo


def frame_drum(sec=0.8, f=70, hard=1.0):
    t = t_axis(sec)
    pitch = f * (1 + 0.6 * np.exp(-t / 0.03))
    body = np.sin(2 * np.pi * np.cumsum(pitch) / SR) * np.exp(-t / 0.22)
    slap = bp(noise(sec), 300, 3000) * np.exp(-t / 0.015) * 0.5 * hard
    return body + slap


def note(name):
    names = {"C": -9, "C#": -8, "D": -7, "D#": -6, "E": -5, "F": -4, "F#": -3, "G": -2, "G#": -1, "A": 0, "A#": 1, "B": 2}
    n = name[:-1]
    o = int(name[-1])
    return 440.0 * 2 ** ((names[n] + (o - 4) * 12) / 12)


def _comb(x, d, g):
    """y[n] = x[n] + g*y[n-d]  (blok blok, hızlı)."""
    y = x.copy()
    for i in range(d, len(y), d):
        j = min(i + d, len(y))
        y[i:j] += g * y[i - d:j - d]
    return y


def _allpass(x, d, g):
    """y[n] = -g*x[n] + x[n-d] + g*y[n-d]."""
    y = -g * x
    y[d:] += x[:-d]
    for i in range(d, len(y), d):
        j = min(i + d, len(y))
        y[i:j] += g * y[i - d:j - d]
    return y


def reverb(x, wet=0.3, room=0.85):
    """Basit Schroeder yankısı (4 tarak + 2 tüm geçiren)."""
    out = np.zeros(len(x) + int(SR * 2.5))
    out[:len(x)] = x
    acc = np.zeros_like(out)
    for d, g in ((1557, room), (1617, room - 0.02), (1491, room - 0.01), (1422, room - 0.03)):
        acc += _comb(out, d, g)
    acc /= 4
    for d, g in ((225, 0.7), (556, 0.7)):
        acc = _allpass(acc, d, g)
    acc = lp(acc, 6000, 1)
    acc *= (1 - room) * 2.2
    return out * (1 - wet) + acc * wet


# ------------------------------------------------------------------ ortamlar

def crickets(sec, density=1.0):
    x = np.zeros(int(sec * SR))
    for k in range(int(4 * density)):
        f = RNG.uniform(3800, 5200)
        rate = RNG.uniform(14, 22)
        t = t_axis(sec)
        chirp_env = (np.sin(2 * np.pi * rate * t) > 0.3).astype(float)
        group = (np.sin(2 * np.pi * RNG.uniform(0.25, 0.6) * t + RNG.uniform(0, 6)) > -0.2).astype(float)
        e = lp(chirp_env * group, 80, 1)
        x += np.sin(2 * np.pi * f * t) * e * RNG.uniform(0.25, 0.6)
    return x


def fire_crackle(sec, rate=18, gain=1.0):
    x = np.zeros(int(sec * SR))
    n = int(sec * rate)
    for _ in range(n):
        s = RNG.uniform(0, sec - 0.05)
        L = RNG.uniform(0.003, 0.02)
        c = noise(L) * np.exp(-t_axis(L) / (L / 4))
        c = hp(c, RNG.uniform(800, 3000))
        place(x, c, s, RNG.uniform(0.2, 1.0) * gain)
    return x


def fire_roar(sec, base=1.0):
    t = t_axis(sec)
    r = brown(sec) * 0.7 + lp(noise(sec), 400) * 0.15
    mod = 0.65 + 0.35 * lp(RNG.standard_normal(len(t)), 2, 1) * 30
    mod = np.clip(mod, 0.3, 1.4)
    return lp(r, 900) * mod * base


def birds(sec, count=10):
    x = np.zeros(int(sec * SR))
    for _ in range(count):
        s = RNG.uniform(0, sec - 2)
        notes = RNG.integers(2, 6)
        f0 = RNG.uniform(2500, 4800)
        for k in range(notes):
            L = RNG.uniform(0.05, 0.16)
            t = t_axis(L)
            f = f0 * (1 + RNG.uniform(-0.25, 0.25)) + RNG.uniform(-900, 900) * t / L
            tone = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / L) ** 2
            place(x, tone, s + k * RNG.uniform(0.1, 0.2), RNG.uniform(0.15, 0.4))
    return x


def murmur(sec, voices=14):
    """Kalabalık uğultusu: hece ritminde zarflı, formantlı gürültüler."""
    x = np.zeros(int(sec * SR))
    t = t_axis(sec)
    for v in range(voices):
        f0 = RNG.uniform(105, 230)
        ph = 2 * np.pi * np.cumsum(f0 * (1 + 0.04 * np.sin(2 * np.pi * RNG.uniform(0.3, 1.2) * t))) / SR
        src = signal.sawtooth(ph) * 0.5 + noise(sec) * 0.25
        f1 = RNG.uniform(450, 800)
        f2 = RNG.uniform(1000, 1900)
        voice = bp(src, f1 * 0.8, f1 * 1.25) + 0.6 * bp(src, f2 * 0.85, f2 * 1.2)
        syl = np.clip(np.sin(2 * np.pi * RNG.uniform(3.2, 5.5) * t + RNG.uniform(0, 6)), 0, 1) ** 1.5
        phrase = (lp(RNG.standard_normal(len(t)), 0.35, 1) * 60 > RNG.uniform(-0.3, 0.3)).astype(float)
        phrase = lp(phrase, 6, 1)
        dist = RNG.uniform(0.25, 1.0)
        x += lp(voice, 2200 * dist + 600) * syl * phrase * dist
    return x


def save_ambience():
    sec = 36.0
    # gece iç: oda uğultusu + ocak çıtırtısı + dışarıda cırcır böcekleri
    x = brown(sec + 2) * 0.1 + lp(fire_roar(sec + 2, 0.4), 500) * 0.35 + fire_crackle(sec + 2, 9, 0.35) + lp(crickets(sec + 2, 0.8), 6000) * 0.08
    save(norm(loopify(x), 0.5), "Ortam", "ortam_gece_ic")
    # sabah: kuşlar, hafif rüzgar
    wind = lp(pink(sec + 2), 700) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.07 * t_axis(sec + 2)))
    x = wind * 0.25 + birds(sec + 2, 18) * 0.9
    save(norm(loopify(x), 0.55), "Ortam", "ortam_sabah")
    # pazar: kalabalık, kuşlar, uzak çağrılar
    x = murmur(sec + 2, 18) * 0.8 + birds(sec + 2, 6) * 0.25 + lp(pink(sec + 2), 500) * 0.15
    for _ in range(5):
        s = RNG.uniform(1, sec - 2)
        L = RNG.uniform(0.5, 0.9)
        f0 = RNG.uniform(170, 260)
        t = t_axis(L)
        f = f0 * (1 + 0.25 * np.sin(np.pi * t / L))
        call = signal.sawtooth(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / L)
        call = bp(call, 500, 1500) + 0.5 * bp(call, 1800, 2600)
        place(x, call, s, 0.22)
    save(norm(loopify(x), 0.55), "Ortam", "ortam_pazar")
    # gece sokak: rüzgar, cırcır, uzaktan yangın uğultusu
    wind = lp(pink(sec + 2), 500) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.05 * t_axis(sec + 2)))
    x = wind * 0.35 + crickets(sec + 2, 1.2) * 0.12 + lp(fire_roar(sec + 2, 0.3), 300) * 0.25
    save(norm(loopify(x), 0.5), "Ortam", "ortam_gece")
    # yangın: gürleyen alev, çıtırtı, patlayan tahtalar, çatırdayan kirişler
    x = fire_roar(sec + 2, 1.0) * 0.9 + fire_crackle(sec + 2, 40, 0.7) + hp(pink(sec + 2), 3000) * 0.05
    for _ in range(9):
        s = RNG.uniform(1, sec - 1)
        L = 0.35
        pop = noise(L) * np.exp(-t_axis(L) / 0.04)
        pop = lp(pop, 2500) + resonator(noise(L) * np.exp(-t_axis(L) / 0.01), RNG.uniform(90, 160), 6) * 2
        place(x, pop, s, RNG.uniform(0.4, 0.8))
    for _ in range(4):
        s = RNG.uniform(1, sec - 3)
        L = RNG.uniform(1.0, 2.0)
        t = t_axis(L)
        creak = signal.sawtooth(2 * np.pi * np.cumsum(RNG.uniform(60, 110) * (1 + 0.3 * np.sin(2 * np.pi * 3 * t))) / SR)
        creak = bp(creak, 200, 1200) * np.sin(np.pi * t / L) ** 2
        place(x, creak, s, 0.15)
    save(norm(loopify(x), 0.62), "Ortam", "ortam_yangin")


# ------------------------------------------------------------------ müzik

def sequence(events, sec, inst):
    out = np.zeros(int(sec * SR) + SR * 4)
    for (start, freq, dur, gain) in events:
        n = inst(freq, dur)
        place(out, n, start, gain)
    return out


def save_music():
    # hüzün: Re dorian/eolyen, yavaş lir arpejleri + bas bordun + seyrek nefesli
    bpm = 66
    beat = 60 / bpm
    prog = [("D3", ["D4", "F4", "A4", "D5"]), ("A#2", ["A#3", "D4", "F4", "A4"]), ("F2", ["F3", "A3", "C4", "F4"]), ("C3", ["C4", "E4", "G4", "C5"]),
            ("D3", ["D4", "F4", "A4", "E5"]), ("G2", ["G3", "A#3", "D4", "G4"]), ("A2", ["A3", "C#4", "E4", "A4"]), ("D3", ["D4", "F4", "A4", "D5"])]
    ev = []
    t = 0.0
    for bas, ch in prog:
        ev.append((t, note(bas), beat * 4, 0.55))
        pattern = [0, 1, 2, 3, 2, 1, 2, 3]
        for i, p in enumerate(pattern):
            ev.append((t + i * beat * 0.5, note(ch[p]), beat * 3, 0.32 + 0.06 * (i == 0)))
        t += beat * 4
    total = t
    lyre = sequence(ev, total, lambda f, d: pluck_fast(f, d + 1.5, 0.55, 2.2))
    dr = drone([note("D2"), note("A2")], total + 4, 500) * 0.12
    mel = np.zeros_like(lyre)
    melody = [("A4", 0, 3), ("G4", 3, 1), ("F4", 4, 2), ("E4", 6, 2), ("D4", 8, 4), ("F4", 12, 2), ("E4", 14, 2),
              ("D4", 16, 3), ("C4", 19, 1), ("D4", 20, 4), ("A4", 24, 2), ("G4", 26, 2), ("F4", 28, 2), ("E4", 30, 1), ("D4", 31, 1)]
    for nn, b, d in melody:
        place(mel, flute(note(nn), d * beat * 0.98), b * beat, 0.2)
    x = lyre + dr[:len(lyre)] + mel
    x = reverb(x, 0.35)[:len(lyre)]
    save(norm(loopify(x, 3.0), 0.7), "Muzik", "muzik_huzun")

    # Anka: Fa majör/La minör, sıcak; lir + nefesli ezgi
    bpm = 76
    beat = 60 / bpm
    prog = [("F2", ["F3", "A3", "C4", "F4"]), ("C3", ["C4", "E4", "G4", "C5"]), ("D3", ["D4", "F4", "A4", "D5"]), ("A#2", ["A#3", "D4", "F4", "A#4"]),
            ("F2", ["F3", "A3", "C4", "A4"]), ("C3", ["C4", "E4", "G4", "E5"]), ("A#2", ["A#3", "D4", "F4", "D5"]), ("C3", ["C4", "E4", "G4", "C5"])]
    ev = []
    t = 0.0
    for bas, ch in prog:
        ev.append((t, note(bas), beat * 4, 0.5))
        for i, p in enumerate([0, 2, 1, 3, 2, 3, 1, 2]):
            ev.append((t + i * beat * 0.5, note(ch[p]), beat * 2.5, 0.28))
        t += beat * 4
    total = t
    lyre = sequence(ev, total, lambda f, d: pluck_fast(f, d + 1.2, 0.7, 1.8))
    mel = np.zeros_like(lyre)
    melody = [("C5", 0, 2), ("A4", 2, 2), ("G4", 4, 3), ("E4", 7, 1), ("F4", 8, 2), ("A4", 10, 2), ("D5", 12, 4),
              ("C5", 16, 2), ("A4", 18, 1), ("G4", 19, 1), ("A4", 20, 4), ("F4", 24, 2), ("G4", 26, 2), ("E4", 28, 4)]
    for nn, b, d in melody:
        place(mel, flute(note(nn), d * beat * 0.98, 5.6), b * beat, 0.18)
    x = lyre + mel + drone([note("F2")], total + 4, 400)[:len(lyre)] * 0.07
    x = reverb(x, 0.3)[:len(lyre)]
    save(norm(loopify(x, 3.0), 0.68), "Muzik", "muzik_anka")

    # gerilim: alçak bordun, kalp atışı davul, uyumsuz tel vuruşları, yükselen gürültü
    sec = 40.0
    tt = t_axis(sec + 4)
    x = drone([note("D2"), note("D#2")], sec + 4, 350) * 0.25
    beat = 60 / 92
    tb = 0.0
    while tb < sec:
        place(x, frame_drum(0.7, 58, 0.6), tb, 0.55)
        place(x, frame_drum(0.6, 54, 0.4), tb + beat * 0.42, 0.35)
        tb += beat * 2
    for k in range(14):
        place(x, pluck_fast(note(RNG.choice(["D3", "D#3", "A3", "G#3"])), 2.0, 0.8, 1.2), RNG.uniform(0, sec - 2), 0.22)
    swell = bp(noise(sec + 4), 300, 2500) * (0.3 + 0.7 * (tt % 10) / 10) * 0.05
    x = x + swell
    x = reverb(x, 0.25)[:int((sec + 4) * SR)]
    save(norm(loopify(x, 4.0), 0.7), "Muzik", "muzik_gerilim")

    # Lykiay: göğe yükselen ad - büyük davullar, koro benzeri pad, yükselen akor
    sec = 30.0
    tt = t_axis(sec)
    x = np.zeros(int(sec * SR))
    chords = [["D3", "A3", "D4", "F4"], ["A#2", "F3", "A#3", "D4"], ["C3", "G3", "C4", "E4"], ["D3", "A3", "D4", "F#4"]]
    for i, ch in enumerate(chords):
        start = i * 6.0
        seg = np.zeros(int(8.5 * SR))
        ts = t_axis(8.5)
        for nn in ch:
            f = note(nn)
            for det in (-1.2, 0, 1.3):
                ph = 2 * np.pi * (f + det) * ts
                v = signal.sawtooth(ph) * 0.2
                seg += v
        seg = bp(seg, 250, 900) * 1.4 + bp(seg, 1000, 1600) * 0.5
        seg *= np.clip(ts / 1.5, 0, 1) * np.clip((8.5 - ts) / 2.0, 0, 1)
        place(x, seg, start, 0.5 + 0.12 * i)
    for k in range(int(sec / 0.75)):
        tb = k * 0.75
        hard = 1.0 if k % 4 == 0 else 0.6
        place(x, frame_drum(1.0, 48 if k % 2 == 0 else 62, hard), tb, (0.5 + 0.5 * tb / sec) * hard)
    rise = bp(noise(sec), 400, 6000) * (tt / sec) ** 2 * 0.06
    x += rise
    x = reverb(x, 0.3)[:len(tt)]
    x = fade(x, 0.5, 3.0)
    save(norm(x, 0.8), "Muzik", "muzik_lykiay")


# ------------------------------------------------------------------ efektler

def thump(sec, f, decay, click=0.4):
    t = t_axis(sec)
    pitch = f * (1 + 1.5 * np.exp(-t / 0.012))
    body = np.sin(2 * np.pi * np.cumsum(pitch) / SR) * np.exp(-t / decay)
    cl = lp(noise(sec), 4000) * np.exp(-t / 0.006) * click
    return body + cl


def ceramic(sec, f0, decay=0.25):
    t = t_axis(sec)
    x = np.zeros_like(t)
    for ratio, a in ((1.0, 1.0), (2.32, 0.6), (3.91, 0.35), (5.4, 0.2)):
        x += a * np.sin(2 * np.pi * f0 * ratio * t) * np.exp(-t / (decay / ratio ** 0.5))
    hit = hp(noise(0.01), 2000) * np.exp(-t_axis(0.01) / 0.002)
    x[:len(hit)] += hit * 0.5
    return x


def metal(sec, f0, decay=0.4):
    t = t_axis(sec)
    x = np.zeros_like(t)
    for ratio in (1.0, 1.47, 2.09, 2.56, 3.2, 4.1):
        x += np.sin(2 * np.pi * f0 * ratio * t + RNG.uniform(0, 6)) * np.exp(-t / (decay / ratio ** 0.6)) / ratio ** 0.5
    return x


def whoosh(sec, f_from, f_to, gain=1.0):
    n = noise(sec)
    t = t_axis(sec)
    out = np.zeros_like(n)
    steps = 24
    seg = len(n) // steps
    for i in range(steps):
        a = i / steps
        f = f_from * (f_to / f_from) ** a
        part = bp(n, max(80, f * 0.6), min(f * 1.6, 18000))
        w = np.zeros_like(n)
        w[i * seg:(i + 1) * seg + seg // 2] = 1
        w = lp(w, 30, 1)
        out += part * w
    env = np.sin(np.pi * t / sec) ** 2
    return out * env * gain


def laugh(sec=1.4, f0=150, rate=6.2, n=6):
    """Erkek kahkahası: gırtlak darbe dizisi + /a/ formantları, hece hece düşen perde."""
    t = t_axis(sec)
    f = f0 * (1.25 - 0.35 * t / sec) * (1 + 0.03 * np.sin(2 * np.pi * 7 * t))
    ph = np.cumsum(f) / SR
    pulse = (signal.sawtooth(2 * np.pi * ph, 0.1) + 1) ** 3
    src = pulse + noise(sec) * 0.6
    voice = bp(src, 650, 1000) * 1.0 + bp(src, 1100, 1400) * 0.6 + bp(src, 2300, 2800) * 0.25
    syl = np.clip(np.sin(np.pi * rate * t), 0, 1) ** 0.8
    syl *= (t < n / rate).astype(float)
    breath = hp(noise(sec), 1500) * np.clip(np.sin(np.pi * rate * t + 1.2), 0, 1) * 0.08
    return (voice * syl + breath) * np.clip((sec - t) / 0.2, 0, 1)


def save_effects():
    E = "Efekt"
    # masa vuruşu
    for i in range(2):
        x = thump(0.8, 85 + i * 8, 0.12, 0.6) + resonator(noise(0.8) * env_exp(0.8, 0.01), 310 + i * 30, 8) * 3
        for k in range(4):
            place(x, ceramic(0.25, RNG.uniform(1800, 2600), 0.08), 0.03 + k * RNG.uniform(0.02, 0.06), 0.15)
        save(fade(norm(x, 0.9), 0.001, 0.1), E, "masa_vurus_%d" % (i + 1))
    # testi alma
    x = ceramic(0.6, 820, 0.3) * 0.5
    slosh = bp(noise(0.9), 300, 1500) * np.clip(np.sin(2 * np.pi * 3 * t_axis(0.9)), 0, 1) * env_exp(0.9, 0.35, 0.05)
    place(x, slosh, 0.05, 0.6)
    y = np.zeros(int(1.0 * SR))
    place(y, x, 0)
    place(y, ceramic(0.5, 760, 0.25), 0.22, 0.35)
    save(fade(norm(y, 0.8)), E, "testi_al_1")
    # para
    for i in range(2):
        y = np.zeros(int(0.8 * SR))
        for k in range(3 + i):
            place(y, metal(0.4, RNG.uniform(2600, 3900), 0.12), k * RNG.uniform(0.05, 0.1), RNG.uniform(0.5, 1.0))
        save(fade(norm(hp(y, 1200), 0.7)), E, "para_%d" % (i + 1))
    # kahkaha
    for i, (f0, r, n) in enumerate(((140, 6.0, 6), (175, 6.8, 7), (125, 5.5, 5))):
        x = laugh(1.5, f0, r, n)
        x = x + 0.5 * np.concatenate([np.zeros(int(0.12 * SR)), laugh(1.5, f0 * 1.2, r * 1.05, n - 1)])[:len(x)]
        save(fade(norm(reverb(x, 0.15)[:len(x) + int(0.3 * SR)], 0.8)), E, "kahkaha_%d" % (i + 1))
    # savurma
    for i in range(3):
        x = whoosh(0.32 + 0.05 * i, 500 + 200 * i, 2600 + 400 * i)
        save(fade(norm(x, 0.7), 0.005, 0.05), E, "savurma_%d" % (i + 1))
    # vuruş (yumruk/kılıç darbe)
    for i in range(3):
        x = thump(0.4, 95 + 20 * i, 0.06, 0.9)
        x += lp(noise(0.4), 3000) * env_exp(0.4, 0.02) * 0.7
        save(fade(norm(x, 0.9), 0.001, 0.05), E, "vurus_%d" % (i + 1))
    # düşüş
    for i in range(2):
        x = thump(0.9, 62 + 6 * i, 0.15, 0.4)
        rustle = bp(noise(0.9), 800, 4000) * env_exp(0.9, 0.12) * 0.25
        x = x + rustle
        place(x, thump(0.4, 80, 0.06, 0.2), 0.18, 0.4)
        save(fade(norm(x, 0.85), 0.001, 0.1), E, "dusus_%d" % (i + 1))
    # adım (taş/toprak)
    for i in range(4):
        x = lp(noise(0.16), 1800 + 300 * i) * env_exp(0.16, 0.025, 0.004)
        x += thump(0.16, 90 + 10 * i, 0.02, 0.0) * 0.6
        grit = hp(noise(0.16), 3000) * env_exp(0.16, 0.012) * 0.15
        save(fade(norm(x + grit, 0.6), 0.001, 0.02), E, "adim_%d" % (i + 1))
    # kılıç çekme
    x = np.zeros(int(1.3 * SR))
    scrape = bp(noise(0.5), 2500, 8000) * np.linspace(0.3, 1, int(0.5 * SR))
    place(x, scrape, 0, 0.3)
    place(x, metal(1.0, 1750, 0.5), 0.45, 0.5)
    save(fade(norm(x, 0.75)), E, "kilic_cek_1")
    # kapıya omuz
    x = thump(1.0, 70, 0.18, 0.5) + resonator(noise(1.0) * env_exp(1.0, 0.01), 180, 10) * 4
    rattle = np.zeros_like(x)
    for k in range(6):
        place(rattle, metal(0.15, RNG.uniform(900, 1400), 0.04), 0.02 + k * 0.035, 0.2)
    save(fade(norm(x + rattle, 0.95), 0.001, 0.15), E, "kapi_vurus_1")
    # kapı kırılma
    x = np.zeros(int(1.8 * SR))
    crack = lp(noise(0.3), 6000) * env_exp(0.3, 0.03)
    place(x, crack, 0, 1.0)
    place(x, thump(1.2, 60, 0.25, 0.8), 0.0, 1.0)
    for k in range(22):
        c = hp(noise(0.03), 1500) * env_exp(0.03, 0.006)
        place(x, c, 0.03 + RNG.exponential(0.12), RNG.uniform(0.2, 0.6))
    place(x, thump(0.6, 75, 0.1, 0.3), 0.55, 0.6)
    save(fade(norm(reverb(x, 0.2)[:len(x)], 0.95), 0.001, 0.2), E, "kapi_kirilma_1")
    # tırmanma
    x = bp(noise(0.8), 600, 3500) * np.clip(np.sin(2 * np.pi * 2.5 * t_axis(0.8)), 0, 1) * 0.3
    t = t_axis(0.8)
    creak = signal.sawtooth(2 * np.pi * np.cumsum(140 * (1 + 0.2 * np.sin(2 * np.pi * 4 * t))) / SR)
    x += bp(creak, 300, 1500) * np.sin(np.pi * t / 0.8) * 0.25
    place(x, thump(0.3, 100, 0.04, 0.3), 0.5, 0.6)
    save(fade(norm(x, 0.6)), E, "tirmanma_1")
    # gürleme
    sec = 4.0
    t = t_axis(sec)
    x = lp(brown(sec), 120) * 1.4 + np.sin(2 * np.pi * 38 * t) * 0.4 * np.exp(-t / 2.0)
    x *= np.clip(t / 0.08, 0, 1) * np.exp(-t / 1.6)
    save(fade(norm(x, 0.95), 0.001, 0.4), E, "gurleme_1")
    # yükseliş
    sec = 3.0
    x = whoosh(sec, 150, 6000, 1.0)
    t = t_axis(sec)
    sweep = np.sin(2 * np.pi * np.cumsum(80 * (40 ** (t / sec))) / SR) * (t / sec) * 0.3
    x = norm(x) + sweep
    save(fade(norm(reverb(x, 0.3)[:len(x) + SR], 0.85), 0.05, 0.6), E, "yukselis_1")
    # ateş patlaması (whoomp)
    sec = 3.0
    t = t_axis(sec)
    n = noise(sec)
    cut = 200 + 5000 * np.exp(-t / 0.5)
    out = np.zeros_like(n)
    for k in range(12):
        f = 200 + 5000 * np.exp(-(k / 12 * sec) / 0.5)
        part = lp(n, f)
        w = np.zeros_like(n)
        a = int(k / 12 * len(n))
        b = int((k + 1.5) / 12 * len(n))
        w[a:b] = 1
        out += part * lp(w, 20, 1)
    out *= np.clip(t / 0.05, 0, 1) * np.exp(-t / 0.9)
    out += np.sin(2 * np.pi * np.cumsum(55 * (1 + np.exp(-t / 0.1))) / SR) * np.exp(-t / 0.5) * 0.8
    out += fire_crackle(sec, 50, 0.5) * np.exp(-t / 1.2)
    save(fade(norm(reverb(out, 0.25)[:len(out)], 0.95), 0.002, 0.3), E, "ates_patlama_1")
    # görev bildirimi
    x = pluck_fast(note("A4"), 1.6, 0.7, 0.9) + pluck_fast(note("E5"), 1.6, 0.7, 0.9) * 0.7
    y = np.zeros(int(1.8 * SR))
    place(y, pluck_fast(note("A4"), 1.6, 0.7, 0.9), 0, 0.6)
    place(y, pluck_fast(note("E5"), 1.6, 0.7, 0.9), 0.09, 0.5)
    save(fade(norm(reverb(y, 0.3)[:len(y)], 0.5)), E, "gorev_1")


if __name__ == "__main__":
    what = sys.argv[2] if len(sys.argv) > 2 else "hepsi"
    if what in ("hepsi", "efekt"):
        save_effects()
    if what in ("hepsi", "ortam"):
        save_ambience()
    if what in ("hepsi", "muzik"):
        save_music()
