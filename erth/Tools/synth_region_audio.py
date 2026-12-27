"""지역 배경음 5곡 + 동굴 효과음 5개를 numpy 로 직접 합성해 Assets/Erth/Resources/Audio 에 쓴다.
외부 모델 · 샘플 없이 사인 · 배음 · 걸러낸 잡음만 쓴다. 루프 곡은 모든 소리가 곡 길이로 '감겨서' 쓰이고
(꼬리가 처음으로 이어짐) 잔향도 원형 합성곱이라 끝과 처음이 부드럽게 이어진다.
실행: python Tools/synth_region_audio.py  (기존 파일은 덮어쓰지 않고 이미 있으면 건너뛴다. --force 로 다시 굽는다)"""
import os
import sys
import wave

import numpy as np

R = 22050
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Erth", "Resources", "Audio")
TARGET_RMS_DB = -23.5   # 기존 music_field(-24.1 dB) 와 같은 크기
PEAK_LIMIT = 0.70


def hz(m):
    return 440.0 * 2.0 ** ((m - 69) / 12.0)


def put(buf, t, sig, wrap=True):
    """sig 를 t초 자리에 더한다. wrap 이면 곡 끝을 넘는 꼬리가 처음으로 이어진다."""
    n = len(buf)
    s = int(round(t * R)) % n if wrap else int(round(t * R))
    idx = (np.arange(len(sig)) + s)
    if wrap:
        idx %= n
        np.add.at(buf, idx, sig)
    else:
        e = min(n, s + len(sig))
        buf[s:e] += sig[: e - s]


def tt(dur):
    return np.arange(int(dur * R)) / R


def fade(sig, a=0.004, b=0.004):
    sig = sig.copy()
    na, nb = int(a * R), int(b * R)
    if na:
        sig[:na] *= np.linspace(0, 1, na)
    if nb:
        sig[-nb:] *= np.linspace(1, 0, nb)
    return sig


def pluck(m, dur, amp=1.0, decay=5.0, bright=1.0):
    t = tt(dur)
    f = hz(m)
    s = np.sin(2 * np.pi * f * t) + 0.45 * bright * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t * 8) \
        + 0.2 * bright * np.sin(2 * np.pi * 3 * f * t) * np.exp(-t * 12)
    return fade(s * np.exp(-t * decay) * amp, 0.004, 0.02)


def bell(m, dur, amp=1.0, decay=3.0):
    t = tt(dur)
    f = hz(m)
    s = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 4) \
        + 0.18 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 7)
    return fade(s * np.exp(-t * decay) * amp, 0.003, 0.05)


def pad(ms, dur, amp=1.0, attack=1.0, release=1.5, detune=0.003):
    t = tt(dur)
    s = np.zeros_like(t)
    for m in ms:
        f = hz(m)
        for d in (-detune, 0.0, detune):
            ff = f * (1 + d)
            s += np.sin(2 * np.pi * ff * t) + 0.3 * np.sin(2 * np.pi * 2 * ff * t) + 0.1 * np.sin(2 * np.pi * 3 * ff * t)
    env = np.ones_like(t)
    na, nr = int(attack * R), int(release * R)
    env[:na] = np.sin(np.linspace(0, np.pi / 2, na)) ** 2
    env[-nr:] = np.minimum(env[-nr:], np.cos(np.linspace(0, np.pi / 2, nr)) ** 2)
    return s * env * amp / (3 * max(1, len(ms)))


def square_lead(m, dur, amp=1.0, decay=3.0):
    t = tt(dur)
    f = hz(m)
    s = np.sin(2 * np.pi * f * t) + 0.33 * np.sin(2 * np.pi * 3 * f * t) + 0.2 * np.sin(2 * np.pi * 5 * f * t)
    return fade(s * np.exp(-t * decay) * amp, 0.004, 0.03)


def bass(m, dur, amp=1.0, decay=4.0):
    t = tt(dur)
    f = hz(m)
    s = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * 2 * f * t)
    return fade(s * np.exp(-t * decay) * amp, 0.005, 0.03)


def band_noise(n, lo, hi, seed):
    """n 샘플 길이로 정확히 반복되는 대역 잡음 (FFT 에서 만든다)."""
    rng = np.random.default_rng(seed)
    spec = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / R)
    mask = np.clip((f - lo) / max(lo * 0.3, 1), 0, 1) * np.clip((hi - f) / max(hi * 0.3, 1), 0, 1)
    x = np.fft.irfft(spec * mask, n)
    return x / (np.abs(x).max() + 1e-9)


