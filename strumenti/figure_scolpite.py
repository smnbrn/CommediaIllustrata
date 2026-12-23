# Figure scolpite come volumi continui (campi di distanze), per chi si vede da vicino: le teste dei giganti e di Minosse, Dante e Virgilio interi.
# Le forme si fondono morbidamente fra loro; capelli e barba sono ciocche che cadono secondo la gravità e non entrano nella pelle.
# Coordinate della testa: x di lato, -y avanti, z in alto; l'attacco del collo è in (0,0,0) e la sommità del cranio a circa z = 0,13.
# Prova da sola:  blender -b --factory-startup -P strumenti/figure_scolpite.py -- prova.png [poeti]
import math, sys
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree


# ---------- campi di distanze (vettoriali su x, y, z) ----------

def ell(p, c, r):
    q = [(p[i] - c[i]) / r[i] for i in range(3)]
    a = np.sqrt(q[0] ** 2 + q[1] ** 2 + q[2] ** 2) + 1e-9
    g = np.sqrt(sum((q[i] / r[i]) ** 2 for i in range(3))) + 1e-9
    return a * (a - 1) / g

def cap(p, a, b, ra, rb):
    d = [b[i] - a[i] for i in range(3)]; n = sum(x * x for x in d) + 1e-12
    h = np.clip(sum((p[i] - a[i]) * d[i] for i in range(3)) / n, 0, 1)
    return np.sqrt(sum((p[i] - a[i] - h * d[i]) ** 2 for i in range(3))) - (ra + (rb - ra) * h)

