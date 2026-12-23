# Genera le texture della voragine dell'Inferno (si ripetono senza cuciture). Serve numpy (va bene il Python di Blender):
#
#   blender -b --factory-startup --python-expr "" -P strumenti/texture_inferno.py -- cartella
#   python strumenti/texture_inferno.py cartella
#
# Roccia.png  RG = normale, B = altezza, A = cavità (1 = aperto, 0 = fessura)
# Suolo.png   RG = normale, B = altezza, A = crepe (1 = dentro la crepa)
# Rumore.png  quattro rumori diversi per fiamme, fluidi e foschia
import sys, os, zlib, struct
import numpy as np

arg = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
CARTELLA = arg[0] if arg else "."


def png(nome, a):
    a = np.clip(a * 255 + 0.5, 0, 255).astype(np.uint8)
    h, w, c = a.shape
    righe = np.concatenate([np.zeros((h, 1), np.uint8), a.reshape(h, w * c)], axis=1).tobytes()
    def pezzo(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    with open(os.path.join(CARTELLA, nome), "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + pezzo(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if c == 4 else 2, 0, 0, 0)) + pezzo(b"IDAT", zlib.compress(righe, 9)) + pezzo(b"IEND", b""))


def griglia(n):
    v = (np.arange(n) + 0.5) / n
    return np.meshgrid(v, v)          # u (colonne), v (righe)


def perlin(u, v, celle, seme):
    """rumore a gradiente periodico, circa -1..1"""
    cu, cv = (celle, celle) if np.isscalar(celle) else celle
    g = np.random.default_rng(seme).uniform(0, 2 * np.pi, (cv, cu))
    x, y = u * cu, v * cv
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - x0, y - y0
    def d(i, j):
        a = g[(y0 + j) % cv, (x0 + i) % cu]
        return np.cos(a) * (fx - i) + np.sin(a) * (fy - j)
    sx, sy = fx**3 * (fx * (fx * 6 - 15) + 10), fy**3 * (fy * (fy * 6 - 15) + 10)
    a = d(0, 0) + sx * (d(1, 0) - d(0, 0)); b = d(0, 1) + sx * (d(1, 1) - d(0, 1))
    return (a + sy * (b - a)) * 1.5


def fbm(u, v, celle, ottave, seme, cresta=False, k=0.5):
    s, a, tot = 0, 1.0, 0
    for i in range(ottave):
        n = perlin(u, v, celle * 2**i, seme + i)
        s = s + a * ((1 - np.abs(n)) ** 2 if cresta else n); tot += a; a *= k
    return s / tot


def celle(u, v, n, seme):
    """Worley periodico: distanza dal punto più vicino, distanza dal bordo tra celle, valore casuale della cella"""
    r = np.random.default_rng(seme); px, py, val = r.uniform(0.1, 0.9, (n, n)), r.uniform(0.1, 0.9, (n, n)), r.uniform(0, 1, (n, n))
    x, y = u * n, v * n; cx, cy = np.floor(x).astype(int), np.floor(y).astype(int)
    d1, d2 = np.full(u.shape, 9.0), np.full(u.shape, 9.0); id1 = np.zeros(u.shape)
    for j in range(-1, 2):
        for i in range(-1, 2):
            a, b = (cy + j) % n, (cx + i) % n
            d = np.hypot(cx + i + px[a, b] - x, cy + j + py[a, b] - y)
            m = d < d1
            d2 = np.where(m, d1, np.minimum(d2, d)); id1 = np.where(m, val[a, b], id1); d1 = np.where(m, d, d1)
    return d1, d2 - d1, id1


def norma(a, p=0.5):
    lo, hi = np.percentile(a, p), np.percentile(a, 100 - p)
    return np.clip((a - lo) / (hi - lo), 0, 1)


def normale(h, forza):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * forza; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * forza
    l = np.sqrt(dx * dx + dy * dy + 1)
    return -dx / l * 0.5 + 0.5, -dy / l * 0.5 + 0.5


def sfoca(a, s):
    n = a.shape[0]; f = np.fft.fftfreq(n)
    g = np.exp(-2 * (np.pi * s) ** 2 * (f[:, None] ** 2 + f[None, :] ** 2))
    return np.real(np.fft.ifft2(np.fft.fft2(a) * g))


def facce(u, v, nu, nv, seme, pendenza=1.0):
    """roccia spaccata: ogni cella è una faccia piana, inclinata a caso, con la sua altezza"""
    r = np.random.default_rng(seme); px, py = r.uniform(0.02, 0.98, (nv, nu)), r.uniform(0.02, 0.98, (nv, nu)); val = r.uniform(0, 1, (nv, nu)); gx, gy = r.normal(0, 1, (nv, nu)), r.normal(0, 1, (nv, nu))
    x, y = u * nu, v * nv; cx, cy = np.floor(x).astype(int), np.floor(y).astype(int)
    d1 = np.full(u.shape, 9.0); h = np.zeros(u.shape)
    for j in range(-2, 3):
        for i in range(-2, 3):
            a, b = (cy + j) % nv, (cx + i) % nu; ex, ey = x - (cx + i + px[a, b]), y - (cy + j + py[a, b])
            d = np.abs(ex) * 0.55 + np.hypot(ex, ey) * 0.6 + np.abs(ey) * 0.35          # bordi spezzati, non esagoni regolari
            m = d < d1; d1 = np.where(m, d, d1); h = np.where(m, val[a, b] + pendenza * (gx[a, b] * ex + gy[a, b] * ey), h)
    return h


def roccia(n=1024):
    u, v = griglia(n)
    w1, w2 = fbm(u, v, 3, 6, 10, k=0.55), fbm(u, v, 3, 6, 20, k=0.55)
    a, b = u + 0.075 * w1, v + 0.060 * w2
    grandi = facce(a, b, 3, 5, 31, 0.55); medie = facce(a + 0.02 * w2, b, 7, 12, 32, 0.60); piccole = facce(a, b + 0.02 * w1, 17, 27, 33, 0.60)
    strati = perlin(a + 0.05 * w2, b, (2, 15), 51) * 0.6 + perlin(a, b, (5, 38), 52) * 0.4      # banchi quasi orizzontali
    h = 0.40 * grandi + 0.26 * medie + 0.11 * piccole + 0.16 * strati + 0.30 * fbm(a, b, 5, 6, 40, cresta=True, k=0.55) + 0.12 * fbm(u, v, 28, 4, 60)
    _, bordo, _ = celle(a + 0.05 * w2, b + 0.05 * w1, 3, 71)                   # poche fessure lunghe, che nascono e si perdono
    h -= 0.30 * np.exp(-(bordo / 0.022) ** 2) * np.clip(fbm(u, v, 4, 3, 72) * 3.0 + 0.1, 0, 1)
    h = norma(sfoca(h, 0.8))
    nx, ny = normale(h, 8.5)
    cav = norma(h - sfoca(h, 7)) * 0.55 + norma(h - sfoca(h, 26)) * 0.45; cav = np.clip(0.16 + 1.15 * cav, 0, 1)
    png("Roccia.png", np.dstack([nx, ny, h, cav]))


def suolo(n=1024):
    u, v = griglia(n)
    w1, w2 = fbm(u, v, 4, 6, 110, k=0.6), fbm(u, v, 4, 6, 120, k=0.6)
    a, b = u + 0.060 * w1, v + 0.060 * w2
    _, bordo, val = celle(a, b, 5, 131)
    _, bordo2, _ = celle(a + 0.02 * w2, b, 14, 132)
    dove = np.clip(fbm(u, v, 3, 4, 135) * 2.6 + 0.55, 0, 1)                     # le crepe si aprono e si chiudono
    crepe = np.exp(-(bordo / (0.012 + 0.055 * dove)) ** 2) * np.clip(dove * 1.6, 0, 1); fini = np.exp(-(bordo2 / 0.055) ** 2) * norma(fbm(u, v, 5, 3, 133)) ** 2
    sassi_d, _, sv = celle(u + 0.01 * w1, v, 46, 134)
    sassi = np.clip(1 - (sassi_d / (0.12 + 0.30 * sv)) ** 2, 0, 1) ** 0.7 * (sv > 0.72)
    h = 0.42 * norma(fbm(a, b, 5, 7, 140, k=0.58)) + 0.14 * facce(a, b, 9, 9, 141, 0.5) + 0.16 * sassi + 0.18 * norma(fbm(u, v, 50, 3, 150))
    h = norma(h - 0.36 * crepe - 0.10 * fini)
    nx, ny = normale(sfoca(h, 0.8), 7.0)
    png("Suolo.png", np.dstack([nx, ny, h, np.clip(crepe + 0.35 * fini, 0, 1)]))


def rumore(n=256):
    u, v = griglia(n)
    png("Rumore.png", np.dstack([norma(fbm(u, v, 4, 5, 210)), norma(fbm(u, v, 4, 5, 220, cresta=True)), norma(celle(u + 0.03 * fbm(u, v, 5, 3, 230), v, 7, 231)[0]), norma(fbm(u, v, 9, 4, 240))]))


os.makedirs(CARTELLA, exist_ok=True)
for nome, fai in (("roccia", roccia), ("suolo", suolo), ("rumore", rumore)):      # dopo la cartella si può dire quali rifare (in più processi insieme)
    if len(arg) < 2 or nome in arg[1:]: fai()
print("[texture] scritte in", CARTELLA)