def burst_noise(dur, lo, hi, seed, decay=20.0):
    n = int(dur * R)
    x = band_noise(n, lo, hi, seed) * np.exp(-tt(dur) * decay)
    return fade(x, 0.001, 0.005)


def reverb(x, seconds, wet, seed=7):
    """원형 합성곱 잔향: 곡 끝의 꼬리가 처음으로 이어진다."""
    n = len(x)
    rng = np.random.default_rng(seed)
    m = int(seconds * R)
    t = np.arange(m) / R
    ir = rng.standard_normal(m) * np.exp(-t * (6.9 / seconds))
    k = np.ones(8) / 8
    ir = np.convolve(ir, k, mode="same")
    ir /= np.sqrt((ir ** 2).sum())
    irp = np.zeros(n)
    irp[:m] = ir
    y = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(irp), n)
    return x * (1 - wet) + y * wet


def finalize_loop(x):
    """시작이 0 근처 · 올라가는 곳이 되게 굴려서 이음새를 맞추고 음량을 맞춘다."""
    x = x - x.mean()
    # 곡 안에서 값이 0 에 가장 가깝고 올라가는 자리를 시작점으로
    lim = int(len(x) * 0.2)
    cand = [i for i in range(1, lim) if x[i - 1] < 0 <= x[i]]
    best = min(cand, key=lambda i: abs(x[i]) + abs(x[i - 1]))
    x = np.roll(x, -best)
    rms = np.sqrt((x ** 2).mean())
    x = x * (10 ** (TARGET_RMS_DB / 20) / rms)
    # 순간 큰 소리만 부드럽게 눌러 평균 음량은 유지한다
    x = np.tanh(x / PEAK_LIMIT) * PEAK_LIMIT
    return x


def write(name, x, force):
    path = os.path.join(OUT, name + ".wav")
    if os.path.exists(path) and not force:
        print("건너뜀(이미 있음):", name)
        return
    pcm = np.clip(np.round(x * 32767), -32768, 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(R)
        w.writeframes(pcm.tobytes())
    rms = 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)
    print("%-16s %5.1fs peak %.3f rms %.1f dB" % (name, len(x) / R, np.abs(x).max(), rms))


def song(bpm, bars, make):
    spb = 60.0 / bpm
    n = int(round(bars * 4 * spb * R))
    buf = np.zeros(n)
    make(buf, spb)
    return buf


# ---------------------------------------------------------------- 바다: 잔잔한 파도, 하프 아르페지오
def sea(buf, spb):
    n = len(buf)
    chords = [[60, 64, 67, 71], [57, 60, 64, 67], [53, 57, 60, 64], [55, 59, 62, 64],
              [60, 64, 67, 71], [52, 55, 59, 62], [53, 57, 60, 64], [55, 60, 62, 67]]
    roots = [36, 33, 41, 43, 36, 40, 41, 43]
    mel = [[(76, 0, 2), (74, 2, 1), (72, 3, 1)], [(69, 0, 3), (72, 3, 1)], [(72, 0, 2), (69, 2, 2)], [(71, 0, 2), (74, 2, 2)],
           [(76, 0, 2), (79, 2, 2)], [(76, 0, 1.5), (74, 1.5, 0.5), (71, 2, 2)], [(72, 0, 2), (69, 2, 1), (72, 3, 1)], [(74, 0, 2), (67, 2, 2)]]
    arp = [0, 1, 2, 3, 2, 1, 2, 1]
    for b in range(8):
        t0 = b * 4 * spb
        put(buf, t0, pad(chords[b], 4 * spb + 1.2, 0.5, 1.2, 1.2))
        put(buf, t0, bass(roots[b], 4 * spb * 0.9, 0.55, 1.6))
        for i, a in enumerate(arp):
            put(buf, t0 + i * 0.5 * spb, pluck(chords[b][a] + 12, 1.4, 0.22, 3.2))
        for st, m, ln in mel[b]:
            put(buf, t0 + st * spb, bell(m, ln * spb + 1.5, 0.2, 1.6))
    # 파도: 2마디마다 한 번 부풀었다 가라앉는 낮은 잡음 (곡 길이 안에 정수 번 반복)
    tt_ = np.arange(n) / R
    cycles = 4
    swell = (0.5 - 0.5 * np.cos(2 * np.pi * cycles * tt_ / (n / R))) ** 1.5
    buf += band_noise(n, 150, 1800, 3) * swell * 0.10
    buf += band_noise(n, 2500, 6000, 4) * swell * 0.015