def unisci(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25

def togli(a, b, k): return -unisci(-a, b, k)
def incrocia(a, b, k): return -unisci(-a, -b, k)

OCCHIO, R_OCCHIO = (0.0188, -0.0462, 0.0548), 0.0102

def pelle_testa(p, eta=1.0):
    """distanza dalla pelle; eta = quanto sono segnate le rughe"""
    x, y, z = p; X = np.sqrt(x * x + 1e-7); s = (X, y, z)
    d = ell(s, (0, 0.008, 0.077), (0.050, 0.061, 0.054))                                             # cranio
    d = unisci(d, ell(s, (0, -0.013, 0.052), (0.0425, 0.046, 0.055)), 0.020)                         # faccia
    d = unisci(d, ell(s, (0, -0.019, 0.013), (0.0365, 0.036, 0.025)), 0.018)                         # mandibola
    d = unisci(d, ell(s, (0.007, -0.049, 0.0005), (0.0110, 0.0110, 0.0105)), 0.013)                  # mento
    d = unisci(d, ell(s, (0.0300, -0.0405, 0.0400), (0.0135, 0.0125, 0.0085)), 0.013)                # zigomi
    d = unisci(d, ell(s, (0, -0.049, 0.018), (0.021, 0.0175, 0.0140)), 0.012)                        # bocca, il rilievo dei denti
    d = togli(d, ell(s, (0.0375, -0.036, 0.0205), (0.010, 0.017, 0.013)), 0.014)                     # guance scavate
    d = togli(d, ell(s, (0.0190, -0.0675, 0.0545), (0.0128, 0.0150, 0.0084)), 0.007)                 # orbite
    d = unisci(d, cap(s, (0.0365, -0.0400, 0.0665), (0.0095, -0.0570, 0.0650), 0.0062, 0.0074), 0.008)      # arcate
    d = unisci(d, cap(s, (0.0, -0.0560, 0.0640), (0.0, -0.0680, 0.0500), 0.0062, 0.0068), 0.008)     # radice e gobba del naso
    d = unisci(d, cap(s, (0.0, -0.0680, 0.0510), (0.0, -0.0745, 0.0365), 0.0062, 0.0078), 0.005)
    d = unisci(d, ell(s, (0.0, -0.0765, 0.0352), (0.0086, 0.0082, 0.0074)), 0.004)                   # punta
    d = unisci(d, ell(s, (0.0098, -0.0698, 0.0338), (0.0062, 0.0088, 0.0062)), 0.0035)               # ali
    d = togli(d, ell(s, (0.0052, -0.0755, 0.0282), (0.0032, 0.0052, 0.0036)), 0.0020)                # narici
    d = togli(d, cap(s, (0.0135, -0.0665, 0.0330), (0.0225, -0.0545, 0.0105), 0.0014, 0.0010), 0.0055 * eta)    # piega fra naso e bocca
    # palpebre: due gusci attorno all'occhio, con la piega sopra; quella alta scende verso il naso (sguardo cupo)
    so = np.sqrt((X - OCCHIO[0]) ** 2 + (y - OCCHIO[1]) ** 2 + (z - OCCHIO[2]) ** 2); q = X - OCCHIO[0]
    alto = incrocia(so - (R_OCCHIO + 0.0016), -(z - OCCHIO[2] - 0.0024 - 0.16 * q + 13.0 * q * q), 0.0010)
    basso = incrocia(so - (R_OCCHIO + 0.0014), z - OCCHIO[2] + 0.0046 - 12.0 * q * q, 0.0010)
    d = unisci(d, unisci(alto, basso, 0.0015), 0.0030)
    d = togli(d, cap(s, (0.0085, -0.0590, 0.0455), (0.0270, -0.0520, 0.0430), 0.0010, 0.0010), 0.0045 * eta)    # borse
    d = np.maximum(d, -(so - R_OCCHIO + 0.0004))                                                     # posto per il globo
    # labbra
    d = unisci(d, cap(s, (0.0030, -0.0672, 0.0186), (0.0160, -0.0590, 0.0152), 0.0032, 0.0018), 0.0035)
    d = unisci(d, cap(s, (0.0, -0.0662, 0.0102), (0.0145, -0.0585, 0.0132), 0.0040, 0.0020), 0.0035)
    d = togli(d, ell(s, (0, -0.0690, 0.0148), (0.0158, 0.0120, 0.0013)), 0.0016)
    d = unisci(d, ell(s, (0.0505, 0.008, 0.0500), (0.0060, 0.0120, 0.0165)), 0.004)                  # orecchie
    d = unisci(d, cap(s, (0, 0.002, 0.012), (0, 0.014, -0.075), 0.0405, 0.0465), 0.014)              # collo e suoi muscoli
    d = unisci(d, cap(s, (0.0360, 0.012, 0.030), (0.0110, -0.026, -0.062), 0.0100, 0.0085), 0.009)
    d = unisci(d, ell(s, (0, -0.036, -0.022), (0.0075, 0.0085, 0.0105)), 0.008)                      # pomo d'Adamo
    # rughe: fronte, fra le sopracciglia, grana irregolare
    fr = np.clip((-y - 0.020) / 0.02, 0, 1)
    f = np.exp(-((z - 0.0870) / 0.0095) ** 2) * fr * np.exp(-(x / 0.030) ** 2)
    d = d + eta * 0.00085 * f * np.sin(z * 1150 + 1.6 * np.cos(x * 95) + 0.5 * np.sin(x * 210))
    f = np.exp(-((z - 0.0690) / 0.0075) ** 2) * fr * np.exp(-((X - 0.0045) / 0.0022) ** 2)
    d = d + eta * 0.0016 * f
    f = np.exp(-(((X - 0.0365) / 0.007) ** 2 + ((z - 0.0545) / 0.010) ** 2)) * fr
    d = d + eta * 0.0006 * f * np.sin((z - 0.0545) * 1500 + X * 260)
    return d + 0.00055 * np.sin(x * 171 + 1.3 + 3 * np.sin(z * 67)) * np.sin(y * 149 + z * 83) * np.sin(z * 163 + x * 41)


# ---------- ciocche ----------

class Campo:
    """la distanza dalla pelle già calcolata sulla griglia, letta con interpolazione lineare"""
    def __init__(self, dati, lo, voxel): self.a, self.lo, self.k, self.n = dati, [float(x) for x in lo], 1.0 / voxel, dati.shape
    def __call__(self, v):
        i, f = [0, 0, 0], [0, 0, 0]
        for j in range(3): q = min(max((v[j] - self.lo[j]) * self.k, 0.0), self.n[j] - 1.001); i[j] = int(q); f[j] = q - i[j]
        c = self.a[i[0]:i[0] + 2, i[1]:i[1] + 2, i[2]:i[2] + 2].tolist(); w = [[c[x][y][0] * (1 - f[2]) + c[x][y][1] * f[2] for y in (0, 1)] for x in (0, 1)]
        return (w[0][0] * (1 - f[1]) + w[0][1] * f[1]) * (1 - f[0]) + (w[1][0] * (1 - f[1]) + w[1][1] * f[1]) * f[0]

def ciocca(radice, verso, g, lunga, r0, onda, fase, _d, distacco, passi=11):
    """una ciocca che esce dalla radice, piega verso il basso e scivola sulla pelle senza entrarci"""
    p, d, pt, passo = Vector(radice), Vector(verso).normalized(), [Vector(radice)], lunga / passi
    for i in range(passi):
        t = i / passi; lat = Vector((math.sin(fase + t * 7.5), math.cos(fase * 1.7 + t * 6.1), math.sin(fase * 2.3 + t * 5.0)))
        d = (d * 0.66 + g * (0.20 + 0.30 * t) + lat * onda).normalized(); q = p + d * passo
        for _ in range(3):      # fuori dalla pelle
            e = _d(q)
            if e >= distacco: break
            h = 1.5e-3; n = Vector((_d(q + Vector((h, 0, 0))) - e, _d(q + Vector((0, h, 0))) - e, _d(q + Vector((0, 0, h))) - e))
            if n.length < 1e-9: break
            q = q + n.normalized() * (distacco - e)
        d = (q - p).normalized(); p = q; pt.append(Vector(p))
    return pt, [r0 * (0.80 + 0.35 * math.sin(math.pi * min(1, i / passi * 1.4))) * (1 - 0.80 * (i / passi) ** 1.8) for i in range(passi + 1)]

def ciocche(g, campo, seme=0, capelli=78, barba=46, lunghi=1.0, fronte=0.60, baffi=True):
    rnd = np.random.RandomState(seme); tutte = []
    cr = Vector((0, 0.008, 0.077)); rr = (0.050, 0.061, 0.054); n = int(capelli * 1.9)
    for i in range(n):
        zz = 1 - 1.45 * (i + 0.5) / n; a = i * 2.39996 + 0.3; s = math.sqrt(max(0, 1 - zz * zz)); u = Vector((s * math.sin(a), s * math.cos(a), zz))
        if u.y < 0.10 and zz < fronte - 0.95 * max(0.0, u.y + 0.45) - 0.25 * abs(u.x): continue          # la fronte e il viso restano liberi
        if zz < -0.30: continue
        r = cr + Vector((u.x * rr[0], u.y * rr[1], u.z * rr[2])) * 1.0
        via = Vector((u.x * 1.1 + 0.25 * math.sin(i * 1.3), u.y * 0.7 + 0.75, 0.25)) if zz > 0.25 else Vector((u.x, u.y + 0.2, -0.2))
        via = (via - u * via.dot(u) * 0.75).normalized() + u * 0.28
        tutte.append((*ciocca(r, via, g, lunghi * (0.105 + 0.040 * rnd.rand() - 0.030 * max(0, -zz)), 0.0076 + 0.0026 * rnd.rand(), 0.17, rnd.rand() * 6.28, campo, 0.0030 + 0.0025 * rnd.rand()), rnd.rand()))
    for i in range(barba):
        t = (i + 0.5) / barba; az = math.radians(-98 + 196 * ((i * 0.61803) % 1.0)); el = math.radians(-52 + 50 * t)
        if abs(az) < 0.50 and el > math.radians(-25): continue                     # bocca libera
        u = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el) + 0.30 * (abs(az) / 1.7) ** 2)).normalized(); q = Vector((0, -0.012, 0.016));
        for _ in range(60):
            e = campo(q)
            if e > -0.0008: break
            q = q + u * max(0.0006, -e * 0.8)
        c = max(0.0, math.cos(az))
        tutte.append((*ciocca(q, u * 0.75 + g * 0.5 + Vector((0, -0.25 * c, 0)), g, lunghi * (0.026 + 0.046 * c ** 1.5) * (0.8 + 0.4 * rnd.rand()), 0.0058 + 0.0016 * rnd.rand(), 0.26, rnd.rand() * 6.28, campo, 0.0018, 9), rnd.rand()))
    for s in (1, -1):
        for j in range(5 if baffi else 0):      # baffi
            x = 0.0015 + 0.0030 * j; r = Vector((s * x, -0.0685 + 0.0010 * j, 0.0242 - 0.0004 * j))
            tutte.append((*ciocca(r, Vector((s * (0.55 + 0.1 * j), -0.25, -0.55)), g, lunghi * (0.026 + 0.004 * j), 0.0034, 0.16, rnd.rand() * 6.28, campo, 0.0016, 8), rnd.rand()))
        for j in range(8):      # sopracciglia
            t = j / 7; r = Vector((s * (0.0085 + 0.0275 * t), -0.0625 + 0.0165 * t ** 1.4, 0.0668 + 0.0030 * math.sin(math.pi * t)))
            pt = [r, r + Vector((s * 0.0045, -0.0012, 0.0022 - 0.0022 * t)), r + Vector((s * 0.0088, 0.0012, 0.0024 - 0.0050 * t))]
            tutte.append((pt, [0.0023, 0.0023, 0.0008], rnd.rand()))
    return tutte


