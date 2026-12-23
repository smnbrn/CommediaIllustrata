# Genera le figure del Purgatorio in 3D: penitenti, angeli dalle ali di penne, Catone, Matelda, Beatrice, la processione, gli alberi.
# Usa lo stesso motore di figure_inferno.py (volumi fusi, colore nei vertici) e ne riprende le figure che servono anche qui.
#
#   blender -b --factory-startup -P strumenti/figure_purgatorio.py -- uscita.fbx [anteprima.png] [solo=nome1,nome2]
#
# Convenzioni: Z in alto, la figura guarda verso -Y (in Unity: verso +Z), altezza di un uomo in piedi = 1.
import os
_qui = os.path.dirname(os.path.abspath(__file__))
_motore = open(os.path.join(_qui, "figure_inferno.py"), encoding="utf-8").read()
_taglio = _motore.index("for o in list(bpy.data.objects): bpy.data.objects.remove")
exec(compile(_motore[:_taglio], "figure_inferno.py", "exec"))

RIPRESE = ["Dante", "Virgilio", "Savio", "Cammina", "Corre", "Spinge", "Prostrato", "Rannicchiato", "Invoca", "Dispera", "Supino", "Siede", "Serpente"]
FIGURE = {k: v for k, v in FIGURE.items() if k in RIPRESE}

BIANCO, AVORIO, ORO, ROSSO = (0.90, 0.88, 0.84), (0.82, 0.77, 0.68), (0.86, 0.66, 0.26), (0.66, 0.15, 0.12)
VERDE, VERDE_S, LIVIDO, CENERE = (0.42, 0.68, 0.34), (0.22, 0.42, 0.22), (0.38, 0.38, 0.43), (0.56, 0.53, 0.50)
INCARNATO, BIONDO, CANUTO, PIETRA = (0.82, 0.66, 0.54), (0.70, 0.52, 0.26), (0.80, 0.78, 0.74), (0.50, 0.47, 0.43)
V = Vector


# ---------- colore: quello della superficie più vicina, così vesti e manti hanno bordi netti ----------

_colora_inferno = colora
def colora(ob, b, ao, variazione, fondo, disegno):
    if ob.name.split(".")[0] in RIPRESE: return _colora_inferno(ob, b, ao, variazione, fondo, disegno)
    me = ob.data; origine = BVHTree.FromPolygons([tuple(p) for p in b.v], [tuple(q) for q in b.f])
    tutto = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); raggi = []
    for i in range(28):
        z = 1 - (i + 0.5) / 28 * 0.95; a = i * 2.39996; r = math.sqrt(max(0, 1 - z * z)); raggi.append(V((r * math.cos(a), r * math.sin(a), z)))
    col = []
    for v in me.vertices:
        c = V((0, 0, 0)); peso = 0
        for k in ((0, 0, 0), (0.004, 0, 0.003), (-0.004, 0, 0.003), (0, 0.004, -0.004)):
            h = origine.find_nearest(v.co + V(k)); c += V(b.c[b.f[h[2]][0]]); peso += 1
        c /= peso; pelle = min((c - V(p)).length for p in (INCARNATO, MAGRO, PELLE)) < 0.10
        for centro, r, cm in b.macchie:
            d = (v.co - centro).length
            if d < r * 1.6: c = c.lerp(V(cm), max(0, 1 - max(0, d - r * 0.6) / r) * 0.9)
        if disegno: c = V(disegno(v.co, c))
        q = v.normal.to_track_quat('Z', 'X'); o = v.co + v.normal * ao * 0.03; occ = 0.0
        for d in raggi:
            h = tutto.ray_cast(o, q @ d, ao)
            if h[0] is not None: occ += 1 - h[3] / ao
        luce = (1 - occ / len(raggi)) ** 1.5; luce = 0.60 + 0.40 * luce if pelle else 0.26 + 0.74 * luce      # i visi restano chiari anche sotto cappucci e capelli
        luce *= 1 - fondo * max(0, 1 - v.co.z / 0.25); n = 1 + variazione * 0.7 * (math.sin(v.co.x * 41 + v.co.z * 23) * math.sin(v.co.y * 37 - v.co.z * 31))
        col.append([max(0, min(1, x * luce * n)) for x in c])
    at = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER'); buf = np.ones(len(me.loops) * 4, dtype=np.float32)
    for i, l in enumerate(me.loops): buf[i * 4:i * 4 + 3] = col[l.vertex_index]
    at.data.foreach_set("color_srgb", buf); me.shade_smooth()
    if b.foglie: aggiungi_foglie(ob, b.foglie)

# ---------- penne, foglie, trasformazioni ----------

def aggiungi_foglie(ob, foglie):
    """dopo la fusione: foglioline (centro, fuori, lato, giro, colore) e penne (radice, verso, normale, lunga, larga, colore, colore in punta)"""
    me = ob.data
    vs = [tuple(v.co) for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]; ns = [tuple(v.normal) for v in me.vertices]
    cv = [None] * len(vs)
    for i, l in enumerate(me.loops): cv[l.vertex_index] = tuple(me.color_attributes["Col"].data[i].color_srgb)
    tinta = lambda c, f=1.0: (*[min(1, max(0, z * f)) for z in c], 1)
    for e in foglie:
        k = len(vs)
        if len(e) == 5:
            q, u, l, a, c = e
            t = u.orthogonal().normalized(); w = u.cross(t); t, w = t * math.cos(a) + w * math.sin(a), w * math.cos(a) - t * math.sin(a)
            t = (t + u * 0.5 * math.sin(a * 3)).normalized()
            for x, y in ((-0.5, 0), (0, -0.42), (0.6, 0), (0, 0.42)): vs.append(tuple(q + t * x * l * 1.5 + w * y * l * 1.5)); ns.append(tuple(u)); cv.append(tinta(c))
            fs += [(k, k + 1, k + 2), (k, k + 2, k + 3)]; continue
        q, d, n, lu, la, c, c2 = e
        d = d.normalized(); w = d.cross(n).normalized(); n = w.cross(d).normalized()
        for t, m in ((0.0, 0.35), (0.40, 1.0), (0.82, 0.86)):
            for s in (-1, 0, 1):
                vs.append(tuple(q + d * lu * t + w * la * 0.5 * m * s + n * (0.10 * la * (1 - abs(s)) - 0.10 * lu * t * t))); ns.append(tuple((n + w * 0.45 * s).normalized()))
                cc = [a + (z - a) * t for a, z in zip(c, c2)]; cv.append(tinta(cc, (0.72 + 0.28 * min(1, t * 2.4)) * (1.0 if s else 0.90)))
        vs.append(tuple(q + d * lu - n * 0.10 * lu)); ns.append(tuple(n)); cv.append(tinta(c2))
        for r in (0, 3):
            for s in (0, 1): a = k + r + s; fs += [(a, a + 1, a + 4), (a, a + 4, a + 3)]
        fs += [(k + 6, k + 7, k + 9), (k + 7, k + 8, k + 9)]
    nu = bpy.data.meshes.new(me.name); nu.from_pydata(vs, [], fs); nu.update(); nu.shade_smooth()
    at = nu.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
    at.data.foreach_set("color_srgb", np.array([cv[l.vertex_index] for l in nu.loops], dtype=np.float32).ravel())
    nu.normals_split_custom_set_from_vertices(ns)
    ob.data = nu