# ---------------------------------------------------------------- 시장: 경쾌한 뿅뿅 통통
def market(buf, spb):
    n = len(buf)
    prog = [("C", 36), ("F", 41), ("G", 43), ("C", 36), ("C", 36), ("A", 33), ("F", 41), ("G", 43)] * 2
    tri = {"C": [60, 64, 67], "F": [60, 65, 69], "G": [59, 62, 67], "A": [60, 64, 69]}
    mel = [
        [(0, 76, .5), (.5, 72, .5), (1, 76, .5), (1.5, 79, .5), (2, 76, 1), (3, 72, 1)],
        [(0, 77, .5), (.5, 72, .5), (1, 77, .5), (1.5, 81, .5), (2, 77, 1), (3, 72, 1)],
        [(0, 74, .5), (.5, 71, .5), (1, 74, .5), (1.5, 79, .5), (2, 74, 1), (3, 71, 1)],
        [(0, 72, 1), (1, 76, 1), (2, 79, 2)],
        [(0, 79, .5), (.5, 76, .5), (1, 72, .5), (1.5, 76, .5), (2, 79, 1), (3, 84, 1)],
        [(0, 81, .5), (.5, 76, .5), (1, 72, .5), (1.5, 76, .5), (2, 81, 1), (3, 76, 1)],
        [(0, 77, .5), (.5, 81, .5), (1, 84, .5), (1.5, 81, .5), (2, 77, 2)],
        [(0, 74, .5), (.5, 77, .5), (1, 79, .5), (1.5, 83, .5), (2, 79, 1), (3, 67, 1)],
    ]
    for b in range(16):
        t0 = b * 4 * spb
        name, root = prog[b]
        for beat, m in ((0, root), (2, root + 7)):
            put(buf, t0 + beat * spb, bass(m, spb * 0.9, 0.7, 6.0))
        for beat in (1, 3):
            for m in tri[name]:
                put(buf, t0 + beat * spb, pluck(m, 0.3, 0.16, 12.0, 0.6))
        for i in range(8):
            if i % 2 == 1:
                put(buf, t0 + (i + 0.5) * 0.5 * spb, burst_noise(0.04, 5000, 9000, 11 + i, 60.0) * 0.12)
        for st, m, ln in mel[b % 8]:
            sig = pluck(m, ln * spb + 0.4, 0.34, 7.0, 1.2)
            put(buf, t0 + st * spb, sig)
            if b >= 8:
                put(buf, t0 + st * spb, bell(m + 12, ln * spb + 0.6, 0.08, 5.0))


# ---------------------------------------------------------------- 축제: 밝고 들뜸
def festival(buf, spb):
    prog = [("D", 38, [62, 66, 69]), ("A", 45, [61, 64, 69]), ("B", 47, [62, 66, 71]), ("G", 43, [62, 67, 71])] * 2 \
        + [("D", 38, [62, 66, 69]), ("A", 45, [61, 64, 69]), ("G", 43, [62, 67, 71]), ("A", 45, [61, 64, 69])] \
        + [("D", 38, [62, 66, 69]), ("A", 45, [61, 64, 69]), ("G", 43, [62, 67, 71]), ("A", 45, [61, 64, 69])]
    m1 = [[(0, 78, .5), (.5, 81, .5), (1, 86, 1), (2, 85, .5), (2.5, 81, .5), (3, 78, 1)],
          [(0, 81, .5), (.5, 85, .5), (1, 88, 1), (2, 85, .5), (2.5, 81, .5), (3, 76, 1)],
          [(0, 83, .5), (.5, 86, .5), (1, 90, 1), (2, 86, .5), (2.5, 83, .5), (3, 78, 1)],
          [(0, 79, .5), (.5, 83, .5), (1, 86, 1), (2, 83, .5), (2.5, 79, .5), (3, 74, 1)]]
    m2 = [[(0, 79, .5), (.5, 83, .5), (1, 86, .5), (1.5, 83, .5), (2, 79, 2)],
          [(0, 81, .5), (.5, 85, .5), (1, 88, .5), (1.5, 85, .5), (2, 81, 1), (3, 85, 1)],
          [(0, 79, .5), (.5, 83, .5), (1, 86, 1), (2, 83, .5), (2.5, 79, .5), (3, 83, 1)],
          [(0, 81, .5), (.5, 85, .5), (1, 88, 1), (2, 85, 1), (3, 81, 1)]]
    for b in range(16):
        t0 = b * 4 * spb
        name, root, tri = prog[b]
        for i in range(4):
            put(buf, t0 + i * spb, bass(root + (12 if i % 2 else 0), spb * 0.7, 0.6, 7.0))
            for m in tri:
                put(buf, t0 + (i + 0.5) * spb, pluck(m, 0.25, 0.1, 14.0, 0.5))
        for beat in (1, 3):
            put(buf, t0 + beat * spb, burst_noise(0.09, 1200, 6500, 20 + b, 28.0) * 0.55)
        for i in range(16):
            put(buf, t0 + i * 0.25 * spb, burst_noise(0.025, 6000, 10000, 40 + i, 90.0) * (0.1 if i % 4 else 0.16))
        phrase = (m1 if b < 8 else m2)[b % 4]
        for st, m, ln in phrase:
            put(buf, t0 + st * spb, square_lead(m, ln * spb + 0.3, 0.2, 4.0))
            if b >= 4:
                put(buf, t0 + st * spb, bell(m + 12, ln * spb + 0.5, 0.07, 5.0))
        if b % 4 == 3:
            for k, m in enumerate((98, 102, 105, 110)):
                put(buf, t0 + (3 + k * 0.25) * spb, bell(m - 12, 0.5, 0.08, 6.0))