# ---------- dal campo alla mesh ----------

def maglia(nome, campo, lo, voxel, facce, liscia=1):
    import openvdb
    gr = openvdb.FloatGrid(voxel * 6); gr.copyFromArray(np.clip(campo, -voxel * 6, voxel * 6).astype(np.float32), tolerance=0.0)
    vs, tri, quad = gr.convertToPolygons(isovalue=0.0, adaptivity=0.0); vs = vs * voxel + lo
    me = bpy.data.meshes.new(nome); me.from_pydata(vs.tolist(), [], [f[::-1] for f in quad.tolist()] + [f[::-1] for f in tri.tolist()]); me.update()
    ed = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2); et = np.arange(len(me.vertices))      # si tiene solo il pezzo grande
    while True:
        m = np.minimum(et[ed[:, 0]], et[ed[:, 1]]); nu = et.copy(); np.minimum.at(nu, ed[:, 0], m); np.minimum.at(nu, ed[:, 1], m); nu = nu[nu]
        if (nu == et).all(): break
        et = nu
    grande = np.bincount(et).argmax(); bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[int(i)] for i in np.nonzero(et != grande)[0]], context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(nome, me); bpy.context.collection.objects.link(ob); bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    for tipo, p in (('SMOOTH', dict(factor=0.35, iterations=liscia)), ('DECIMATE', dict(ratio=min(1, facce / (2 * max(1, len(me.polygons)))))), ('TRIANGULATE', {})):
        md = ob.modifiers.new("m", tipo)
        for a, v in p.items(): setattr(md, a, v)
        bpy.ops.object.modifier_apply(modifier=md.name)
    ob.select_set(False); return ob