def lungo(p, t):
    """punto di una spezzata, morbida, per t da 0 a 1"""
    p = [V(x) for x in p]; n = len(p) - 1; i = min(n - 1, int(t * n)); u = t * n - i
    a, b, c, d = p[max(0, i - 1)], p[i], p[i + 1], p[min(n, i + 2)]
    return 0.5 * ((2 * b) + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3)

ALI = {     # osso (spalla, gomito, polso, punta), verso e lunghezza delle penne vicino al corpo e in punta
    "raccolte": ([(0.04, 0.07, 0.74), (0.13, 0.13, 0.98), (0.23, 0.15, 1.13), (0.36, 0.13, 1.05)], (-0.02, 0.05, -1), (0.16, 0.05, -1), 0.40, 0.86),
    "aperte": ([(0.04, 0.07, 0.74), (0.24, 0.14, 0.93), (0.46, 0.15, 1.07), (0.72, 0.10, 1.13)], (0.02, 0.04, -1), (1.0, -0.02, 0.10), 0.40, 0.58),
    "alte": ([(0.04, 0.07, 0.74), (0.16, 0.16, 0.96), (0.30, 0.20, 1.20), (0.42, 0.18, 1.44)], (0.12, 0.06, -1), (0.55, 0.02, 1.0), 0.40, 0.56),
}
def ali_penne(b, modo="raccolte", c=BIANCO, punta=ORO, base=(0, 0, 0), k=1.0, densita=1.0, solo=None):
    osso, d0, d1, l0, l1 = ALI[modo] if isinstance(modo, str) else modo
    for s in ((1, -1) if solo is None else (solo,)):
        M = lambda p: V(base) + V((p[0] * s, p[1], p[2])) * k
        pt = [M(p) for p in osso]
        b.tubo([lungo(pt, t) for t in np.linspace(0, 1, 9)], [k * r for r in (0.040, 0.036, 0.032, 0.030, 0.030, 0.027, 0.023, 0.018, 0.010)], c, 8)
        a, z = V((d0[0] * s, d0[1], d0[2])).normalized(), V((d1[0] * s, d1[1], d1[2])).normalized()
        n0 = V((0.12 * s, -1, 0.05)).normalized()
        for quante, lu, la, fuori, sfuma in ((19, 1.0, 0.105, 0.0, 1.0), (15, 0.56, 0.085, 0.016, 0.45), (15, 0.56, 0.085, -0.016, 0.45), (13, 0.27, 0.070, 0.028, 0.0), (13, 0.27, 0.070, -0.028, 0.0)):
            quante = int(quante * densita)
            for i in range(quante):
                t = (i + 0.5) / quante; u = t ** 1.5 if sfuma == 1.0 else t ** 1.3
                d = (a.lerp(z, u)).normalized(); l = (l0 + (l1 - l0) * math.sin(min(1, t * 1.15) * math.pi / 2)) * lu * k * (1 - 0.10 * (i % 2))
                cp = [x + (y - x) * sfuma for x, y in zip(c, punta)]
                b.foglie.append((lungo(pt, t) + n0 * fuori * k, d, n0 if fuori >= 0 else -n0, l, la * k * (1.15 if modo == "aperte" else 1.0), c, cp))

def trasforma(b, M, da=0, db=0, dc=0):
    b.v[da:] = [tuple(M @ V(p)) for p in b.v[da:]]; R = M.to_3x3()
    b.macchie[db:] = [(M @ p, r, c) for p, r, c in b.macchie[db:]]
    b.foglie[dc:] = [((M @ e[0], R @ e[1], R @ e[2]) + tuple(e[3:])) if len(e) == 7 else ((M @ e[0], R @ e[1]) + tuple(e[2:])) for e in b.foglie[dc:]]


# ---------- persone vestite ----------

def busto(b, z0, col, y=0.0, k=1.0):
    b.tornio([((0, y, z0 - 0.02), (0.094 * k, 0.082 * k)), ((0, y, z0 + 0.07), (0.088 * k, 0.070 * k)), ((0, y - 0.004, z0 + 0.19), (0.108 * k, 0.076 * k)),
              ((0, y, z0 + 0.272), (0.100 * k, 0.062 * k)), ((0, y, z0 + 0.315), (0.045, 0.042))], col)

def gonna(b, z0, col, rx=0.165, ry=0.185, n=9, amp=0.12, coda=0.0, passo=0.05):
    def giro(x, y, k, fase, avanti):      # la gamba che avanza tende la stoffa davanti, un poco a destra
        p = pieghe(x, y, n, amp * k, fase)
        def r(a):
            d = (a + math.pi / 2 - 0.42 + math.pi) % math.tau - math.pi; g = 1 + avanti * math.exp(-(d / 0.42) ** 2); q = p(a); return (q[0] * g, q[1] * g)
        return r
    f = passo * 4.2
    b.tornio([((0, coda, 0.0), giro(rx, ry + coda, 1, 0, f * 0.5)), ((0, coda * 0.7, 0.05), giro(rx * 0.95, (ry + coda) * 0.93, 1, 0.1, f * 0.7)), ((0, coda * 0.35, z0 * 0.35), giro(rx * 0.82, ry * 0.80, 0.9, 0.3, f * 1.3)),
              ((0, coda * 0.1, z0 * 0.55), giro(rx * 0.75, ry * 0.68, 0.75, 0.4, f * 1.35)), ((0, 0, z0 * 0.75), giro(rx * 0.67, ry * 0.57, 0.6, 0.5, f * 0.7)), ((0, 0, z0), pieghe(0.094, 0.082, n, 0.03))], col)

def telo(b, anelli, col, spessore=0.027, lati=40):
    """stoffa aperta davanti: anelli di (centro, rx, ry, mezza apertura in gradi, pieghe, ampiezza, fase), dal basso in alto"""
    vs, fs = [], []; m = lati + 1
    for c, rx, ry, ap, n, amp, fase in anelli:
        for dentro in (0, spessore):
            for j in range(m):
                a = -math.pi / 2 + math.radians(ap) + (math.tau - 2 * math.radians(ap)) * j / lati; k = 1 + amp * math.sin(n * a + fase)
                vs.append(V(c) + V((math.cos(a) * (rx * k - dentro), math.sin(a) * (ry * k - dentro), 0)))
    e = lambda i, d, j: (i * 2 + d) * m + j
    for i in range(len(anelli) - 1):
        for j in range(lati): fs += [(e(i, 0, j), e(i, 0, j + 1), e(i + 1, 0, j + 1), e(i + 1, 0, j)), (e(i, 1, j), e(i + 1, 1, j), e(i + 1, 1, j + 1), e(i, 1, j + 1))]
        for j in (0, lati): fs.append((e(i, 0, j), e(i + 1, 0, j), e(i + 1, 1, j), e(i, 1, j)))
    for i in (0, len(anelli) - 1):
        for j in range(lati): fs.append((e(i, 0, j), e(i, 1, j), e(i, 1, j + 1), e(i, 0, j + 1)))
    b.aggiungi(vs, fs, col)