# ---------------------------------------------------------------- 재의 왕국: 낮고 쓸쓸
def ash(buf, spb):
    n = len(buf)
    chords = [[45, 52, 57, 60], [41, 48, 53, 57], [50, 53, 57, 62], [45, 52, 57, 60],
              [45, 52, 57, 60], [41, 48, 53, 57], [40, 47, 52, 59], [45, 52, 57, 60]]
    mel = [[(76, 1, 3)], [(72, 0, 2), (69, 2, 2)], [(74, 0, 3), (72, 3, 1)], [(69, 1, 3)],
           [(76, 0, 2), (79, 2, 2)], [(77, 0, 3), (76, 3, 1)], [(76, 0, 2), (71, 2, 2)], [(69, 0, 4)]]
    for b in range(8):
        t0 = b * 4 * spb
        put(buf, t0 - 0.5, pad(chords[b], 4 * spb + 2.0, 0.55, 1.6, 1.8, 0.004))
        put(buf, t0, bass(chords[b][0] - 12, 4 * spb, 0.5, 0.9))
        for st, m, ln in mel[b]:
            put(buf, t0 + st * spb, bell(m, ln * spb + 2.0, 0.17, 1.0))
    t_ = np.arange(n) / R
    wind = band_noise(n, 90, 700, 5) * (0.55 + 0.45 * np.sin(2 * np.pi * 3 * t_ / (n / R) + 1.0))
    buf += wind * 0.10
    rng = np.random.default_rng(9)
    for _ in range(26):   # 꺼져 가는 불씨 소리
        put(buf, rng.uniform(0, n / R), burst_noise(0.015, 3000, 8000, int(rng.integers(1000)), 120.0) * rng.uniform(0.04, 0.1))


# ---------------------------------------------------------------- 틈새 동굴: 낮은 울림 + 물방울 (긴장 약하게)
def cave(buf, spb):
    n = len(buf)
    drone = [28, 35, 40, 47]
    for h in range(2):
        t0 = h * 4 * 4 * spb
        put(buf, t0 - 1.0, pad(drone, 16 * spb + 3.0, 0.5, 3.0, 3.0, 0.004))
    for b in range(8):
        t0 = b * 4 * spb
        put(buf, t0, bass(40 if b % 2 == 0 else 35, 4 * spb * 0.8, 0.28, 0.6))
    rng = np.random.default_rng(21)
    scale = [64, 67, 69, 71, 74, 76]
    ts = 0.0
    last = n / R
    while ts < last - 3:
        ts += rng.uniform(1.4, 3.4) * spb * 1.2
        m = int(rng.choice(scale))
        d = pluck(m + 12, 0.7, 0.22, 7.0, 0.3)
        for k, g in enumerate((1.0, 0.38, 0.14)):
            put(buf, ts + k * 0.47, d * g)
    for b in (0, 4):   # 4마디마다 낮은 세 음
        for k, m in enumerate((52, 55, 59)):
            put(buf, b * 4 * spb + (1 + k * 1.5) * spb, pluck(m, 2.5, 0.35, 1.4, 0.6))
    t_ = np.arange(n) / R
    buf += band_noise(n, 40, 240, 6) * (0.6 + 0.4 * np.sin(2 * np.pi * 2 * t_ / (n / R))) * 0.14


SONGS = {
    "music_sea": (66, 8, sea, 2.6, 0.28),
    "music_market": (120, 16, market, 0.7, 0.10),
    "music_festival": (132, 16, festival, 0.8, 0.10),
    "music_ash": (56, 8, ash, 3.0, 0.32),
    "music_cave": (50, 8, cave, 3.2, 0.34),
}