def ombre(me, portata, n=24, forza=1.7):
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); raggi = []
    for i in range(n): zz = 1 - (i + 0.5) / n * 0.95; a = i * 2.39996; r = math.sqrt(1 - zz * zz); raggi.append(Vector((r * math.cos(a), r * math.sin(a), zz)))
    ao = np.empty(len(me.vertices))
    for i, v in enumerate(me.vertices):
        q = v.normal.to_track_quat('Z', 'X'); o = v.co + v.normal * portata * 0.02; oc = 0.0
        for d in raggi:
            t = bvh.ray_cast(o, q @ d, portata)
            if t[0] is not None: oc += 1 - t[3] / portata
        ao[i] = (1 - oc / n) ** forza
    return ao

def unione(nome, pezzi):
    bpy.ops.object.select_all(action='DESELECT')
    for o in pezzi: o.select_set(True)
    bpy.context.view_layer.objects.active = pezzi[0]; bpy.ops.object.join(); pezzi[0].select_set(False); pezzi[0].name = nome; return pezzi[0]

def testa(nome="Testa", g=(0, 0, -1), seme=0, voxel=0.0016, facce=12000, eta=1.0, pelo=(0.13, 0.095, 0.075), pelle=(0.55, 0.46, 0.38), iride=(0.62, 0.38, 0.10), sguardo=(0, -1, -0.12), **kw):
    g = Vector(g).normalized(); lo = np.array([-0.100, -0.125, -0.125]); hi = np.array([0.100, 0.125, 0.155]); n = np.ceil((hi - lo) / voxel).astype(int)
    assi = [lo[i] + np.arange(n[i]) * voxel for i in range(3)]; P = np.meshgrid(*assi, indexing='ij')
    pel = pelle_testa(P, eta).astype(np.float32); cap_ = np.full(n, 1.0, np.float32); tono = np.zeros(n, np.float32)
    for pt, ra, to in ciocche(g, Campo(pel, lo, voxel), seme, **kw):
        for a, b, r0, r1 in zip(pt[:-1], pt[1:], ra[:-1], ra[1:]):
            m = max(r0, r1) + 0.006; i0 = np.clip(((np.minimum(a, b) - m - lo) / voxel).astype(int), 0, n); i1 = np.clip(((np.maximum(a, b) + m - lo) / voxel).astype(int) + 2, 0, n)
            if (i1 <= i0).any(): continue
            fe = tuple(slice(i0[k], i1[k]) for k in range(3)); d = cap([P[k][fe] for k in range(3)], a, b, r0, r1)
            v = cap_[fe]; vicino = d < v; tono[fe] = np.where(vicino, to, tono[fe]); cap_[fe] = unisci(v, d, 0.0016)
    # solchi sottili lungo le ciocche
    tot = unisci(pel, cap_, 0.0012)
    ob = maglia(nome, tot, lo, voxel, facce); me = ob.data
    # colore
    co = np.array([v.co for v in me.vertices]); ix = np.clip(((co - lo) / voxel + 0.5).astype(int), 0, n - 1); ix = (ix[:, 0], ix[:, 1], ix[:, 2])
    dp, dc, to = pel[ix], cap_[ix], tono[ix]; x, y, z = co.T; X = np.abs(x); f = np.clip((-y - 0.02) / 0.02, 0, 1)
    c = np.array(pelle)[None] * np.ones((len(co), 1))
    def tinta(m, col, q): return c + (np.array(col)[None] - c) * (np.clip(m, 0, 1) * q)[:, None]
    ros = tuple(np.array(pelle) * (1.02, 0.74, 0.66)); scu = tuple(np.array(pelle) * (0.62, 0.52, 0.50)); gu = lambda *a: np.exp(-sum(((k - m) / s) ** 2 for k, m, s in a)) * f
    c = tinta(gu((X, 0.030, 0.010), (z, 0.036, 0.009)), ros, 0.65); c = tinta(gu((X, 0.0, 0.010), (z, 0.036, 0.008)), ros, 0.75)
    c = tinta(gu((X, OCCHIO[0], 0.0125), (z, OCCHIO[2] - 0.001, 0.0085)), scu, 0.60)
    lab = np.exp(-(((z - 0.0145) / 0.0052) ** 2)) * (X < 0.018) * (y < -0.0585); c = tinta(lab, tuple(np.array(pelle) * (0.72, 0.42, 0.38)), 0.85); c = tinta((np.abs(z - 0.0148) < 0.0014) * (X < 0.0150) * (y > -0.0672) * (y < -0.050), (0.06, 0.02, 0.02), 0.9)
    c *= (1 + 0.10 * np.sin(x * 210 + 2 * np.sin(z * 90)) * np.sin(z * 190 + y * 120))[:, None]
    h = np.clip((dp - dc) / 0.0012 * 0.5 + 0.5, 0, 1); cp = np.array(pelo)[None] * (0.70 + 0.95 * to[:, None]); c = c + (cp - c) * h[:, None]
    c = np.clip(c, 0, 1)
    ao = ombre(me, 0.045)      # scava orbite, narici, solchi fra le ciocche
    c = c * ao[:, None]
    dipingi(me, c); me.shade_smooth()
    # i globi, con gli anelli messi sui confini di pupilla e iride
    occhi = []
    for s in (1, -1):
        asse = Vector(sguardo).normalized(); q = asse.to_track_quat('Z', 'Y'); an = [0.0, 0.16, 0.19, 0.30, 0.41, 0.45, 0.60, 0.85, 1.15, 1.5]; cl = [(0.01, 0.01, 0.01)] * 2 + [tuple(np.array(iride) * 0.75), iride, tuple(np.array(iride) * 0.55), (0.62, 0.55, 0.46), (0.74, 0.67, 0.57), (0.66, 0.55, 0.46), (0.48, 0.30, 0.25), (0.3, 0.16, 0.13)]
        vv, ff, cc = [], [], []
        for a, col in zip(an, cl):
            for j in range(16): b = 2 * math.pi * j / 16; vv.append(tuple(Vector((s * OCCHIO[0], OCCHIO[1], OCCHIO[2])) + q @ (Vector((math.sin(a) * math.cos(b), math.sin(a) * math.sin(b), math.cos(a))) * R_OCCHIO))); cc.append(col)
        for i in range(len(an) - 1):
            for j in range(16): j1 = (j + 1) % 16; ff.append((i * 16 + j, i * 16 + j1, i * 16 + 16 + j1, i * 16 + 16 + j))
        m = bpy.data.meshes.new("occhio"); m.from_pydata(vv, [], ff); m.update(); bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(m); bm.free()
        cc = np.array(cc); alto = np.array([p.co.z for p in m.vertices]) - OCCHIO[2]; cc = cc * np.clip(1.0 - 0.55 * np.clip((alto - 0.0002) / 0.0035, 0, 1), 0.3, 1)[:, None]      # ombra della palpebra
        dipingi(m, cc); m.shade_smooth(); oo = bpy.data.objects.new("occhio", m); bpy.context.collection.objects.link(oo); occhi.append(oo)
    return unione(nome, [ob] + occhi)