def braccio(b, lato, gomito, polso, col, z0=0.54, larga=1.0, pelle=INCARNATO, y=0.0):
    sp = V((0.108 * lato, y, z0 + 0.235)); g, p = V(gomito), V(polso)
    b.tubo([sp, sp.lerp(g, 0.55), g, g.lerp(p, 0.55), g.lerp(p, 0.76)], [0.043, 0.040, 0.039 * larga, 0.042 * larga, 0.044 * larga], col, 9)
    if larga > 1.2: b.ellisse(g.lerp(p, 0.66) + V((0, 0, -0.045 * larga)), (0.024, 0.036 * larga, 0.050 * larga), col)
    d = (p - g).normalized(); u = V((-lato, 0, 0.35)).normalized()      # palmo, dita unite, pollice
    b.arto(p - d * 0.04, p + d * 0.045, 0.017, 0.020, pelle, 8); b.arto(p + d * 0.045, p + d * 0.098, 0.017, 0.010, pelle, 7); b.arto(p + d * 0.022, p + d * 0.060 + u * 0.026, 0.011, 0.009, pelle, 6)
    return p + d * 0.045

def capo(b, z=0.915, y=0.0, su=0.0, giro=0.0, lato=0.0, pelle=INCARNATO, capelli=BIONDO, barba=0.0, lunghi=0.0, occhi=True, cuciti=False, corona=None, velo=None, cappuccio=None):
    da, db, dc = len(b.v), len(b.macchie), len(b.foglie)
    b.arto((0, 0, -0.085), (0, -0.008, -0.035), 0.032, 0.029, pelle)
    b.ellisse((0, -0.006, 0.010), (0.047, 0.057, 0.061), pelle); b.ellisse((0, -0.024, -0.026), (0.031, 0.034, 0.031), pelle)
    b.ellisse((0, -0.064, -0.004), (0.0080, 0.014, 0.017), pelle); b.ellisse((0, -0.050, 0.024), (0.034, 0.014, 0.008), pelle)
    if occhi:
        for s in (1, -1): b.macchie.append((V((0.019 * s, -0.058, 0.010)), 0.009, (0.55, 0.40, 0.32) if cuciti else SCURO))
        b.macchie.append((V((0, -0.058, -0.031)), 0.009, (0.62, 0.34, 0.28)))
    if capelli and not cappuccio: b.ellisse((0, 0.014, 0.025), (0.055, 0.058, 0.058), capelli)
    if lunghi:
        for s in (1, -1): b.tubo([(0.040 * s, -0.004, 0.035), (0.056 * s, 0.012, -0.03), (0.062 * s, 0.018, -0.06 - lunghi * 0.4), (0.050 * s, 0.040, -0.06 - lunghi)], [0.024, 0.027, 0.028, 0.012], capelli, 7)
        b.tubo([(0, 0.035, 0.03), (0, 0.060, -0.05), (0, 0.075, -0.08 - lunghi * 0.6), (0.01, 0.080, -0.08 - lunghi * 1.2)], [0.045, 0.050, 0.046, 0.014], capelli, 8)
    if barba:
        for s in (0.022, -0.022): b.tubo([(s * 1.4, -0.030, -0.025), (s, -0.056, -0.055), (s * 0.7, -0.062, -0.06 - barba)], [0.022, 0.026, 0.009], capelli, 7)
    if corona:      # fronde o gigli intorno alla fronte
        for i in range(22):
            a = i / 22 * math.tau; j = 1.20 if velo else 1; q = V((0.058 * j * math.sin(a), 0.012 - 0.064 * j * math.cos(a), 0.046 + 0.010 * math.cos(a)))
            b.foglie.append((q, V((math.sin(a), -math.cos(a), 0.7)).normalized(), 0.030, i * 1.9, corona if i % 3 else [min(1, x * 1.25) for x in corona]))
    if velo:
        b.ellisse((0, 0.018, 0.042), (0.071, 0.071, 0.062), velo)
        telo(b, [((0, 0.050, -0.40), 0.165, 0.115, 78, 9, 0.12, 0), ((0, 0.045, -0.24), 0.155, 0.105, 76, 9, 0.08, 0.2), ((0, 0.030, -0.11), 0.108, 0.088, 66, 9, 0.04, 0.3), ((0, 0.018, -0.02), 0.080, 0.080, 56, 9, 0, 0), ((0, 0.018, 0.050), 0.074, 0.076, 40, 9, 0, 0)], velo, 0.024)
    if cappuccio:
        b.ellisse((0, 0.018, 0.022), (0.064, 0.066, 0.070), cappuccio); b.tubo([(0, 0.055, 0.03), (0, 0.070, -0.05), (0, 0.045, -0.12)], [0.045, 0.060, 0.085], cappuccio, 10)
        for s in (1, -1): b.tubo([(0.045 * s, -0.022, 0.055), (0.056 * s, -0.020, 0.0), (0.050 * s, -0.018, -0.06), (0.03 * s, -0.03, -0.11)], [0.020, 0.021, 0.024, 0.030], cappuccio, 7)
    M = Matrix.Translation((0, y, z)) @ Matrix.Rotation(math.radians(giro), 4, 'Z') @ Matrix.Rotation(math.radians(su), 4, 'X') @ Matrix.Rotation(math.radians(lato), 4, 'Y')
    trasforma(b, M, da, db, dc)

def manto(b, z0, col, n=9, fino=0.02, largo=1.0, y=0.05, apre=36):
    f = 0.05 if z0 > 0.4 else 0
    telo(b, [((0, y * 0.7 + 0.015, fino), 0.222 * largo, 0.205, apre, n, 0.11, 0), ((0, y * 0.6, z0 * 0.35 + 0.02), 0.190 * largo, 0.178, apre + 4, n, 0.10, 0.3), ((0, y * 0.45, z0 * 0.72 + 0.03), 0.158 * largo, 0.142, max(apre, 58), n, 0.07, 0.5),
             ((0, y * 0.3, z0 + 0.10), 0.136, 0.116, 82, n, 0.04, 0.5), ((0, 0.010, z0 + 0.20), 0.146, 0.104, 66, n, 0.02, 0.5), ((0, 0.004, z0 + 0.268), 0.132, 0.092, 44, n, 0, 0), ((0, 0.004, z0 + 0.318), 0.078, 0.070, 30, n, 0, 0)], col)

def cintura(b, z0, col): b.tornio([((0, 0, z0 - 0.012), (0.099, 0.087)), ((0, 0, z0 + 0.012), (0.097, 0.084))], col)
def persona(nome, facce=2400, voxel=0.0088, **kw): return figura(nome, facce, voxel, liscia=2, ao=0.40, **kw)
def spada(b, p, d, l=0.62, c=(0.88, 0.90, 0.92)):
    d = V(d).normalized(); p = V(p); w = d.cross(V((0, 1, 0.01))).normalized()
    b.arto(p - d * 0.06, p + d * 0.05, 0.012, 0.012, ORO, 6); b.arto(p + d * 0.05 - w * 0.06, p + d * 0.05 + w * 0.06, 0.011, 0.011, ORO, 6)
    b.foglie.append((p + d * 0.05, d, V((0, -1, 0)), l, 0.052, c, (1, 1, 1))); b.foglie.append((p + d * 0.05, d, V((0, 1, 0)), l, 0.052, c, (1, 1, 1)))


# ---------- i penitenti ----------