# ---------------------------------------------------------------- 효과음
def sfx_fix(x, peak=PEAK_LIMIT):
    x = x - np.mean(x[:50])
    x = x * (peak / np.abs(x).max())
    return fade(x, 0.003, 0.02)


def cave_door():
    n = int(1.2 * R)
    t = np.arange(n) / R
    rum = band_noise(n, 40, 900, 31) * np.exp(-t * 1.5) * np.minimum(1, t / 0.05)
    low = np.sin(2 * np.pi * (80 - 30 * t) * t) * np.exp(-t * 2.2) * 0.8
    scrape = band_noise(n, 600, 2500, 32) * np.exp(-((t - 0.3) / 0.25) ** 2) * 0.25
    x = rum * 0.8 + low + scrape
    thud = np.zeros(n)
    put(thud, 0.85, np.sin(2 * np.pi * 55 * tt(0.3)) * np.exp(-tt(0.3) * 14) * 0.9, False)
    return sfx_fix(x + thud, 0.22)


def cave_spike():
    n = int(0.28 * R)
    t = np.arange(n) / R
    x = band_noise(n, 2500, 9000, 41) * np.exp(-t * 28) * 0.8
    x += np.sin(2 * np.pi * (2200 - 3500 * t) * t) * np.exp(-t * 22) * 0.6
    x += np.sin(2 * np.pi * 140 * t) * np.exp(-t * 30) * 0.5
    return sfx_fix(x, 0.36)


def cave_chest():
    n = int(1.15 * R)
    x = np.zeros(n)
    t = tt(0.3)
    creak = np.sin(2 * np.pi * np.cumsum(190 + 90 * t / 0.3 + 12 * np.sin(2 * np.pi * 14 * t)) / R) * 0.4 \
        + np.sin(2 * np.pi * np.cumsum(2 * (190 + 90 * t / 0.3)) / R) * 0.15
    put(x, 0.0, fade(creak * np.minimum(1, t / 0.05) * np.exp(-t * 3), 0.01, 0.06), False)
    for k, m in enumerate((84, 88, 91, 96)):
        put(x, 0.32 + k * 0.09, bell(m, 0.7, 0.45, 4.5), False)
    put(x, 0.32, bass(48, 0.4, 0.3, 8.0), False)
    return sfx_fix(x, 0.26)


def cave_spring():
    n = int(1.3 * R)
    x = np.zeros(n)
    rng = np.random.default_rng(51)
    for k in range(9):
        st = 0.03 + k * 0.1
        f0 = rng.uniform(500, 900)
        t = tt(0.11)
        put(x, st, np.sin(2 * np.pi * np.cumsum(f0 * (1 + 2.2 * t / 0.11)) / R) * np.exp(-t * 28) * 0.4, False)
    for k, m in enumerate((72, 76, 79, 84)):
        put(x, 0.35 + k * 0.12, bell(m, 0.8, 0.4, 3.5), False)
    put(x, 0.35, pad([60, 67, 72], 0.9, 0.7, 0.2, 0.5), False)
    x += band_noise(n, 3000, 7000, 52) * 0.05 * np.exp(-np.arange(n) / R * 2)
    return sfx_fix(x, 0.24)


def cave_boss():
    n = int(1.6 * R)
    x = np.zeros(n)
    for k, st in enumerate((0.0, 0.42)):
        t = tt(0.5)
        drum = np.sin(2 * np.pi * np.cumsum(90 - 120 * t) / R) * np.exp(-t * 7) + 0.4 * band_noise(len(t), 60, 600, 61 + k) * np.exp(-t * 14)
        put(x, st, drum * 0.9, False)
    t = tt(1.0)
    sw = np.minimum(1, t / 0.5) * np.cos(np.linspace(0, np.pi / 2, len(t))) ** 0.5
    low = np.sin(2 * np.pi * 55 * t) + 0.5 * np.sin(2 * np.pi * 82.5 * t) + 0.3 * np.sin(2 * np.pi * 110 * t)
    put(x, 0.55, low * sw * 0.55, False)
    x += band_noise(n, 40, 400, 63) * np.exp(-np.arange(n) / R * 1.4) * 0.3
    return sfx_fix(x, 0.26)


def main():
    force = "--force" in sys.argv
    for name, (bpm, bars, fn, rt, wet) in SONGS.items():
        x = reverb(song(bpm, bars, fn), rt, wet)
        write(name, finalize_loop(x), force)
    for name, fn in (("cave_door", cave_door), ("cave_spike", cave_spike), ("cave_chest", cave_chest),
                     ("cave_spring", cave_spring), ("cave_boss", cave_boss)):
        write(name, fn(), force)


if __name__ == "__main__":
    main()