def dipingi(me, col):
    at = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER'); vi = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get("vertex_index", vi)
    buf = np.ones((len(vi), 4), dtype=np.float32); buf[:, :3] = np.clip(col, 0, 1)[vi]; at.data.foreach_set("color_srgb", buf.ravel())


# ---------- Dante e Virgilio ----------

def catena(p, punti, raggi, k=0.012):
    d = cap(p, punti[0], punti[1], raggi[0], raggi[1])
    for i in range(1, len(punti) - 1): d = unisci(d, cap(p, punti[i], punti[i + 1], raggi[i], raggi[i + 1]), k)
    return d

def mano(p, polso, dita, palmo, r=1.0):
    """palmo e cinque dita; 'dita' = direzione delle dita, 'palmo' = verso cui guarda il palmo"""
    w = Vector(polso); f = Vector(dita).normalized(); n = Vector(palmo); n = (n - f * n.dot(f)).normalized(); l = f.cross(n)
    P = lambda a, b, c: tuple(w + (f * a + l * b + n * c) * r)
    d = cap(p, P(-0.012, 0, 0), P(0.012, 0, 0), 0.0125 * r, 0.0135 * r); d = unisci(d, cap(p, P(0.014, -0.0085, 0), P(0.034, -0.0095, 0.001), 0.0085 * r, 0.0072 * r), 0.006); d = unisci(d, cap(p, P(0.014, 0.0085, 0), P(0.034, 0.0095, 0.001), 0.0085 * r, 0.0072 * r), 0.006)
    for i in range(4): b = (i - 1.5) * 0.0074; q = 0.030 - 0.003 * abs(i - 1.3); d = unisci(d, catena(p, [P(0.034, b, 0), P(0.034 + q * 0.55, b * 1.1, 0.003), P(0.034 + q, b * 1.1, 0.010)], [0.0046 * r, 0.0042 * r, 0.0034 * r], 0.002), 0.003)
    return unisci(d, catena(p, [P(0.004, 0.010, 0.002), P(0.022, 0.019, 0.008), P(0.036, 0.020, 0.013)], [0.0062 * r, 0.0050 * r, 0.0040 * r], 0.003), 0.004)

PROFILO = [(-0.05, .150, .140, .022), (0.012, .150, .140, .022), (0.12, .138, .124, .018), (0.35, .112, .099, .008), (0.55, .092, .075, .002), (0.62, .087, .067, 0), (0.72, .104, .071, 0), (0.79, .114, .064, 0), (0.825, .092, .054, .002), (0.85, .050, .046, .004), (0.875, .034, .036, .004), (0.95, .030, .032, .004)]
def veste(p, pieghe, largo=0.0, sotto=0.012, sopra=0.868):
    """un abito lungo: il corpo cresce verso l'orlo e la stoffa cade a pieghe (creste tonde, valli strette)"""
    x, y, z = p; t = np.array(PROFILO).T; rx, ry, cy = (np.interp(z, t[0], t[i]) for i in (1, 2, 3)); rx = rx + largo; ry = ry + largo
    a = np.arctan2(x, -(y - cy)); ro = np.sqrt((x / rx) ** 2 + ((y - cy) / ry) ** 2) + 1e-6; base = np.sqrt(x ** 2 + (y - cy) ** 2) / ro
    return incrocia((ro - 1) * base * 0.86 - pieghe(a, z), np.maximum(sotto + 0.006 * np.cos(3 * a + 0.6) - z, z - sopra), 0.008), a