def superbo(nome, seme, posa, misura):
    @figura(nome, 1300, 0.011, liscia=3)
    def f(b):      # «la grave condizione di lor tormento a terra li rannicchia»
        r = uomo(b, posa); rnd = random.Random(seme); c = r["C"]((0, 0.17, 0.17))
        for i in range(9): b.ellisse(c + V([rnd.uniform(-1, 1) * x for x in (0.13, 0.10, 0.05)]) * misura, [rnd.uniform(0.11, 0.19) * misura for _ in range(3)], [x * rnd.uniform(0.85, 1.12) for x in PIETRA], Euler([rnd.uniform(0, 3) for _ in range(3)]).to_matrix().to_4x4(), 4, 6)
_c = dict(gS=((0.10, 0.75, -0.75), (0, -0.55, -1)), gD=((0.10, 0.10, -1), (0, -0.75, -0.8)), bS=((0.55, -0.1, 0.8), (-0.2, -0.75, 0.7)), bD=((0.55, -0.1, 0.8), (-0.2, -0.75, 0.7)))
superbo("SuperboA", 3, dict(_c, pelvi=0.38, inclina=(62, 0, 0), busto=16, testa=(6, 14)), 1.0)
superbo("SuperboB", 8, dict(_c, pelvi=0.33, inclina=(74, 6, 0), busto=14, testa=(-14, -20)), 1.25)

def seduto_ammantato(b, col, su, giro, lato, ginocchia=0.27, braccia=0):
    b.tornio([((0, -0.06, 0.0), pieghe(0.20, 0.26, 9, 0.10)), ((0, -0.05, 0.07), pieghe(0.185, 0.235, 9, 0.10, 0.3)), ((0, 0.02, 0.17), pieghe(0.135, 0.13, 9, 0.06)), ((0, 0.03, 0.24), (0.102, 0.086))], col)
    for s in (1, -1): b.tubo([(0.065 * s, 0.0, 0.11), (0.088 * s, -0.185, ginocchia - 0.015)], [0.082, 0.060], col, 10)
    b.ellisse((0, -0.10, ginocchia - 0.075), (0.085, 0.12, 0.050), col)      # la stoffa tesa fra le ginocchia, che poi cade a pieghe fino a terra
    b.tornio([((0, -0.215, 0.0), pieghe(0.195, 0.135, 9, 0.12)), ((0, -0.212, 0.06), pieghe(0.180, 0.112, 9, 0.12, 0.2)), ((0, -0.200, ginocchia * 0.62), pieghe(0.158, 0.080, 9, 0.09, 0.4)), ((0, -0.190, ginocchia - 0.02), pieghe(0.142, 0.060, 9, 0.04, 0.5)), ((0, -0.180, ginocchia + 0.022), (0.095, 0.035))], col)
    busto(b, 0.15, col, 0.03, 1.12); manto(b, 0.16, [x * 0.86 for x in col], 9, 0.0, 1.0, 0.08, 76)
    if braccia == 0:
        for s in (1, -1): b.tubo([(0.11 * s, 0.03, 0.385), (0.155 * s, -0.08, 0.27), (0.03 * s, -0.17, 0.29)], [0.048, 0.048, 0.034], col, 9)
    else:
        b.tubo([(0.11, 0.03, 0.385), (0.155, -0.08, 0.27), (0.03, -0.17, 0.29)], [0.048, 0.048, 0.034], col, 9); braccio(b, -1, (-0.16, -0.09, 0.30), (-0.12, -0.27, 0.34), col, 0.15, y=0.03)
    capo(b, 0.525, 0.02, su, giro, lato, cuciti=True, cappuccio=col)
@persona("InvidiosoA", 1500, 0.0100)
def _(b): seduto_ammantato(b, LIVIDO, -26, 6, 10)      # «di vil ciliccio mi parean coperti», il mento levato come l'orbo
@persona("InvidiosoB", 1500, 0.0100)
def _(b): seduto_ammantato(b, (0.42, 0.40, 0.42), 4, -22, -16, 0.24)
@persona("InvidiosoC", 1500, 0.0100)
def _(b): seduto_ammantato(b, (0.36, 0.37, 0.44), -34, 0, 0, 0.29, 1)

@figura("Belacqua", 1300, 0.010, liscia=3)
def _(b): uomo(b, dict(POSE["Rannicchiato"], testa=(58, 16), busto=46))      # «sedeva e abbracciava le ginocchia»
@figura("Avaro", 1000, 0.011)
def _(b): uomo(b, dict(POSE["Prostrato"], testa=(-6, 40), bS=((0.35, 0.55, -0.9), (-0.75, 0.35, -0.5)), bD=((0.35, 0.55, -0.9), (-0.75, 0.35, -0.5)), gS=((0.06, 0.02, -1), (0, -0.05, -1)), gD=((0.06, 0.02, -1), (-0.05, -0.05, -1))))
MAGRO = (0.66, 0.58, 0.48)
@figura("GolosoA", 1200, 0.0095, liscia=2, ao=0.45)
def _(b): uomo(b, dict(POSE["Invoca"], bS=((0.35, 0.45, 1), (0.05, 0.25, 1)), bD=((0.45, 0.35, 0.9), (0.0, 0.5, 1))), muscoli=0.60, pelle=MAGRO)
@figura("GolosoB", 1200, 0.0095, liscia=2, ao=0.45)
def _(b): uomo(b, dict(POSE["Cammina"], busto=24, testa=(20, -18)), muscoli=0.60, pelle=MAGRO)

@persona("InGinocchio", 1700, 0.0095)
def _(b):      # orante vestito: i principi, la vedova, Maria
    col = AVORIO
    b.tornio([((0, 0.07, 0.0), pieghe(0.17, 0.27, 9, 0.10)), ((0, 0.06, 0.09), pieghe(0.150, 0.235, 9, 0.09, 0.3)), ((0, 0.0, 0.20), pieghe(0.118, 0.13, 9, 0.05)), ((0, 0, 0.29), (0.096, 0.084))], col)
    busto(b, 0.29, col); 
    for s in (1, -1): braccio(b, s, (0.135 * s, -0.11, 0.43), (0.012 * s, -0.20, 0.545), col, 0.29, 1.15)
    capo(b, 0.665, su=-10, capelli=(0.40, 0.28, 0.18), lunghi=0.10); manto(b, 0.29, (0.70, 0.62, 0.52), 8, 0.03, 0.95)
def principe(nome, veste, mantello, barba, siede):
    @persona(nome, 2000, 0.0095)
    def f(b):
        if siede: b.tornio([((0, -0.05, 0.0), pieghe(0.19, 0.25, 9, 0.10)), ((0, -0.05, 0.13), pieghe(0.165, 0.21, 9, 0.08, 0.3)), ((0, 0.0, 0.24), (0.110, 0.10))], veste); z0 = 0.20
        else: gonna(b, 0.54, veste); z0 = 0.54
        busto(b, z0, veste); manto(b, z0, mantello, 9, 0.0, 1.05, apre=72 if siede else 36); cintura(b, z0, ORO)
        braccio(b, 1, (0.16, -0.05, z0 + 0.09), (0.05, -0.17, z0 + 0.13), veste, z0, 1.3); braccio(b, -1, (-0.17, -0.03, z0 + 0.08), (-0.11, -0.20, z0 + 0.06), veste, z0, 1.3)
        capo(b, z0 + 0.375, su=-14, giro=8, capelli=(0.42, 0.30, 0.20) if not barba else CANUTO, barba=barba, lunghi=0.05)
        b.tornio([((0, 0.008, z0 + 0.405), (0.061, 0.065)), ((0, 0.008, z0 + 0.440), (0.066, 0.070))], ORO)
        for i in range(8): a = i / 8 * math.tau; b.arto((0.062 * math.sin(a), 0.008 - 0.066 * math.cos(a), z0 + 0.43), (0.068 * math.sin(a), 0.008 - 0.072 * math.cos(a), z0 + 0.470), 0.010, 0.005, ORO, 5)
principe("PrincipeA", (0.30, 0.34, 0.56), (0.56, 0.18, 0.18), 0.07, True); principe("PrincipeB", (0.60, 0.46, 0.22), (0.26, 0.40, 0.32), 0, True); principe("PrincipeC", (0.52, 0.18, 0.20), (0.32, 0.30, 0.48), 0.05, False)


# ---------- i custodi e le donne ----------

@persona("Catone", 3200, 0.0080)
def _(b):      # «Lunga la barba e di pel bianco mista portava»
    v = (0.76, 0.72, 0.64); gonna(b, 0.54, v, 0.155, 0.18, 10); busto(b, 0.54, v)
    b.tubo([(0.10, 0.0, 0.80), (0.06, -0.085, 0.68), (-0.06, -0.095, 0.56), (-0.12, 0.0, 0.50), (-0.06, 0.10, 0.56), (0.07, 0.085, 0.70), (0.10, 0.02, 0.80)], [0.040, 0.046, 0.050, 0.046, 0.046, 0.044, 0.040], (0.62, 0.55, 0.46), 9)
    braccio(b, 1, (0.17, -0.06, 0.68), (0.19, -0.27, 0.80), v); m = braccio(b, -1, (-0.165, -0.02, 0.65), (-0.17, -0.17, 0.58), v)
    b.arto((m.x, m.y, 0.0), (m.x - 0.01, m.y + 0.01, 0.98), 0.012, 0.014, (0.36, 0.26, 0.17), 7)
    capo(b, su=-4, capelli=CANUTO, barba=0.19, lunghi=0.12)

def dama(nome, veste, mantello=None, coda=0.05, gesto=0, **kw):
    @persona(nome, 3000, 0.0082)
    def f(b):
        gonna(b, 0.56, veste, 0.17, 0.19, 11, 0.12, coda); busto(b, 0.56, veste, k=0.90); cintura(b, 0.60, ORO)
        if mantello: manto(b, 0.56, mantello, 9, 0.0, 1.05)
        if gesto == 0: braccio(b, 1, (0.15, -0.05, 0.68), (0.06, -0.19, 0.70), veste, 0.55, 1.35); braccio(b, -1, (-0.15, -0.04, 0.67), (-0.06, -0.19, 0.67), veste, 0.55, 1.35)
        elif gesto == 1: braccio(b, 1, (0.19, -0.05, 0.75), (0.27, -0.20, 0.92), veste, 0.55, 1.3); braccio(b, -1, (-0.18, -0.01, 0.68), (-0.30, -0.12, 0.62), veste, 0.55, 1.3)
        else: braccio(b, 1, (0.15, -0.04, 0.67), (0.10, -0.20, 0.64), veste, 0.55, 1.4); braccio(b, -1, (-0.18, -0.05, 0.70), (-0.20, -0.26, 0.80), veste, 0.55, 1.4)
        capo(b, 0.925, **kw)
        if nome == "Matelda":      # «cantando e scegliendo fior da fiore»
            rnd = random.Random(5)
            for i in range(26): b.foglie.append((V((0.09 + rnd.uniform(-0.05, 0.05), -0.24 + rnd.uniform(-0.05, 0.04), 0.68 + rnd.uniform(-0.03, 0.05))), V((rnd.uniform(-0.6, 0.6), -0.6, 0.8)).normalized(), 0.034, i * 1.3, ((0.92, 0.32, 0.26), (0.96, 0.80, 0.28), (0.95, 0.92, 0.88), (0.30, 0.52, 0.22))[i % 4]))
dama("Matelda", (0.90, 0.80, 0.70), None, 0.06, 0, su=6, giro=14, lunghi=0.20, corona=(0.86, 0.42, 0.40))
dama("Beatrice", (0.80, 0.13, 0.10), (0.26, 0.52, 0.28), 0.08, 2, su=4, lunghi=0.10, velo=(0.95, 0.94, 0.92), corona=(0.42, 0.56, 0.30))      # «sovra candido vel cinta d'uliva … vestita di color di fiamma viva»
dama("Danzatrice", (0.92, 0.91, 0.89), None, 0.07, 1, su=-6, giro=-20, lato=8, lunghi=0.16)
@persona("Seniore", 2000, 0.0092)
def _(b):      # «ventiquattro seniori, a due a due, coronati venien di fiordaliso»
    gonna(b, 0.54, BIANCO); busto(b, 0.54, BIANCO); manto(b, 0.54, (0.84, 0.82, 0.78)); braccio(b, 1, (0.15, -0.05, 0.66), (0.05, -0.19, 0.68), BIANCO, larga=1.3); braccio(b, -1, (-0.15, -0.05, 0.65), (-0.03, -0.19, 0.64), BIANCO, larga=1.3)
    b.ellisse((0.0, -0.215, 0.665), (0.055, 0.018, 0.040), (0.45, 0.24, 0.14)); capo(b, capelli=CANUTO, barba=0.11, lunghi=0.06, corona=(0.94, 0.94, 0.90))


# ---------- gli angeli ----------

def angelo(nome, veste, penne, punta, modo, braccia, z0=0.55, manto_col=None, **kw):
    @persona(nome, 2600, 0.0085)
    def f(b):
        gonna(b, z0, veste, 0.165, 0.185, 11, 0.13, 0.05); busto(b, z0, veste); cintura(b, z0 + 0.03, ORO); ali_penne(b, modo, penne, punta)
        for s, (g, p) in zip((1, -1), braccia):
            m = braccio(b, s, g, p, veste, z0, 1.4)
            if kw.get("spada") and s == -1: spada(b, m, kw["spada"], kw.get("lama", 0.62))
        capo(b, su=kw.get("su", 0), giro=kw.get("giro", 0), lunghi=0.12, capelli=(0.80, 0.62, 0.32))