def valli(f): return np.abs(np.cos(f)) - 0.62      # creste tonde, valli strette

def poeta(chi, voxel=0.0040, facce=9000, facce_testa=5200):
    lo = np.array([-0.235, -0.30, -0.02]); hi = np.array([0.235, 0.225, 1.03]); n = np.ceil((hi - lo) / voxel).astype(int); P = np.meshgrid(*[(lo[i] + np.arange(n[i]) * voxel).astype(np.float32) for i in range(3)], indexing='ij'); x, y, z = P
    dante = chi == "Dante"; carne, cuoio = (0.80, 0.64, 0.52), (0.20, 0.12, 0.08); pezzi = []      # (campo, colore, morbidezza dell'attacco)
    amp = lambda z: np.interp(z, [0, .30, .55, .62, .72, .85], [.0300, .0190, .0070, .0050, .0070, .0025])
    pieg = lambda a, z: amp(z) * (0.62 * valli(4.5 * a + 0.5 * np.sin(5 * z + 1) + 0.9 * np.sin(a + 0.4)) + 0.38 * valli(8.5 * a - 1.2 * z + 1.1 + 0.7 * np.sin(2 * a)))
    d, a = veste(P, pieg); base, _ = veste(P, lambda a, z: 0 * a)
    gamba = catena(P, [(0.044, -0.010, 0.52), (0.048, -0.082, 0.31), (0.048, -0.070, 0.13)], [0.052, 0.046, 0.036], 0.03); d = unisci(d, gamba, 0.045)      # il ginocchio tende la stoffa: sta camminando
    piedi = unisci(ell(P, (0.046, -0.150, 0.016), (0.023, 0.052, 0.018)), ell(P, (-0.046, -0.085, 0.014), (0.022, 0.050, 0.016)), 0.002)
    grinze = lambda f: 0.0042 * np.sin(f) * np.sin(z * 31 + x * 47 + y * 23)
    if dante:
        rosso, scuro, bianco = (0.66, 0.075, 0.045), (0.46, 0.045, 0.035), (0.90, 0.86, 0.78)
        cinta = np.abs(z - 0.612 - 0.006 * np.cos(a)) - 0.011; pezzi += [(d, rosso, 0), (incrocia(base - 0.0085, cinta, 0.004), cuoio, 0.002)]
        # mantello sulle spalle, aperto davanti
        fuori, am = veste(P, lambda a, z: 0.75 * amp(z) * valli(5.5 * a + 0.8 * np.sin(4 * z) + 0.4), 0.020, 0.075, 0.842); guscio = incrocia(fuori, -(veste(P, lambda a, z: 0.75 * amp(z) * valli(5.5 * a + 0.8 * np.sin(4 * z) + 0.4), 0.007, 0.0, 0.90)[0]), 0.003)
        apre = (np.cos(am) - np.interp(z, [0, .5, .78, .84], [0.30, 0.18, 0.55, 0.92])) * 0.09; pezzi.append((incrocia(guscio, apre, 0.006), scuro, 0.004))
        pezzi.append((catena(P, [(0.100, 0.002, 0.780), (0.140, 0.018, 0.628), (0.066, -0.112, 0.622)], [0.037, 0.039, 0.036], 0.02) + grinze(z * 95 + x * 60), rosso, 0.016)); pezzi.append((catena(P, [(-0.100, 0.002, 0.780), (-0.146, 0.016, 0.630), (-0.138, -0.118, 0.600)], [0.037, 0.039, 0.036], 0.02) + grinze(z * 95 - x * 60), rosso, 0.016))
        pezzi.append((mano(P, (0.056, -0.130, 0.628), (-0.75, -0.55, 0.25), (0, 0.4, 0.6)), carne, 0.003)); pezzi.append((mano(P, (-0.138, -0.140, 0.598), (0.15, -0.9, 0.10), (0.3, 0, -1)), carne, 0.003))
        q = Matrix.Rotation(math.radians(-24), 3, 'X') @ Matrix.Rotation(math.radians(14), 3, 'Z'); c = (0.022, -0.158, 0.655); L = [q[0][i] * (x - c[0]) + q[1][i] * (y - c[1]) + q[2][i] * (z - c[2]) for i in range(3)]      # il libro
        scat = lambda sx, sy, sz: np.maximum(np.maximum(np.abs(L[0]) - sx, np.abs(L[1]) - sy), np.abs(L[2]) - sz); pezzi += [(scat(0.036, 0.0125, 0.049), (0.30, 0.17, 0.09), 0.001), (scat(0.0385, 0.0075, 0.0455), (0.84, 0.77, 0.62), 0.001)]
        # cuffia bianca, berretto col rotolo e la punta che ricade
        cuf = unisci(ell(P, (0, 0.002, 0.926), (0.0545, 0.0650, 0.0590)), ell(P, (0, 0.004, 0.888), (0.0465, 0.0465, 0.040)), 0.012); pezzi.append((incrocia(cuf, -(y + 0.030 - 0.10 * (z - 0.90)), 0.004), bianco, 0.002))
        pieno = unisci(ell(P, (0, 0.010, 0.960), (0.0590, 0.0680, 0.0420)), catena(P, [(0, 0.032, 0.985), (0.004, 0.084, 0.978), (0.014, 0.116, 0.920), (0.020, 0.124, 0.835), (0.024, 0.118, 0.770)], [0.036, 0.031, 0.024, 0.017, 0.009], 0.015), 0.022) + 0.0028 * np.sin(z * 120 + y * 90 + 2 * np.sin(x * 40))
        pieno = np.maximum(pieno, 0.940 - 0.18 * (y + 0.03) - z); zr = z - (0.946 - 0.18 * (y + 0.03)); ro = (np.sqrt((x / 0.0585) ** 2 + ((y - 0.006) / 0.0665) ** 2) - 1) * 0.062
        pezzi.append((unisci(pieno, np.sqrt(ro ** 2 + zr ** 2) - 0.0105 - 0.0012 * np.sin(14 * np.arctan2(x, y) + zr * 220), 0.004), rosso, 0.002))
    else:
        lana, manto = (0.86, 0.83, 0.77), (0.30, 0.37, 0.52); pezzi.append((d, lana, 0))
        # la toga: dalla spalla sinistra traversa il petto, gira ai fianchi e cade; le pieghe seguono la traversa e poi scendono
        giu = np.clip((0.50 - z) / 0.22, 0, 1); trav = lambda a, z: 0.0085 * valli((z * 0.80 - x * 0.62 - 0.10 * np.cos(a)) * 62) * (1 - giu) + giu * (0.95 * amp(z) * valli(5.0 * a - 5.5 * z + 0.8 * np.sin(a)))
        tog, at = veste(P, trav, 0.021, 0.135, 0.846); orlo = (z - np.where(y < 0, 0.655, 0.665) - 1.75 * x) * 0.48; basso = (0.150 + 0.10 * np.clip(-x / 0.14, -1, 1) - z)
        pezzi.append((incrocia(incrocia(unisci(tog, gamba - 0.018, 0.045), orlo, 0.008), basso, 0.008), manto, 0.003))
        pezzi.append((catena(P, [(-0.108, 0.020, 0.500), (-0.100, -0.045, 0.545), (-0.050, -0.094, 0.612), (0.005, -0.094, 0.692), (0.056, -0.066, 0.780), (0.080, -0.010, 0.826), (0.078, 0.045, 0.795), (0.050, 0.082, 0.715), (-0.010, 0.095, 0.630)], [0.016, 0.022, 0.025, 0.023, 0.021, 0.021, 0.019, 0.017, 0.012], 0.014) + 0.0030 * np.sin((z * 0.75 - x * 0.55 + y * 0.4) * 170 + 2.2 * np.sin(z * 17 + x * 9)), manto, 0.010))
        pezzi.append((catena(P, [(0.100, 0.000, 0.780), (0.158, -0.040, 0.668), (0.128, -0.172, 0.712)], [0.036, 0.036, 0.027], 0.02) + grinze(z * 95 + y * 60), lana, 0.014)); pezzi.append((catena(P, [(-0.100, 0.002, 0.780), (-0.146, 0.012, 0.632), (-0.064, -0.112, 0.604)], [0.036, 0.036, 0.028], 0.02) + grinze(z * 95 - x * 60), lana, 0.014))
        pezzi.append((ell(P, (0.152, -0.072, 0.590), (0.023, 0.056, 0.115)) + 0.005 * np.sin(y * 190 + z * 12), manto, 0.030)); pezzi.append((cap(P, (0.158, -0.028, 0.690), (0.142, -0.120, 0.688), 0.044, 0.036) + grinze(y * 120), manto, 0.014))
        pezzi.append((mano(P, (0.126, -0.198, 0.720), (-0.10, -1, 0.10), (-0.2, 0, -1)), carne, 0.003)); pezzi.append((mano(P, (-0.052, -0.128, 0.606), (0.85, -0.35, 0.20), (0, 0.5, 0.4)), carne, 0.003)); pezzi.append((cap(P, (-0.070, -0.146, 0.560), (0.020, -0.150, 0.690), 0.0135, 0.0135), (0.86, 0.78, 0.60), 0.001))
    pezzi.append((piedi, cuoio, 0.002)); tot = None; vicino = None; quale = None
    for i, (c, col, k) in enumerate(pezzi):
        c = c.astype(np.float32)
        if tot is None: tot, vicino, quale = c, c.copy(), np.zeros(c.shape, np.int8)
        else: quale = np.where(c < vicino, i, quale).astype(np.int8); vicino = np.minimum(vicino, c); tot = unisci(tot, c, max(k, 1e-4))
    ob = maglia(chi, tot, lo, voxel, facce); me = ob.data
    co = np.array([v.co for v in me.vertices]); no = np.array([v.normal for v in me.vertices]); q = (co - no * voxel * 0.55 - lo) / voxel + 0.5; ix = tuple(np.clip(q.astype(int), 0, n - 1).T); c = np.array([p[1] for p in pezzi])[quale[ix]]
    c = c * (1 + 0.07 * np.sin(co[:, 0] * 61 + 1.7 * np.sin(co[:, 2] * 23)) * np.sin(co[:, 2] * 47 + co[:, 1] * 53))[:, None] * (0.72 + 0.28 * np.clip(co[:, 2] / 0.22, 0, 1))[:, None]      # l'orlo è impolverato
    dipingi(me, c * ombre(me, 0.10, 28, 1.5)[:, None]); me.shade_smooth(); parti = [ob]
    op = dict(capelli=0, barba=0, baffi=False, eta=0.8, pelo=(0.16, 0.11, 0.08), iride=(0.36, 0.24, 0.12)) if dante else dict(seme=3, capelli=60, barba=34, lunghi=0.42, eta=0.9, pelo=(0.44, 0.40, 0.36), iride=(0.30, 0.38, 0.42))
    te = testa(pelle=carne, voxel=0.0018, facce=facce_testa, sguardo=(0, -1, -0.05), **op); te.data.transform(Matrix.Translation((0, -0.008, 0.852)) @ Matrix.Scale(0.98, 4)); parti.append(te)
    if not dante:      # la corona d'alloro: foglie a coppie rivolte verso la fronte
        vv, ff, cc = [], [], []
        for s in (1, -1):
            for i in range(15):
                b = math.radians(12 + i * 11.2) * s; c0 = Vector((math.sin(b) * 0.0610, 0.0015 - math.cos(b) * 0.0700, 0.9560 - 0.004 * math.cos(b))); fu = Vector((math.sin(b), -math.cos(b), 0)); tg = Vector((-math.cos(b), -math.sin(b), 0)) * s
                for su in (1, -1):
                    f = (tg + Vector((0, 0, 0.55 * su)) + fu * 0.35).normalized(); l = f.cross(fu).normalized(); k = len(vv); col = np.array((0.20, 0.36, 0.11)) * (0.8 + 0.45 * ((i * 7 + su) % 5) / 4)
                    vv += [tuple(c0), tuple(c0 + f * 0.013 + l * 0.0060 + fu * 0.002), tuple(c0 + f * 0.027 + fu * 0.001), tuple(c0 + f * 0.013 - l * 0.0060 + fu * 0.002), tuple(c0 + f * 0.013 + fu * 0.0045)]; cc += [col * 0.7, col, col * 1.1, col, col * 1.25]; ff += [(k, k + 1, k + 4), (k + 1, k + 2, k + 4), (k + 2, k + 3, k + 4), (k + 3, k, k + 4)]
        m = bpy.data.meshes.new("alloro"); m.from_pydata(vv, [], ff); m.update(); dipingi(m, np.array(cc)); m.shade_smooth(); o = bpy.data.objects.new("alloro", m); bpy.context.collection.objects.link(o); parti.append(o)
    return unione(chi, parti)