_dona = [((0.19, -0.04, 0.70), (0.30, -0.22, 0.78)), ((-0.17, -0.03, 0.67), (-0.24, -0.20, 0.66))]
angelo("AngeloNocchiero", (0.93, 0.92, 0.90), (0.95, 0.94, 0.92), (1.0, 0.93, 0.78), "alte", [((0.17, -0.04, 0.68), (0.16, -0.22, 0.72)), ((-0.17, -0.04, 0.68), (-0.16, -0.22, 0.72))])      # «trattando l'aere con l'etterne penne»
angelo("AngeloPasso", (0.94, 0.90, 0.82), (0.96, 0.93, 0.88), (0.98, 0.78, 0.46), "aperte", _dona, su=8)
angelo("AngeloQuieto", (0.93, 0.92, 0.89), (0.95, 0.93, 0.90), (0.94, 0.80, 0.56), "raccolte", _dona, su=10)
angelo("AngeloVerde", (0.44, 0.66, 0.32), (0.46, 0.70, 0.34), (0.72, 0.84, 0.44), "aperte", [((0.18, -0.03, 0.68), (0.22, -0.20, 0.64)), ((-0.19, -0.05, 0.72), (-0.22, -0.22, 0.86))], spada=(-0.15, -0.35, 1), lama=0.34, su=10)      # «verdi come fogliette pur mo nate», le spade tronche
@persona("AngeloPorta", 3000, 0.0085)
def _(b):      # siede sulla soglia di diamante: «cenere, o terra che secca si cavi, d'un color fora col suo vestimento»
    c = CENERE; b.tornio([((0, -0.02, 0.0), pieghe(0.17, 0.20, 10, 0.12)), ((0, -0.06, 0.18), pieghe(0.150, 0.19, 10, 0.10, 0.2)), ((0, -0.04, 0.33), pieghe(0.135, 0.17, 10, 0.05)), ((0, 0.02, 0.40), (0.105, 0.095))], c)
    for s in (1, -1): b.tubo([(0.055 * s, 0.0, 0.36), (0.080 * s, -0.20, 0.36), (0.085 * s, -0.22, 0.04)], [0.078, 0.066, 0.058], c, 9)
    busto(b, 0.38, c); da, db, dc = len(b.v), len(b.macchie), len(b.foglie); ali_penne(b, "raccolte", (0.92, 0.90, 0.86), (0.95, 0.80, 0.52)); trasforma(b, Matrix.Translation((0, 0, -0.16)), da, db, dc)
    m = braccio(b, -1, (-0.16, -0.06, 0.50), (-0.13, -0.24, 0.52), c, 0.38, 1.4); braccio(b, 1, (0.16, -0.06, 0.49), (0.09, -0.22, 0.42), c, 0.38, 1.4)
    spada(b, m, (0.05, -0.18, 1), 0.66, (0.95, 0.95, 0.90)); capo(b, 0.755, su=4, lunghi=0.12, capelli=(0.80, 0.62, 0.32))


# ---------- animali, carro, barca, candelabro ----------

def quadrupede(b, col, zampa=None, k=1.0, passo=1, robusto=1.0, zoccoli=True, alto=0.52):
    zampa = zampa or col; r = robusto; E = lambda c, q, cc=col: b.ellisse(V(c) * k, [x * k for x in q], cc)
    E((0, 0.02, alto + 0.10), (0.125 * r, 0.20, 0.145 * r)); E((0, 0.28, alto + 0.09), (0.120 * r, 0.28, 0.130 * r)); E((0, 0.52, alto + 0.10), (0.125 * r, 0.17, 0.140 * r))
    for x, y, p in ((0.075, -0.02, -0.14 * passo), (-0.075, 0.0, 0.05), (0.075, 0.55, 0.05), (-0.075, 0.58, -0.09 * passo)):
        dietro = y > 0.3
        b.tubo([V(q) * k for q in ((x, y, alto + 0.06), (x, y + p * 0.4 - (0.02 if dietro else 0), alto * 0.62), (x, y + p + (0.06 if dietro else -0.01), alto * 0.34), (x, y + p, 0.07), (x, y + p - 0.02, 0.022))], [q * k for q in (0.078 * r, 0.054 * r, 0.032 * r, 0.027 * r, 0.036 * r)], zampa, 9)
        b.ellisse(V((x, y + p - 0.035, 0.022)) * k, [q * k for q in (0.036, 0.048 if zoccoli else 0.062, 0.024)], (0.16, 0.12, 0.10) if zoccoli else zampa)
def leone(b, col, criniera, testa=True):
    quadrupede(b, col, robusto=1.02, zoccoli=False); b.tubo([(0, 0.66, 0.62), (0.03, 0.80, 0.50), (0.05, 0.86, 0.34), (0.03, 0.96, 0.30)], [0.026, 0.020, 0.017, 0.034], col, 7)
    if not testa: return
    for i in range(16): a = i / 16 * math.tau; b.ellisse((0.105 * math.sin(a), -0.13, 0.80 + 0.125 * math.cos(a)), (0.052, 0.085, 0.060), criniera)
    b.ellisse((0, -0.05, 0.72), (0.12, 0.13, 0.16), criniera); b.ellisse((0, -0.21, 0.81), (0.070, 0.080, 0.074), col); b.ellisse((0, -0.285, 0.785), (0.042, 0.050, 0.038), [min(1, x * 1.15) for x in col]); b.ellisse((0, -0.330, 0.800), (0.018, 0.012, 0.012), SCURO)
    for s in (1, -1): b.macchie.append((V((0.032 * s, -0.270, 0.835)), 0.013, SCURO)); b.ellisse((0.065 * s, -0.15, 0.885), (0.022, 0.016, 0.024), col)
AL_GRANDI = ([(0.06, 0.06, 0.70), (0.22, 0.12, 0.98), (0.34, 0.18, 1.26), (0.42, 0.24, 1.58)], (0.10, 0.65, -0.6), (0.25, 0.70, 0.9), 0.46, 0.62)
@figura("Grifone", 3400, 0.0115, liscia=2, ao=0.35)
def _(b):      # «le membra d'oro avea quant' era uccello, e bianche l'altre, di vermiglio miste»
    corpo = (0.90, 0.80, 0.74); leone(b, corpo, corpo, False); trasforma(b, Matrix.Identity(4))
    b.tubo([(0, 0.04, 0.66), (0, -0.10, 0.80), (0, -0.15, 0.95), (0, -0.17, 1.04)], [0.150, 0.118, 0.082, 0.070], ORO, 12); b.ellisse((0, -0.20, 1.06), (0.062, 0.085, 0.066), ORO)
    b.tubo([(0, -0.26, 1.065), (0, -0.325, 1.055), (0, -0.350, 1.005)], [0.036, 0.024, 0.008], (0.95, 0.80, 0.40), 8)
    for s in (1, -1): b.macchie.append((V((0.045 * s, -0.245, 1.085)), 0.013, SCURO)); b.arto((0.035 * s, -0.15, 1.11), (0.055 * s, -0.10, 1.17), 0.018, 0.005, ORO, 6)
    rnd = random.Random(2)
    for i in range(70):
        a = rnd.uniform(-2.6, 2.6); t = rnd.random(); q = lungo([(0, 0.02, 0.62), (0, -0.10, 0.78), (0, -0.15, 0.95), (0, -0.17, 1.03)], t); r = 0.150 - 0.080 * t; n = V((math.sin(a), -math.cos(a), 0.15)).normalized()
        b.foglie.append((q + n * r, V((n.x * 0.35, n.y * 0.35 + 0.25, -1)), n, 0.115 - 0.04 * t, 0.055, ORO, (0.98, 0.84, 0.46)))
    ali_penne(b, AL_GRANDI, ORO, (1.0, 0.88, 0.52), k=1.05)
SEI = [([(0.06, 0.10, 0.66), (0.20, 0.14, 0.86), (0.32, 0.18, 1.04), (0.42, 0.20, 1.22)], (0.15, 0.55, -0.7), (0.6, 0.55, 0.7), 0.30, 0.40), ([(0.07, 0.16, 0.64), (0.20, 0.22, 0.76), (0.34, 0.26, 0.86), (0.48, 0.28, 0.90)], (0.15, 0.55, -0.8), (1, 0.5, 0.0), 0.28, 0.36)]
def sei_ali(b, c=(0.60, 0.70, 0.44)):      # «ognuno era pennuto di sei ali; le penne piene d'occhi»
    for a in SEI: ali_penne(b, a, c, (0.88, 0.86, 0.56), densita=0.6)
@figura("LeoneAlato", 2600, 0.012, liscia=2)
def _(b): leone(b, (0.74, 0.54, 0.30), (0.52, 0.32, 0.16)); sei_ali(b)
def toro(b, col=(0.62, 0.48, 0.38)):
    quadrupede(b, col, robusto=1.18, alto=0.46); b.tubo([(0, 0.0, 0.64), (0, -0.16, 0.70), (0, -0.25, 0.72)], [0.135, 0.105, 0.075], col, 10); b.tubo([(0, -0.24, 0.74), (0, -0.33, 0.68), (0, -0.40, 0.62)], [0.070, 0.056, 0.044], col, 9); b.ellisse((0, -0.415, 0.615), (0.040, 0.026, 0.028), (0.30, 0.22, 0.19))
    for s in (1, -1): b.tubo([(0.045 * s, -0.25, 0.79), (0.13 * s, -0.26, 0.83), (0.16 * s, -0.28, 0.93)], [0.020, 0.016, 0.005], AVORIO, 7); b.ellisse((0.095 * s, -0.23, 0.755), (0.045, 0.014, 0.022), col); b.macchie.append((V((0.055 * s, -0.31, 0.73)), 0.013, SCURO))
    b.tubo([(0, 0.68, 0.58), (0, 0.74, 0.42), (0, 0.73, 0.24)], [0.020, 0.014, 0.026], col, 6)
@figura("ToroAlato", 2600, 0.012, liscia=2)
def _(b): toro(b); sei_ali(b)
@figura("Bue", 1700, 0.013, liscia=2)
def _(b): toro(b)
@figura("AquilaAlata", 2200, 0.010, liscia=2)
def _(b):
    c = (0.46, 0.33, 0.20); b.tubo([(0, 0.14, 0.24), (0, 0.04, 0.40), (0, -0.04, 0.58), (0, -0.07, 0.72)], [0.10, 0.15, 0.13, 0.075], c, 12); b.ellisse((0, -0.09, 0.78), (0.060, 0.075, 0.062), (0.88, 0.84, 0.76)); b.tubo([(0, -0.145, 0.785), (0, -0.195, 0.775), (0, -0.215, 0.735)], [0.030, 0.020, 0.007], ORO, 7)
    for s in (1, -1): b.macchie.append((V((0.040 * s, -0.130, 0.800)), 0.011, SCURO)); b.tubo([(0.06 * s, 0.03, 0.30), (0.065 * s, 0.0, 0.14), (0.06 * s, -0.01, 0.02)], [0.055, 0.026, 0.020], ORO, 7); b.ellisse((0.06 * s, -0.045, 0.014), (0.036, 0.060, 0.014), ORO)
    for i in range(7): b.foglie.append((V(((i - 3) * 0.028, 0.16, 0.26)), V(((i - 3) * 0.10, 0.75, -0.55)), V((0, 0.5, 0.8)), 0.36, 0.075, c, (0.80, 0.72, 0.58)))
    trasforma(b, Matrix.Translation((0, 0, 0.0))); sei_ali(b, (0.52, 0.38, 0.24))
@figura("CavalloTraiano", 3200, 0.0115, liscia=2)
def _(b):
    c = (0.70, 0.64, 0.56); quadrupede(b, c, alto=0.56); b.tubo([(0, -0.02, 0.72), (0, -0.16, 0.90), (0, -0.25, 1.06)], [0.125, 0.090, 0.066], c, 10); b.tubo([(0, -0.24, 1.09), (0, -0.33, 1.01), (0, -0.41, 0.91)], [0.062, 0.048, 0.034], c, 9)
    b.tubo([(0, -0.17, 1.13), (0, -0.09, 1.00), (0, 0.02, 0.86)], [0.022, 0.034, 0.026], (0.40, 0.32, 0.26), 8); b.tubo([(0, 0.68, 0.70), (0, 0.80, 0.60), (0, 0.82, 0.32)], [0.030, 0.045, 0.012], (0.40, 0.32, 0.26), 8)
    for s in (1, -1): b.arto((0.032 * s, -0.23, 1.13), (0.036 * s, -0.22, 1.20), 0.016, 0.005, c, 6)
    da, db, dc = len(b.v), len(b.macchie), len(b.foglie); v = (0.66, 0.24, 0.20); busto(b, 0.20, (0.76, 0.62, 0.36)); manto(b, 0.20, v, 8, -0.05, 1.15, 0.07)
    for s in (1, -1): b.tubo([(0.06 * s, 0, 0.18), (0.15 * s, -0.10, 0.10), (0.155 * s, -0.04, -0.18), (0.155 * s, -0.10, -0.21)], [0.066, 0.052, 0.034, 0.022], (0.76, 0.62, 0.36), 9)
    braccio(b, 1, (0.16, -0.06, 0.32), (0.10, -0.20, 0.28), v, 0.20); braccio(b, -1, (-0.17, -0.06, 0.36), (-0.16, -0.22, 0.50), v, 0.20); capo(b, 0.575, capelli=(0.36, 0.26, 0.18), corona=(0.40, 0.50, 0.28)); trasforma(b, Matrix.Translation((0, 0.20, 0.60)), da, db, dc)

@figura("Carro", 4200, 0.0125, liscia=1, ao=0.35)
def _(b):      # «un carro, in su due rote, trïunfale»
    for s in (1, -1):
        c = V((0.42 * s, 0, 0.34)); P = lambda a, r: c + V((0, math.cos(a) * r, math.sin(a) * r))
        b.tubo([P(i / 32 * math.tau, 0.31) for i in range(33)], [0.028] * 33, ORO, 8); b.tubo([P(i / 24 * math.tau, 0.10) for i in range(25)], [0.022] * 25, ORO, 7); b.ellisse(c, (0.060, 0.060, 0.060), ROSSO)
        for i in range(10): b.arto(P(i / 10 * math.tau, 0.05), P(i / 10 * math.tau, 0.30), 0.017, 0.014, (0.92, 0.84, 0.66), 6)
    b.arto((-0.42, 0, 0.34), (0.42, 0, 0.34), 0.028, 0.028, ORO, 8); b.lastra([(-0.33, -0.36, 0.44), (0.33, -0.36, 0.44), (0.33, 0.40, 0.44), (-0.33, 0.40, 0.44)], 0.045, (0.86, 0.80, 0.68), (0, 0, 1))
    giro = [(0.33 * math.sin(a) * (1.05 if abs(a) > 0.1 else 1), -0.02 - 0.38 * math.cos(a), 0.46) for a in np.linspace(-2.1, 2.1, 19)]
    for i in range(18):
        p, q = V(giro[i]), V(giro[i + 1]); h0, h1 = [0.36 - 0.12 * (abs(j - 9) / 9) ** 2 for j in (i, i + 1)]; n = V((p.x + q.x, p.y + q.y + 0.04, 0))
        b.lastra([p, q, q + V((0, 0, h1)), p + V((0, 0, h0))], 0.044, ROSSO if i % 3 else (0.92, 0.84, 0.66), n); b.arto(p + V((0, 0, h0)), q + V((0, 0, h1)), 0.019, 0.019, ORO, 7); b.arto(p, q, 0.017, 0.017, ORO, 7)
    b.tubo([(0, -0.38, 0.44), (0, -0.70, 0.40), (0, -1.05, 0.52)], [0.032, 0.028, 0.024], ORO, 8); b.arto((-0.16, -1.05, 0.53), (0.16, -1.05, 0.53), 0.022, 0.022, ORO, 7)