if __name__ == "__main__" and "--" in sys.argv and "figure_scolpite" in " ".join(sys.argv):
    import time
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    t = time.time(); uscita = sys.argv[sys.argv.index("--") + 1]; 
    if "poeti" in sys.argv:
        import math as _m; ob = poeta("Dante"); ob2 = poeta("Virgilio")
    else: ob = testa(g=(0, 0.45, -1))
    print("[testa]", len(ob.data.polygons), "facce", round(time.time() - t, 1), "s")
    mat = bpy.data.materials.new("m"); mat.use_nodes = True; nt = mat.node_tree; a = nt.nodes.new("ShaderNodeVertexColor"); a.layer_name = "Col"; p = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); nt.links.new(a.outputs["Color"], p.inputs["Base Color"]); p.inputs["Roughness"].default_value = 0.8; ob.data.materials.append(mat)
    if "poeti" in sys.argv:
        ob2.data.materials.append(mat); k = 0
        for o0 in (ob, ob2):
            for gi in (0, 40, 180): o = o0.copy(); bpy.context.collection.objects.link(o); o.scale = (0.275,) * 3; o.location = (-0.055 + k * 0.118, 0, -0.118); o.rotation_euler = (0, 0, math.radians(gi)); k += 1
        ob.hide_render = ob2.hide_render = True
    else:
     for i, gi in enumerate((35, 80)):
        o = ob.copy(); bpy.context.collection.objects.link(o); o.location = ((i + 1) * 0.24, 0, 0); o.rotation_euler = (0, 0, math.radians(gi))
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); bpy.context.collection.objects.link(cam); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 0.72; cam.location = (0.24, -2, 0.02); cam.rotation_euler = (math.radians(90), 0, 0)
    for e, ro in ((3.6, (55, 0, 40)), (1.0, (75, 0, -60))): l = bpy.data.objects.new("l", bpy.data.lights.new("l", 'SUN')); l.data.energy = e; l.rotation_euler = [math.radians(x) for x in ro]; bpy.context.collection.objects.link(l)
    sc = bpy.context.scene; sc.camera = cam; sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'VERTEX'; sc.display.shading.show_cavity = False
    sc.render.resolution_x = 1500; sc.render.resolution_y = 620; sc.render.filepath = uscita; bpy.ops.render.render(write_still=True)