@figura("Candelabro", 900, 0.0095, liscia=1)
def _(b):
    b.tornio([((0, 0, z), (r, r)) for z, r in ((0, .15), (.03, .15), (.06, .09), (.12, .035), (.30, .024), (.33, .046), (.37, .024), (.62, .022), (.65, .044), (.69, .022), (.90, .024), (.95, .080), (.99, .090), (1.0, .03))], ORO, 14); b.arto((0, 0, 0.98), (0, 0, 1.10), 0.030, 0.026, (0.96, 0.93, 0.84), 8)
@figura("BarcaAngelo", 2200, 0.018, liscia=2, ao=0.4)
def _(b):      # «un vasello snelletto e leggero, tanto che l'acqua nulla ne 'nghiottiva»: senza remi né vela
    c, st = (0.90, 0.86, 0.78), np.linspace(-1, 1, 23)
    m = lambda t: 0.30 * (1 - abs(t) ** 2.4) + 0.012; alt = lambda t: 0.24 + 0.34 * abs(t) ** 3.2; chi = lambda t: 0.02 + 0.20 * abs(t) ** 3.5
    for t, u in zip(st, st[1:]):
        for s in (1, -1):
            A, B, C, D = [V((m(q) * w * s, q * 1.45, h)) for q, w, h in ((t, 0.45, chi(t)), (u, 0.45, chi(u)), (u, 1.0, alt(u)), (t, 1.0, alt(t)))]
            b.lastra([A, B, C, D], 0.040, c, (s, 0, -0.5)); b.arto(D, C, 0.030, 0.030, ORO, 6); b.lastra([V((0, t * 1.45, chi(t) - 0.01)), V((0, u * 1.45, chi(u) - 0.01)), B, A], 0.040, (0.72, 0.62, 0.48), (0, 0, 1))
    for s in (1, -1): b.tubo([(0, 1.44 * s, 0.56), (0, 1.52 * s, 0.70), (0, 1.44 * s, 0.80), (0, 1.36 * s, 0.75)], [0.032, 0.030, 0.026, 0.018], ORO, 8)
    for y in (-0.7, -0.2, 0.3, 0.8): b.arto((-0.24, y, 0.20), (0.24, y, 0.20), 0.030, 0.030, (0.72, 0.62, 0.48), 6)
@figura("Arca", 1200, 0.013, liscia=1)
def _(b):      # l'arca santa sul carro tirato dai buoi
    for z, r in ((0.40, 0.045), (0.62, 0.045)): b.lastra([(-0.20, -0.32, z), (0.20, -0.32, z), (0.20, 0.32, z), (-0.20, 0.32, z)], r, ORO, (0, 0, 1))
    b.lastra([(-0.18, -0.30, 0.51), (0.18, -0.30, 0.51), (0.18, 0.30, 0.51), (-0.18, 0.30, 0.51)], 0.20, (0.80, 0.70, 0.50), (0, 0, 1))
    for s in (1, -1):
        b.tubo([(0.24 * s, math.cos(i / 20 * math.tau) * 0.19, 0.20 + math.sin(i / 20 * math.tau) * 0.19) for i in range(21)], [0.022] * 21, AVORIO, 6); b.ellisse((0, 0.15 * s, 0.72), (0.05, 0.06, 0.09), ORO); b.lastra([(0.03, 0.12 * s, 0.76), (-0.03, 0.12 * s, 0.76), (-0.03, -0.02 * s, 0.90), (0.03, -0.02 * s, 0.90)], 0.025, ORO, (0, 1, 1))
        for i in range(4): b.arto((0.24 * s, 0, 0.20), (0.24 * s, math.cos(i * 1.57) * 0.18, 0.20 + math.sin(i * 1.57) * 0.18), 0.014, 0.014, AVORIO, 5)

def pianta(nome, seme, rovescia, foglia, frutto, foglie, facce=2600):
    @figura(nome, facce, 0.018, liscia=1, ao=0.35, fondo=0.25)
    def f(b):      # «come abete in alto si digrada di ramo in ramo, così quello in giuso»
        rnd = random.Random(seme); leg = (0.36, 0.27, 0.20); b.tubo([(0, 0, -0.04), (0.02, 0.01, 0.4), (-0.02, 0.0, 0.9), (0.02, 0.01, 1.5), (0, 0, 2.0)], [0.085, 0.058, 0.050, 0.038, 0.014], leg, 10)
        for i in range(6): a = i / 6 * math.tau + 0.3; b.arto((0, 0, 0.09), (0.20 * math.cos(a), 0.20 * math.sin(a), -0.03), 0.045, 0.018, leg, 7)
        for i in range(30):
            t = i / 29; z = 0.62 + 1.34 * t; l = ((0.30 + 0.95 * t) if nome == 'AlberoFiorito' else (0.24 + 0.74 * t)) if rovescia else (0.62 - 0.42 * t); a = i * 2.4 + rnd.uniform(-0.3, 0.3); d = V((math.cos(a), math.sin(a), 0))
            p = [V((0, 0, z)), V((0, 0, z + 0.05)) + d * l * 0.5, V((0, 0, z + 0.13 + 0.06 * rnd.random())) + d * l]; b.tubo(p, [0.028, 0.019, 0.008], leg, 6)
            for j in range(foglie):
                q = lungo(p, 0.25 + 0.75 * rnd.random()) + V([rnd.gauss(0, 0.075) for _ in range(3)]); u = V((d.x + rnd.uniform(-0.7, 0.7), d.y + rnd.uniform(-0.7, 0.7), 0.7 + rnd.uniform(-0.4, 0.5))).normalized()
                k = frutto and j % 9 == 0; col = frutto if k else [x * rnd.uniform(0.75, 1.25) for x in foglia]; b.foglie.append((q, u, 0.050 if k else rnd.uniform(0.036, 0.062), rnd.uniform(0, 6), col))
pianta("AlberoGolosi", 4, True, (0.24, 0.44, 0.17), (0.92, 0.42, 0.14), 84); pianta("AlberoSpoglio", 7, True, (0.3, 0.3, 0.2), None, 0); pianta("AlberoFiorito", 7, True, (0.74, 0.50, 0.62), (0.52, 0.36, 0.60), 100)      # «men che di rose e più che di vïole colore aprendo»

LEGGERE |= {"SuperboA", "SuperboB", "InvidiosoA", "InvidiosoB", "InvidiosoC", "Avaro", "GolosoA", "GolosoB", "Belacqua"}
_fine = _motore[_taglio:]; _griglia = "    col = 8; righe"; assert _griglia in _fine      # nell'anteprima solo le figure intere
exec(compile(_fine.replace(_griglia, """    for o in fatti: o.hide_render = o.name[-2:] in ("_L", "_M")
    fatti = [o for o in fatti if not o.hide_render]; col = 7; righe"""), "figure_inferno.py", "exec"))
