# Genera le figure dell'Inferno in 3D (anime dannate in posa, Dante, Virgilio, Minosse, giganti, Gerione, diavoli,
# arpie, centauri, alberi) come statue morbide: volumi semplici fusi insieme, lisciati e alleggeriti.
# Il colore (con l'ombra nelle pieghe) sta nei vertici: nessuna texture.
#
#   blender -b --factory-startup -P strumenti/figure_inferno.py -- uscita.fbx [anteprima.png] [solo=nome1,nome2]
#
# Convenzioni: Z in alto, la figura guarda verso -Y (in Unity: verso +Z), altezza di un uomo in piedi = 1.
import bpy, bmesh, sys, math, random, time
import numpy as np
from mathutils import Vector, Matrix, Euler
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import figure_scolpite

argomenti = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
USCITA = argomenti[0] if argomenti else "Anime.fbx"
ANTEPRIMA = next((a for a in argomenti[1:] if a.endswith(".png")), None)
SOLO = next((a[5:].split(",") for a in argomenti[1:] if a.startswith("solo=")), None)

PELLE = (0.74, 0.66, 0.57)
PANNO = (0.44, 0.38, 0.33)
CAPELLI = (0.24, 0.18, 0.14)
SCURO = (0.10, 0.07, 0.06)


# ---------- volumi di base ----------

class Corpo:
    """Raccoglie volumi chiusi (vertici, facce, colore); 'fonde' li unisce in una statua sola."""

    def __init__(self):
        self.v, self.f, self.c = [], [], []
        self.foglie = []    # (centro, verso fuori, lato, giro, colore): foglioline aggiunte dopo la fusione
        self.macchie = []   # (centro, raggio, colore): occhi, bocche, disegni
        self.intera = None  # una figura già scolpita per conto suo
        self.teste = []     # (dove, opzioni): teste scolpite a parte, per le figure che si vedono da vicino

    def aggiungi(self, verts, facce, colore):
        k = len(self.v)
        self.v.extend([tuple(p) for p in verts])
        self.f.extend([tuple(i + k for i in fa) for fa in facce])
        self.c.extend([colore] * len(verts))

    def ellisse(self, centro, raggi, colore=PELLE, rot=None, fasce=8, spicchi=12):
        m = rot.to_3x3() if rot is not None else Matrix.Identity(3)
        c = Vector(centro)
        vs, fs = [c + m @ Vector((0, 0, raggi[2]))], []
        for i in range(1, fasce):
            a = math.pi * i / fasce
            for j in range(spicchi):
                b = 2 * math.pi * j / spicchi
                vs.append(c + m @ Vector((math.sin(a) * math.cos(b) * raggi[0], math.sin(a) * math.sin(b) * raggi[1], math.cos(a) * raggi[2])))
        vs.append(c + m @ Vector((0, 0, -raggi[2])))
        for j in range(spicchi):
            fs.append((0, 1 + j, 1 + (j + 1) % spicchi))
        for i in range(fasce - 2):
            for j in range(spicchi):
                a0 = 1 + i * spicchi + j; a1 = 1 + i * spicchi + (j + 1) % spicchi
                fs.append((a0, a0 + spicchi, a1 + spicchi, a1))
        ult = len(vs) - 1; base = 1 + (fasce - 2) * spicchi
        for j in range(spicchi):
            fs.append((ult, base + (j + 1) % spicchi, base + j))
        self.aggiungi(vs, fs, colore)

    def arto(self, p0, p1, r0, r1, colore=PELLE, lati=10):
        """Tronco di cono con le estremità tonde."""
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        if d.length < 1e-5:
            return
        q = d.to_track_quat('Z', 'X').to_matrix()
        vs, fs = [], []
        for p, r in ((p0, r0), (p1, r1)):
            for j in range(lati):
                b = 2 * math.pi * j / lati
                vs.append(p + q @ Vector((math.cos(b) * r, math.sin(b) * r, 0)))
        for j in range(lati):
            j1 = (j + 1) % lati
            fs.append((j, j1, lati + j1, lati + j))
        fs.append(tuple(reversed(range(lati)))); fs.append(tuple(range(lati, 2 * lati)))
        self.aggiungi(vs, fs, colore)
        self.ellisse(p0, (r0, r0, r0), colore, fasce=6, spicchi=lati)
        self.ellisse(p1, (r1, r1, r1), colore, fasce=6, spicchi=lati)

    def tubo(self, punti, raggi, colore, lati=10):
        for i in range(len(punti) - 1):
            self.arto(punti[i], punti[i + 1], raggi[i], raggi[i + 1], colore if not callable(colore) else colore(i), lati)

    def tornio(self, anelli, colore, lati=28):
        """anelli: lista di (centro, funzione raggio(angolo)); superficie chiusa sopra e sotto."""
        vs, fs = [], []
        for c, r in anelli:
            for j in range(lati):
                b = 2 * math.pi * j / lati
                rr = r(b) if callable(r) else r
                if not isinstance(rr, tuple): rr = (rr, rr)
                vs.append(Vector(c) + Vector((math.cos(b) * rr[0], math.sin(b) * rr[1], 0)))
        n = len(anelli)
        for i in range(n - 1):
            for j in range(lati):
                j1 = (j + 1) % lati
                fs.append((i * lati + j, i * lati + j1, (i + 1) * lati + j1, (i + 1) * lati + j))
        fs.append(tuple(reversed(range(lati)))); fs.append(tuple(range((n - 1) * lati, n * lati)))
        self.aggiungi(vs, fs, colore)

    def lastra(self, contorno, spessore, colore, normale):
        """poligono piano (o quasi) con uno spessore: ali."""
        n = Vector(normale).normalized() * spessore * 0.5
        c = [Vector(p) for p in contorno]; k = len(c)
        vs = [p + n for p in c] + [p - n for p in c]
        fs = [tuple(range(k)), tuple(reversed(range(k, 2 * k)))]
        for j in range(k):
            j1 = (j + 1) % k
            fs.append((j1, j, k + j, k + j1))
        self.aggiungi(vs, fs, colore)


# ---------- uomo in posa ----------

def vettore(v, lato):
    """(laterale verso fuori, avanti, alto) -> coordinate di Blender"""
    return Vector((v[0] * lato, -v[1], v[2]))


def uomo(b, posa, k=1.0, muscoli=1.0, pelle=PELLE, panno=PANNO, capelli=CAPELLI, barba=False, chioma=0.0, dita=False,
         perizoma=True, base=(0, 0, 0), corna=False, volto=True, fiero=False):
    """Aggiunge a 'b' un corpo umano. posa: pelvi (z), inclina (avanti, lato, giro), busto, testa (su/giù, giro),
    bS/bD (braccio, avambraccio) nel telaio del petto, gS/gD (coscia, stinco) nel mondo o, con 'gambe_locali', nel telaio del bacino."""
    m = muscoli
    inc = posa.get("inclina", (0, 0, 0))
    giro = Matrix.Rotation(math.radians(inc[2]), 4, 'Z')
    rot = giro @ Matrix.Rotation(math.radians(inc[1]), 4, 'Y') @ Matrix.Rotation(math.radians(inc[0]), 4, 'X')
    pel = Vector(base) + Vector((0, 0, posa.get("pelvi", 0.53))) * k
    petto = rot @ Matrix.Rotation(math.radians(posa.get("busto", 0)), 4, 'X') @ Matrix.Rotation(math.radians(posa.get("torsione", 0)), 4, 'Z')
    P = lambda v: pel + rot @ (Vector(v) * k)
    vita = P((0, 0, 0.09))
    C = lambda v: vita + petto @ (Vector(v) * k)
    e = lambda c, r, col=pelle, rr=petto: b.ellisse(c, [x * k for x in r], col, rr)

    # tronco
    e(P((0, 0, 0.0)), (0.092 * m, 0.068 * m, 0.072), rr=rot)
    e(P((0, 0.004, 0.075)), (0.076 * m, 0.058 * m, 0.075), rr=rot)
    e(C((0, 0.0, 0.03)), (0.078 * m, 0.058 * m, 0.08))
    e(C((0, 0.0, 0.13)), (0.105 * m, 0.068 * m, 0.105))
    for s in (1, -1):
        e(C((0.045 * m * s, -0.042 * m, 0.145)), (0.052 * m, 0.030 * m, 0.042))      # pettorali
        e(C((0.05 * m * s, 0.045 * m, 0.14)), (0.05 * m, 0.03 * m, 0.07))             # scapole
        e(C((0.112 * m * s, 0.0, 0.185)), (0.040 * m, 0.038 * m, 0.040))              # spalle
        e(P((0.045 * s, 0.045, -0.035)), (0.05 * m, 0.045 * m, 0.055), rr=rot)        # glutei
    # collo e testa
    tp, tg = posa.get("testa", (0, 0))
    collo0, collo1 = C((0, 0.005, 0.21)), C((0, -0.012, 0.275))
    b.arto(collo0, collo1, 0.036 * m * k, 0.030 * m * k, pelle)
    t = petto @ Matrix.Rotation(math.radians(tg), 4, 'Z') @ Matrix.Rotation(math.radians(tp), 4, 'X')
    T = lambda v: collo1 + t @ (Vector(v) * k)
    if fiero is not False:
        b.teste.append((Matrix.Translation(collo1) @ t @ Matrix.Scale(k, 4), dict(dict(pelle=pelle), **fiero))); capelli = barba = volto = None
    else:
        b.ellisse(T((0, -0.004, 0.062)), [x * k for x in (0.050, 0.060, 0.064)], pelle, t)
        b.ellisse(T((0, -0.022, 0.026)), [x * k for x in (0.034, 0.038, 0.038)], pelle, t)
        b.ellisse(T((0, -0.066, 0.045)), [x * k for x in (0.010, 0.014, 0.018)], pelle, t)
    if volto:
        for s in (1, -1):
            b.macchie.append((T((0.020 * s, -0.060, 0.058)), 0.016 * k, SCURO))
        b.macchie.append((T((0, -0.060, 0.016)), 0.013 * k, SCURO))
    if capelli:
        b.ellisse(T((0, 0.014, 0.076)), [x * k for x in (0.054, 0.056, 0.056)], capelli, t)
        if chioma > 0:
            verso = Vector(posa.get("vento", (0, 0.4, -1))).normalized()
            p0 = T((0, 0.035, 0.07)); r = 0.040 * k
            for i in range(5):
                p1 = p0 + (verso + Vector((0.18 * math.sin(i * 1.7), 0, 0.12 * math.cos(i * 1.3)))) * chioma * k / 5
                b.arto(p0, p1, r, r * 0.72, capelli, 8); p0, r = p1, r * 0.72
    if barba:
        b.ellisse(T((0, -0.045, -0.012)), [x * k for x in (0.030, 0.026, 0.050)], capelli or CAPELLI, t)
    if corna:
        for s in (1, -1):
            p = [T((0.032 * s, -0.012, 0.11)), T((0.058 * s, -0.02, 0.145)), T((0.060 * s, -0.045, 0.18))]
            b.tubo(p, [0.013 * k, 0.010 * k, 0.005 * k], SCURO, 8)
    if fiero is not False:      # muscoli in vista: trapezi, clavicole, pettorali divisi, addome, dentati
        for s in (1, -1):
            b.arto(T((0.020 * s, 0.022, -0.012)), C((0.095 * m * s, 0.018, 0.205)), 0.026 * k, 0.022 * k, pelle)
            b.tubo([C((0.012 * s, -0.052 * m, 0.202)), C((0.055 * m * s, -0.046 * m, 0.212)), C((0.105 * m * s, -0.020 * m, 0.214))], [0.0085 * k, 0.0080 * k, 0.0090 * k], pelle, 8)
            e(C((0.050 * m * s, -0.050 * m, 0.150)), (0.044 * m, 0.026 * m, 0.032)); e(C((0.074 * m * s, -0.040 * m, 0.168)), (0.036 * m, 0.024 * m, 0.026))
            for i, z in enumerate((0.088, 0.050, 0.012)): e(C((0.023 * m * s, -0.054 * m, z)), (0.0215 * m, 0.0135 * m, 0.0165))
            for i in range(4): e(C(((0.080 - 0.003 * i) * m * s, -0.034 * m + 0.006 * i, 0.100 - 0.021 * i)), (0.017 * m, 0.020 * m, 0.0085))
            e(C((0.046 * m * s, 0.050 * m, 0.175)), (0.046 * m, 0.022 * m, 0.040)); e(C((0.082 * m * s, 0.026 * m, 0.105)), (0.026 * m, 0.036 * m, 0.060))
    # braccia
    mani = {}
    for nome, s in (("bS", 1), ("bD", -1)):
        su, av = posa.get(nome, ((0.12, 0.05, -1), (0.05, 0.25, -1)))
        sp = C((0.120 * m * s, 0, 0.185))
        go = sp + petto @ (vettore(su, s).normalized() * 0.158 * k)
        po = go + petto @ (vettore(av, s).normalized() * 0.140 * k)
        b.arto(sp, go, 0.031 * m * k, 0.024 * m * k, pelle)
        b.ellisse(sp.lerp(go, 0.45), [0.034 * m * k, 0.034 * m * k, 0.052 * k], pelle, (go - sp).to_track_quat('Z', 'X').to_matrix().to_4x4())
        b.arto(go, po, 0.025 * m * k, 0.016 * m * k, pelle)
        if fiero is not False:      # deltoide, bicipite, tricipite, avambraccio, e il fascio che chiude l'ascella
            u, w = (go - sp).normalized(), (po - go).normalized(); piega = (w - u * w.dot(u)); piega = piega.normalized() if piega.length > 0.05 else petto @ Vector((0, -1, 0)); mq = lambda v: v.to_track_quat('Z', 'X').to_matrix().to_4x4()
            e_ = lambda c, r, v: b.ellisse(c, [x * k * m for x in r], pelle, mq(v))
            e_(sp.lerp(go, 0.22), (0.037, 0.037, 0.042), u); e_(sp.lerp(go, 0.58) + piega * 0.013 * m * k, (0.0215, 0.0215, 0.043), u); e_(sp.lerp(go, 0.50) - piega * 0.014 * m * k, (0.0215, 0.0215, 0.046), u)
            q = w.cross(u); q = q.normalized() if q.length > 0.05 else petto @ Vector((s, 0, 0)); e_(go.lerp(po, 0.26) + q * 0.008 * m * k, (0.0195, 0.0195, 0.042), w); e_(go.lerp(po, 0.30) - q * 0.009 * m * k, (0.0180, 0.0180, 0.044), w)
            b.arto(C((0.074 * m * s, -0.034 * m, 0.152)), sp.lerp(go, 0.34), 0.020 * m * k, 0.018 * m * k, pelle); b.arto(C((0.076 * m * s, 0.034 * m, 0.130)), sp.lerp(go, 0.36), 0.020 * m * k, 0.017 * m * k, pelle)
            for j in range(3): t0 = 0.25 + 0.22 * j; b.arto(go.lerp(po, t0) + piega * 0.0135 * m * k * (1.25 - t0) + q * 0.006 * k * math.sin(j * 2.1), go.lerp(po, t0 + 0.22) + piega * 0.0135 * m * k * (1.03 - t0) + q * 0.006 * k * math.sin(j * 2.1 + 2.1), 0.0062 * m * k, 0.0058 * m * k, pelle, 6)
        d = (po - go).normalized(); q = d.to_track_quat('Z', 'X').to_matrix().to_4x4()
        mano = po + d * 0.028 * k
        b.ellisse(mano, [x * k for x in (0.021 * m, 0.013 * m, 0.032)], pelle, q)
        if dita:
            for g in range(4):
                a = mano + q @ (Vector(((g - 1.5) * 0.011 * m, 0, 0.022)) * k)
                b.arto(a, a + q @ (Vector(((g - 1.5) * 0.004, -0.012, 0.034)) * k), 0.0062 * m * k, 0.0045 * m * k, pelle, 6)
        mani[nome] = (mano, d)
    # gambe
    telaio = rot if posa.get("gambe_locali") else giro
    cosce = []
    for nome, s in (("gS", 1), ("gD", -1)) if not posa.get("senza_gambe") else ():
        su, gi = posa.get(nome, ((0.05, 0.02, -1), (0, -0.03, -1)))
        an = P((0.052 * m * s, 0.0, -0.030))
        gn = an + telaio @ (vettore(su, s).normalized() * 0.235 * k)
        cosce.append((an, gn))
        ca = gn + telaio @ (vettore(gi, s).normalized() * 0.225 * k)
        b.arto(an, gn, 0.054 * m * k, 0.034 * m * k, pelle)
        b.arto(gn, ca, 0.034 * m * k, 0.019 * m * k, pelle)
        d = (ca - gn).normalized()
        b.ellisse(gn.lerp(ca, 0.32) - telaio @ (vettore((0, 1, 0), s) * 0.010 * k), [0.031 * m * k, 0.031 * m * k, 0.065 * k], pelle, d.to_track_quat('Z', 'X').to_matrix().to_4x4())
        pi = posa.get("piedi", (0, 1, -0.12))
        dp = (telaio @ vettore(pi, s)).normalized()
        b.arto(ca, ca + dp * 0.085 * k, 0.021 * k, 0.014 * k, pelle, 8)
    # panno avvolto su bacino e alto delle cosce
    if perizoma:
        e(P((0, 0.004, -0.004)), (0.106 * m, 0.084 * m, 0.062), panno, rot)
        for an, gn in cosce:
            b.arto(an, an.lerp(gn, 0.50), 0.066 * m * k, 0.056 * m * k, panno)
        if len(cosce) == 2:      # la stoffa tesa fra le cosce
            a, c = cosce
            for q in (0.0, 0.2, 0.4): b.arto(a[0].lerp(a[1], q), c[0].lerp(c[1], q), 0.056 * m * k, 0.056 * m * k, panno, 8)
    return dict(mani=mani, T=T, t=t, C=C, petto=petto, P=P, rot=rot)


# ---------- dalla somma di volumi alla statua ----------

def fondi(nome, b, facce, voxel, liscia=4, ao=0.30, variazione=0.10, fondo=0.0, disegno=None, scolpisci=None):
    me = bpy.data.meshes.new(nome); me.from_pydata([tuple(v) for v in b.v], [], b.f); me.update()
    ob = bpy.data.objects.new(nome, me); bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    def mod(tipo, **p):
        md = ob.modifiers.new("m", tipo)
        for a, v in p.items(): setattr(md, a, v)
        bpy.ops.object.modifier_apply(modifier=md.name)
    mod('REMESH', mode='VOXEL', voxel_size=voxel, use_smooth_shade=True)
    if liscia: mod('SMOOTH', factor=0.5, iterations=liscia)
    if scolpisci: scolpisci(ob, mod)
    tri = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if tri > facce: mod('DECIMATE', ratio=facce / tri)
    mod('TRIANGULATE')
    colora(ob, b, ao, variazione, fondo, disegno)
    for dove, op in b.teste:      # la gravità, vista dalla testa inclinata, dice dove cadono capelli e barba
        te = figure_scolpite.testa(g=dove.to_3x3().inverted() @ Vector(b.__dict__.get("vento", (0, 0, -1))), **op); te.data.transform(dove)
        bpy.ops.object.select_all(action='DESELECT'); te.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.join()
    ob.select_set(False)
    return ob


def colora(ob, b, ao, variazione, fondo, disegno):
    me = ob.data
    kd = KDTree(len(b.v))
    for i, p in enumerate(b.v): kd.insert(p, i)
    kd.balance()
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    rnd = random.Random(7)
    raggi = []
    for i in range(28):
        z = 1 - (i + 0.5) / 28 * 0.95; a = i * 2.39996
        r = math.sqrt(max(0, 1 - z * z)); raggi.append(Vector((r * math.cos(a), r * math.sin(a), z)))
    col = []
    for v in me.vertices:
        media, peso = Vector((0, 0, 0)), 0
        for co, i, d in kd.find_n(v.co, 4):
            w = 1 / (d + 0.004); media += Vector(b.c[i]) * w; peso += w
        c = media / peso
        for centro, r, cm in b.macchie:
            d = (v.co - centro).length
            if d < r * 1.6: c = c.lerp(Vector(cm), max(0, 1 - max(0, d - r * 0.6) / r) * 0.9)
        if disegno: c = Vector(disegno(v.co, c))
        q = v.normal.to_track_quat('Z', 'X'); o = v.co + v.normal * ao * 0.03; occ = 0.0
        for d in raggi:
            h = bvh.ray_cast(o, q @ d, ao)
            if h[0] is not None: occ += 1 - h[3] / ao
        luce = (1 - occ / len(raggi)) ** 1.6
        luce *= 1 - fondo * max(0, 1 - v.co.z / 0.25)
        n = 1 + variazione * (math.sin(v.co.x * 41 + v.co.z * 23) * math.sin(v.co.y * 37 - v.co.z * 31))
        col.append([max(0, min(1, x * luce * n)) for x in c])
    at = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
    buf = np.ones(len(me.loops) * 4, dtype=np.float32)
    for i, l in enumerate(me.loops): buf[i * 4:i * 4 + 3] = col[l.vertex_index]
    at.data.foreach_set("color_srgb", buf)
    me.shade_smooth()
    if b.foglie: aggiungi_foglie(ob, b.foglie)


def aggiungi_foglie(ob, foglie):
    """foglie come piccoli quadrati storti, con la normale che guarda fuori dalla chioma (luce morbida)"""
    me = ob.data
    vs = [tuple(v.co) for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]; ns = [tuple(v.normal) for v in me.vertices]
    cv = [None] * len(vs)
    for i, l in enumerate(me.loops): cv[l.vertex_index] = tuple(me.color_attributes["Col"].data[i].color_srgb)
    for q, u, l, a, c in foglie:
        t = u.orthogonal().normalized(); w = u.cross(t); t, w = t * math.cos(a) + w * math.sin(a), w * math.cos(a) - t * math.sin(a)
        t = (t + u * 0.5 * math.sin(a * 3)).normalized(); k = len(vs)
        for x, y in ((-0.5, 0), (0, -0.42), (0.6, 0), (0, 0.42)): vs.append(tuple(q + t * x * l * 1.5 + w * y * l * 1.5)); ns.append(tuple(u)); cv.append((*[min(1, max(0, z)) for z in c], 1))
        fs += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
    nu = bpy.data.meshes.new(me.name); nu.from_pydata(vs, [], fs); nu.update(); nu.shade_smooth()
    at = nu.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER')
    at.data.foreach_set("color_srgb", np.array([cv[l.vertex_index] for l in nu.loops], dtype=np.float32).ravel())
    nu.normals_split_custom_set_from_vertices(ns)
    ob.data = nu

FIGURE = {}
def figura(nome, facce=850, voxel=0.011, **kw):
    def reg(fn):
        FIGURE[nome] = (fn, facce, voxel, kw); return fn
    return reg


# ---------- le anime ----------

POSE = {
    "Cammina": dict(pelvi=0.52, inclina=(8, 0, 0), busto=14, testa=(34, 8), bS=((0.15, 0.35, -1), (0, 0.9, -0.7)), bD=((0.15, -0.35, -1), (0.0, 0.1, -1)),
                    gS=((0.03, 0.42, -1), (0, -0.05, -1)), gD=((0.03, -0.28, -1), (0, -0.62, -1))),
    "Corre": dict(pelvi=0.52, inclina=(20, 0, 0), busto=10, testa=(-18, -12), bS=((0.25, 0.8, -0.6), (0, 0.8, 0.7)), bD=((0.3, -0.9, -0.5), (0.1, 0.1, -1)),
                  gS=((0.03, 0.95, -0.6), (0, -0.35, -1)), gD=((0.03, -0.55, -1), (0, -1, -0.35)), piedi=(0, 0.8, -0.6)),
    "Spinge": dict(pelvi=0.42, inclina=(46, 0, 0), busto=14, testa=(-6, 0), bS=((0.25, 0.9, 0.5), (0.0, 0.5, 0.9)), bD=((0.25, 0.9, 0.5), (0.0, 0.5, 0.9)),
                   gS=((0.05, 0.55, -1), (0, -0.55, -1)), gD=((0.05, -0.75, -0.9), (0, -0.85, -0.8)), piedi=(0, 0.7, -0.6)),
    "Prostrato": dict(pelvi=0.075, inclina=(86, 0, 0), busto=4, testa=(-38, 25), gambe_locali=True, bS=((0.8, 0.10, 0.8), (-0.5, 0.05, 1)), bD=((0.9, 0.1, -0.1), (0.5, 0.05, 1)),
                      gS=((0.18, 0.05, -1), (0.25, 0, -1)), gD=((0.25, 0.42, -0.8), (-0.1, -0.35, -1)), piedi=(0.1, -0.5, -1)),
    "Rannicchiato": dict(pelvi=0.11, inclina=(12, 0, 0), busto=42, testa=(38, 0), bS=((0.35, 0.95, -0.35), (-0.9, 0.55, -0.15)), bD=((0.35, 0.95, -0.35), (-0.9, 0.55, -0.35)),
                         gS=((0.12, 0.75, 0.85), (0, 0.12, -1)), gD=((0.12, 0.8, 0.8), (0, 0.05, -1))),
    "Invoca": dict(pelvi=0.52, inclina=(-6, 0, 0), busto=-10, testa=(-34, 10), bS=((0.55, 0.25, 0.9), (0.0, 0.3, 1)), bD=((0.75, 0.35, 0.5), (0.1, 0.35, 1)),
                   gS=((0.06, 0.12, -1), (0, -0.05, -1)), gD=((0.06, -0.08, -1), (0, -0.12, -1))),
    "Dispera": dict(pelvi=0.52, inclina=(6, 0, 0), busto=16, testa=(28, 0), bS=((0.55, 0.75, 0.3), (-0.75, -0.05, 0.85)), bD=((0.55, 0.75, 0.3), (-0.75, -0.05, 0.85)),
                    gS=((0.06, 0.12, -1), (0, -0.05, -1)), gD=((0.05, -0.12, -1), (0, -0.22, -1))),
    "VolaA": dict(pelvi=0.5, inclina=(72, 18, 0), busto=-22, testa=(-30, 20), gambe_locali=True, vento=(0.1, 1, 0.12), bS=((0.7, 0.5, 0.7), (0.2, 0.4, 1)), bD=((0.9, -0.2, -0.2), (0.6, -0.6, -0.5)),
                  gS=((0.10, 0.15, -1), (0.05, -0.35, -1)), gD=((0.12, -0.25, -1), (0, -0.55, -0.9)), piedi=(0, -0.25, -1)),
    "VolaB": dict(pelvi=0.5, inclina=(-62, -22, 0), busto=-26, testa=(-34, -25), gambe_locali=True, vento=(-0.1, -1, -0.1), bS=((0.8, -0.4, 0.7), (0.5, -0.2, 1)), bD=((0.6, 0.6, 0.6), (-0.1, 0.3, 1)),
                  gS=((0.15, 0.45, -0.9), (0, -0.5, -0.9)), gD=((0.08, 0.1, -1), (0.05, -0.25, -1)), piedi=(0, 0.2, -1)),
    "Supino": dict(pelvi=0.075, inclina=(-87, 0, 0), busto=6, testa=(18, 20), gambe_locali=True, bS=((0.9, 0.12, 0.5), (0.2, 0.7, 0.8)), bD=((0.7, 0.05, -0.8), (0.3, 0.2, -1)),
                   gS=((0.15, 0.5, -0.8), (0, -0.55, -0.85)), gD=((0.15, 0.03, -1), (0.05, 0, -1)), piedi=(0, 0.6, -0.8)),
    "Siede": dict(pelvi=0.10, inclina=(4, 0, 0), busto=20, testa=(22, -10), bS=((0.2, 0.75, -0.7), (-0.55, 0.8, 0.05)), bD=((0.3, 0.5, -0.8), (0.1, 0.8, -0.3)),
                  gS=((0.35, 0.95, 0.35), (-0.1, 0.35, -1)), gD=((0.45, 0.95, 0.1), (-0.8, 0.35, -0.6))),
}

def anima(nome, posa=None, facce=850, **kw):
    @figura(nome, facce)
    def f(b): uomo(b, POSE[posa or nome], **kw)

anima("Cammina"); anima("Corre"); anima("Spinge"); anima("Prostrato"); anima("Rannicchiato"); anima("Invoca"); anima("Dispera"); anima("Supino"); anima("Siede")
anima("VolaA", chioma=0.30, facce=900); anima("VolaB", chioma=0.26, facce=900)

@figura("Coppia", 1500)
def _(b):     # Paolo e Francesca: due anime vicine portate dal vento, mano nella mano
    p = dict(POSE["VolaA"], inclina=(66, 6, 0), testa=(-26, 25))
    p["bD"] = ((0.75, 0.5, 0.45), (0.5, 0.3, 0.8))
    uomo(b, p, base=(0.0, 0, 0.0), chioma=0.34, panno=(0.55, 0.30, 0.28))
    q = dict(POSE["VolaA"], inclina=(62, -6, 0), testa=(-26, -25))
    q["bS"] = ((0.75, 0.5, 0.45), (0.5, 0.3, 0.8)); q["bD"] = ((0.8, -0.1, -0.4), (0.4, -0.4, -0.8))
    uomo(b, q, base=(-0.36, 0.04, 0.03), panno=(0.30, 0.32, 0.42))
    for x, c in ((0.0, (0.55, 0.30, 0.28)), (-0.36, (0.30, 0.32, 0.42))):    # veli nel vento
        p0 = Vector((x, 0.10, 0.50))
        for i in range(6):
            p1 = p0 + Vector((0.03 * math.sin(i * 1.4 + x * 9), 0.095, 0.035 * math.cos(i * 1.1)))
            b.ellisse(p0.lerp(p1, 0.5), (0.055 - 0.005 * i, 0.066, 0.016), c); p0 = p1

@figura("Testa", 260, 0.012)
def _(b):     # Cocito: testa e spalle fuori dal ghiaccio, il viso chino
    uomo(b, dict(pelvi=-0.24, inclina=(4, 0, 0), busto=10, testa=(26, 0), bS=((0.3, 0.2, -1), (0, 0.2, -1)), bD=((0.3, 0.2, -1), (0, 0.2, -1))), perizoma=False)
    taglia(b, -0.06)

@figura("TestaSu", 260, 0.012)
def _(b):     # Tolomea: il volto riverso verso l'alto
    uomo(b, dict(pelvi=-0.29, inclina=(-24, 0, 0), busto=-14, testa=(-44, 0), bS=((0.5, 0.2, -1), (0, 0.2, -1)), bD=((0.5, 0.2, -1), (0, 0.2, -1))), perizoma=False)
    taglia(b, -0.06)

@figura("Gambe", 420, 0.011)
def _(b):     # simoniaci: a testa in giù nel foro, si vedono solo le gambe
    uomo(b, dict(pelvi=-0.02, inclina=(180, 0, 0), gambe_locali=True, bS=((0.1, 0, 1), (0, 0, 1)), bD=((0.1, 0, 1), (0, 0, 1)), gS=((0.10, 0.35, -1), (0, -0.75, -0.8)), gD=((0.12, -0.10, -1), (0, 0.10, -1)), piedi=(0, 0.35, -1)), volto=False, capelli=None)
    taglia(b, -0.08)

@figura("Indovino", 850)
def _(b):     # il viso girato sulle spalle
    uomo(b, dict(POSE["Cammina"], testa=(-16, 178), busto=10), chioma=0.0, barba=True)

@figura("Ladro", 1100)
def _(b):     # avvinghiato da un serpente
    uomo(b, dict(POSE["Corre"], inclina=(6, 0, 0), bS=((0.7, 0.2, 0.7), (0.1, 0.4, 1)), bD=((0.4, -0.5, -0.8), (-0.4, -0.7, -0.4))))
    pt, r = [], []
    for i in range(27):
        a = i * 0.62; z = 0.20 + i * 0.026
        q = 0.135 if z > 0.45 else 0.12
        pt.append((math.cos(a) * q, math.sin(a) * q - 0.02 - 0.05 * max(0, z - 0.55), z)); r.append(0.022 if i > 3 else 0.008 + 0.004 * i)
    b.tubo(pt, r, (0.20, 0.30, 0.13), 8)
    b.ellisse(Vector(pt[-1]) + Vector((0, -0.02, 0.01)), (0.028, 0.040, 0.020), (0.24, 0.36, 0.15))

@figura("Serpente", 420, 0.012)
def _(b):
    pt, r = [], []
    for i in range(26):
        t = i / 25
        pt.append((0.14 * math.sin(t * 13), (t - 0.5) * 0.95, 0.03 + (0.20 * max(0, 1 - t * 5) ** 0.8))); r.append(0.030 * min(1, 0.5 + t * 6) * (1 - 0.80 * max(0, t - 0.5) * 2))
    b.tubo(pt, r, lambda i: (0.24, 0.32, 0.13) if i % 3 else (0.12, 0.14, 0.07), 8)
    b.ellisse((pt[0][0], pt[0][1] - 0.03, pt[0][2]), (0.032, 0.050, 0.022), (0.26, 0.34, 0.14))

def pieghe(rx, ry, n=9, amp=0.10, fase=0.0):
    return lambda a: (rx * (1 + amp * math.sin(n * a + fase)), ry * (1 + amp * math.sin(n * a + fase)))

@figura("Ipocrita", 800)
def _(b):     # cappa di piombo dorato, cappuccio basso sugli occhi
    oro = (0.72, 0.52, 0.20)
    b.tornio([((0, 0.02, 0.0), pieghe(0.24, 0.23, 9, 0.12)), ((0, 0.01, 0.12), pieghe(0.205, 0.20, 9, 0.11, 0.3)), ((0, 0.0, 0.40), pieghe(0.155, 0.14, 9, 0.08, 0.5)),
              ((0, -0.03, 0.62), pieghe(0.150, 0.12, 9, 0.05)), ((0, -0.06, 0.74), (0.13, 0.095)), ((0, -0.09, 0.80), (0.07, 0.065))], oro)
    b.ellisse((0, -0.12, 0.84), (0.078, 0.092, 0.088), oro); b.ellisse((0, -0.07, 0.90), (0.052, 0.072, 0.046), oro)
    b.ellisse((0, -0.175, 0.815), (0.045, 0.045, 0.055), SCURO)
    for s in (1, -1): b.tubo([(0.12 * s, -0.05, 0.68), (0.13 * s, -0.16, 0.52), (0.03 * s, -0.22, 0.50)], [0.05, 0.055, 0.045], oro)


# ---------- Dante, Virgilio, i grandi personaggi ----------

def tunica(b, colore, mantello=None, passo=0.05):
    b.tornio([((0.0, 0.0, 0.0), pieghe(0.155, 0.185, 8, 0.10)), ((0, -0.01, 0.10), pieghe(0.140, 0.165, 8, 0.10, 0.2)), ((0, -0.01, 0.34), pieghe(0.112, 0.118, 8, 0.07, 0.4)),
              ((0, 0, 0.54), pieghe(0.092, 0.080, 8, 0.03)), ((0, 0, 0.62), (0.090, 0.072)), ((0, 0.0, 0.74), (0.108, 0.076)), ((0, 0.0, 0.815), (0.098, 0.062)), ((0, 0.0, 0.85), (0.045, 0.042))], colore)
    b.ellisse((0.045, -0.09 - passo, 0.20), (0.05, 0.075, 0.20), colore)      # la gamba avanti sotto la stoffa
    b.arto((0.05, -0.16 - passo, 0.012), (0.05, -0.23 - passo, 0.010), 0.022, 0.016, (0.16, 0.10, 0.07), 8)
    b.arto((-0.05, 0.02, 0.012), (-0.05, -0.07, 0.010), 0.022, 0.016, (0.16, 0.10, 0.07), 8)
    if mantello:
        b.tornio([((0, 0.062, 0.02), pieghe(0.208, 0.182, 8, 0.10, 0)), ((0, 0.055, 0.12), pieghe(0.190, 0.165, 8, 0.10, 0.2)), ((0, 0.050, 0.34), pieghe(0.154, 0.124, 8, 0.07, 0.4)), ((0, 0.038, 0.62), pieghe(0.124, 0.086, 8, 0.03, 0.4)), ((0, 0.022, 0.80), (0.116, 0.070)), ((0, 0.01, 0.835), (0.062, 0.05))], mantello)

def testa_poeta(b, z=0.915, barba=False):
    pel = (0.80, 0.64, 0.52)
    b.arto((0, 0, 0.83), (0, -0.01, 0.88), 0.032, 0.029, pel)
    b.ellisse((0, -0.006, z + 0.01), (0.048, 0.058, 0.062), pel); b.ellisse((0, -0.026, z - 0.025), (0.031, 0.034, 0.032), pel)
    b.ellisse((0, -0.070, z - 0.004), (0.0085, 0.018, 0.019), pel)      # il naso di Dante
    for s in (1, -1): b.macchie.append((Vector((0.019 * s, -0.060, z + 0.012)), 0.010, SCURO))
    b.macchie.append((Vector((0, -0.060, z - 0.032)), 0.009, (0.45, 0.20, 0.16)))

@figura("Dante")
def _(b): b.intera = figure_scolpite.poeta      # la veste rossa, il mantello, la cuffia e il berretto, il libro

@figura("Savio", 1500, 0.009, liscia=3)
def _(b):     # gli spiriti magni del Limbo: «genti v'eran con occhi tardi e gravi, di grande autorità ne' lor sembianti»
    tunica(b, (0.70, 0.66, 0.58), (0.52, 0.44, 0.36)); testa_poeta(b)
    b.ellisse((0, 0.014, 0.938), (0.053, 0.058, 0.056), (0.74, 0.72, 0.68)); b.ellisse((0, -0.052, 0.862), (0.030, 0.026, 0.050), (0.74, 0.72, 0.68))
    b.tubo([(0.112, 0, 0.78), (0.150, -0.02, 0.63), (0.055, -0.13, 0.66)], [0.040, 0.046, 0.040], (0.70, 0.66, 0.58)); b.arto((0.05, -0.14, 0.665), (0.02, -0.165, 0.70), 0.016, 0.013, (0.80, 0.64, 0.52))
    b.tubo([(-0.112, 0, 0.78), (-0.145, -0.02, 0.62), (-0.06, -0.12, 0.56)], [0.040, 0.046, 0.042], (0.70, 0.66, 0.58))

@figura("Virgilio")
def _(b): b.intera = figure_scolpite.poeta      # la toga di traverso, la corona d'alloro, il braccio che indica la via

GIG = (0.55, 0.46, 0.38)
def pelle(b, y=-0.0, z=0.0, colore=(0.20, 0.15, 0.11)):
    """una pelle irsuta legata ai fianchi"""
    b.tornio([((0, y, 0.34 + z), pieghe(0.150, 0.125, 11, 0.16)), ((0, y, 0.42 + z), pieghe(0.158, 0.130, 11, 0.12, 0.6)), ((0, y, 0.50 + z), pieghe(0.150, 0.118, 9, 0.07, 1.2)), ((0, y, 0.575 + z), (0.128, 0.098))], colore)
    b.tornio([((0, y, 0.555 + z), (0.137, 0.106)), ((0, y, 0.585 + z), (0.134, 0.103))], (0.13, 0.09, 0.06))
def catena(b, centro, rx, ry, z0, giri, passo, r=0.012):
    pt = [(centro[0] + math.cos(a) * rx, centro[1] + math.sin(a) * ry, z0 + passo * a / (2 * math.pi)) for a in np.linspace(0, giri * 2 * math.pi, int(giri * 22))]
    b.tubo(pt, [r * (1.0 if i % 2 else 0.62) for i in range(len(pt))], (0.20, 0.19, 0.20), 6)

@figura("GiganteCatene", 8000, 0.0058, liscia=3, ao=0.25)
def _(b):     # Fialte: un braccio dietro e uno davanti, la catena che lo cinge cinque volte
    uomo(b, dict(pelvi=0.53, busto=6, testa=(16, 14), bS=((0.15, 0.35, -1), (-0.95, 0.55, 0.05)), bD=((0.35, -0.55, -0.8), (-0.7, -0.6, -0.1))), muscoli=1.34, pelle=GIG, dita=True, capelli=(0.13, 0.095, 0.075), fiero=dict(seme=5, voxel=0.0021, facce=6000, pelo=(0.17, 0.10, 0.06), eta=1.2))
    pelle(b)
    catena(b, (0, -0.02), 0.175, 0.145, 0.60, 3.5, 0.050, 0.013)

@figura("GiganteCorno", 8000, 0.0058, liscia=3, ao=0.25)
def _(b):     # Nembrotto, con il corno al collo
    r = uomo(b, dict(pelvi=0.53, busto=-4, testa=(-14, -10), bS=((0.45, 0.55, -0.4), (-0.35, 0.65, 0.95)), bD=((0.45, 0.1, -1), (0.15, 0.55, -0.9))), muscoli=1.36, pelle=GIG, dita=True, capelli=(0.13, 0.095, 0.075), fiero=dict(seme=9, voxel=0.0021, facce=6000, pelo=(0.30, 0.27, 0.24), lunghi=1.25, eta=1.4))
    pelle(b, colore=(0.24, 0.18, 0.12))
    p, d = r["mani"]["bS"]
    b.tubo([p + Vector((-0.07, -0.02, 0.05)), p + Vector((0.0, -0.05, 0.02)), p + Vector((0.09, -0.08, 0.05)), p + Vector((0.16, -0.09, 0.13))], [0.010, 0.020, 0.032, 0.046], (0.62, 0.54, 0.38))

@figura("GiganteChino", 16000, 0.0044, liscia=2, ao=0.25)
def _(b):     # Anteo si china per posare i due poeti sul ghiaccio
    uomo(b, dict(pelvi=0.52, inclina=(22, 0, 0), busto=34, testa=(-22, 8), bS=((0.25, 0.75, -0.7), (-0.25, 0.85, -0.5)), bD=((0.25, 0.75, -0.7), (-0.25, 0.85, -0.5))), muscoli=1.34, pelle=GIG, dita=True, capelli=(0.13, 0.095, 0.075), fiero=dict(seme=0, facce=14000, sguardo=(0, -1, -0.30)))
    pelle(b, y=0.02, z=-0.02)

@figura("Farinata", 4000, 0.0066, liscia=2, ao=0.25)
def _(b):     # «ed el s'ergea col petto e con la fronte / com'avesse l'inferno a gran dispitto»
    uomo(b, dict(pelvi=0.52, busto=-5, testa=(-7, -6), bS=((0.32, 0.42, -0.80), (-0.95, 0.42, 0.16)), bD=((0.32, 0.36, -0.86), (-0.95, 0.55, 0.02))), muscoli=1.16, dita=True,
         fiero=dict(seme=11, voxel=0.0021, facce=5000, capelli=64, barba=38, lunghi=0.55, eta=1.2, pelo=(0.36, 0.32, 0.28), iride=(0.45, 0.30, 0.14), sguardo=(0, -1, 0.05)))

@figura("Minosse", 4200, 0.0085, liscia=3, ao=0.25)
def _(b):     # giudice seduto, la coda avvolta al corpo tante volte quanti sono i cerchi
    pel = (0.58, 0.44, 0.40)
    r = uomo(b, dict(pelvi=0.36, inclina=(4, 0, 0), busto=10, testa=(12, 10), bS=((0.45, 0.55, -0.7), (-0.2, 0.9, 0.35)), bD=((0.55, 0.25, -0.9), (0.2, 0.9, -0.2)),
                     gS=((0.45, 0.95, 0.02), (0.05, 0.15, -1)), gD=((0.55, 0.9, -0.05), (0.05, -0.1, -1))), muscoli=1.30, pelle=pel, dita=True, corna=True, fiero=dict(seme=2, voxel=0.0019, facce=9000, pelo=(0.34, 0.31, 0.29), lunghi=1.35, eta=1.5, iride=(0.75, 0.30, 0.08)))
    pt, ra = [], []
    for i in range(64):
        a = 1.2 + i * 0.36; z = 0.34 + i * 0.0040
        pt.append((math.cos(a) * 0.170, math.sin(a) * 0.145 - 0.01, z)); ra.append(0.024 * (0.45 + 0.55 * (1 - i / 63)))
    b.tubo([(0.02, 0.42, 0.10), (0.10, 0.30, 0.20)] + pt, [0.012, 0.022] + ra, (0.42, 0.26, 0.22), 8)
    roccia = (0.26, 0.23, 0.22)
    b.ellisse((0, 0.10, 0.12), (0.30, 0.25, 0.22), roccia); b.ellisse((0.12, 0.20, 0.30), (0.17, 0.12, 0.26), roccia); b.ellisse((-0.14, 0.22, 0.26), (0.16, 0.11, 0.30), roccia)

@figura("Pluto", 2600, 0.0095, liscia=3)
def _(b):     # accovacciato, le mani alla bocca
    p = dict(POSE["Rannicchiato"], bS=((0.35, 0.85, 0.1), (-0.7, 0.2, 0.75)), bD=((0.35, 0.85, 0.1), (-0.7, 0.2, 0.75)), testa=(20, 0), busto=34)
    uomo(b, p, muscoli=1.32, pelle=(0.50, 0.38, 0.30), dita=True, corna=True, fiero=dict(seme=7, voxel=0.0021, facce=6000, pelo=(0.20, 0.13, 0.08), lunghi=0.5, eta=1.5, iride=(0.80, 0.42, 0.06)))

ROSSO_D = (0.36, 0.17, 0.13)
def ali(b, r, ap=0.52, alto=0.32):
    for s in (1, -1):
        o = r["C"]((0.05 * s, 0.06, 0.17))
        pol = o + Vector((ap * 0.45 * s, 0.12, alto))
        dit = [o + Vector((ap * s, 0.16, alto * 0.75)), o + Vector((ap * 0.98 * s, 0.17, -0.02)), o + Vector((ap * 0.68 * s, 0.14, -0.20)), o + Vector((ap * 0.32 * s, 0.10, -0.25))]
        b.arto(o, pol, 0.022, 0.017, ROSSO_D, 8)
        for p in dit: b.arto(pol, p, 0.014, 0.008, ROSSO_D, 8)
        cont = [o, pol] ; mem = (0.24, 0.10, 0.085)
        for i, p in enumerate(dit):
            cont.append(p)
            if i + 1 < len(dit): cont.append(p.lerp(dit[i + 1], 0.5).lerp(pol, 0.20))
        for i in range(1, len(cont) - 1): b.lastra([o, cont[i], cont[i + 1]], 0.020, mem, (0, 1, 0.15))

@figura("DiavoloFrusta", 2200, 0.0105, liscia=2)
def _(b):
    r = uomo(b, dict(POSE["Corre"], inclina=(8, 0, 0), bD=((0.5, -0.2, 0.9), (0.1, -0.5, 1)), testa=(0, 0)), muscoli=1.12, pelle=ROSSO_D, panno=(0.16, 0.09, 0.08), capelli=(0.14, 0.07, 0.06), corna=True)
    ali(b, r)
    p, d = r["mani"]["bD"]
    q = [p + Vector((0.02 * i * math.sin(i), 0.05 * i, 0.10 + 0.05 * math.sin(i * 0.9) - 0.006 * i * i)) for i in range(9)]
    b.tubo([p] + q, [0.014] * 10, (0.12, 0.08, 0.06), 6)
    b.tubo([r["P"]((0, 0.06, -0.02)), r["P"]((0.03, 0.18, -0.12)), r["P"]((0.0, 0.30, -0.06)), r["P"]((-0.04, 0.36, 0.06))], [0.022, 0.017, 0.013, 0.010], ROSSO_D, 8)

@figura("DiavoloUncino", 2200, 0.0105, liscia=2)
def _(b):
    r = uomo(b, dict(pelvi=0.55, inclina=(24, 0, 0), busto=8, testa=(-6, 0), bS=((0.3, 0.8, -0.35), (0, 0.8, -0.5)), bD=((0.35, 0.3, -0.8), (0.0, 0.9, -0.3)),
                     gS=((0.12, 0.35, -1), (0, -0.7, -0.8)), gD=((0.10, -0.2, -1), (0, -0.8, -0.7)), piedi=(0, 0.3, -1)), muscoli=1.12, pelle=ROSSO_D, panno=(0.16, 0.09, 0.08), capelli=(0.14, 0.07, 0.06), corna=True)
    ali(b, r, 0.60, 0.36)
    a, c = r["mani"]["bD"][0], r["mani"]["bS"][0]; d = (c - a).normalized()
    b.arto(a - d * 0.22, c + d * 0.42, 0.013, 0.012, (0.16, 0.11, 0.08), 6)
    e = c + d * 0.42
    b.tubo([e, e + d * 0.06 + Vector((0, 0, 0.05)), e + Vector((0, 0.01, 0.10))], [0.013, 0.012, 0.008], (0.30, 0.29, 0.30), 6)
    b.tubo([r["P"]((0, 0.06, -0.02)), r["P"]((0.03, 0.18, -0.12)), r["P"]((0.0, 0.32, -0.10))], [0.022, 0.016, 0.010], ROSSO_D, 8)

@figura("Arpia", 1300, 0.010, liscia=2)
def _(b):     # volto di donna, corpo e ali d'uccello, artigli
    piume, scure = (0.33, 0.27, 0.23), (0.20, 0.15, 0.13)
    b.ellisse((0, 0.03, 0.34), (0.080, 0.095, 0.150), piume, Matrix.Rotation(-0.35, 4, 'X'))
    b.ellisse((0, 0.09, 0.25), (0.070, 0.110, 0.080), piume, Matrix.Rotation(0.3, 4, 'X'))
    for x in (-0.05, 0, 0.05): b.lastra([(x - 0.03, 0.14, 0.24), (x + 0.03, 0.14, 0.24), (x * 1.7 + 0.03, 0.40, 0.12), (x * 1.7 - 0.03, 0.40, 0.12)], 0.020, scure, (0, 0.4, 1))
    for s in (1, -1):
        o = Vector((0.06 * s, 0.05, 0.44)); g = Vector((0.24 * s, 0.10, 0.60)); 
        b.arto(o, g, 0.030, 0.022, piume, 8)
        for i in range(6):        # penne remiganti, aperte a ventaglio
            t = i / 5; d = Vector(((0.30 - 0.24 * t) * s, 0.10 + 0.04 * t, 0.06 - 0.40 * t)); q = g.lerp(o, t * 0.75)
            n = Vector((0, 1, 0.1)); w = d.cross(n).normalized() * 0.042
            b.lastra([q - w, q + w, q + d + w * 0.5, q + d - w * 0.5], 0.020, scure if i % 2 else piume, n)
        b.tubo([(0.05 * s, 0.05, 0.20), (0.055 * s, 0.0, 0.10), (0.05 * s, 0.02, 0.012)], [0.034, 0.015, 0.012], (0.50, 0.40, 0.22), 8)
        for a in (-1, 0, 1): b.arto((0.05 * s, 0.02, 0.012), (0.05 * s + a * 0.035, -0.055, 0.008), 0.012, 0.009, (0.50, 0.40, 0.22), 6)
    b.arto((0, -0.01, 0.46), (0, -0.03, 0.54), 0.036, 0.028, PELLE)
    b.ellisse((0, -0.045, 0.600), (0.047, 0.055, 0.060), PELLE); b.ellisse((0, -0.065, 0.566), (0.031, 0.034, 0.033), PELLE)
    b.ellisse((0, -0.020, 0.622), (0.056, 0.058, 0.056), CAPELLI)
    b.tubo([(0, 0.02, 0.62), (0.03, 0.06, 0.54), (0.05, 0.09, 0.44), (0.03, 0.12, 0.36)], [0.046, 0.042, 0.032, 0.014], CAPELLI)
    for s in (1, -1): b.macchie.append((Vector((0.018 * s, -0.095, 0.602)), 0.012, SCURO))
    b.macchie.append((Vector((0, -0.095, 0.563)), 0.010, SCURO))

@figura("Centauro", 2400, 0.012, liscia=3)
def _(b):     # con l'arco teso verso il fiume di sangue
    man = (0.34, 0.22, 0.15)
    b.ellisse((0, 0.30, 0.62), (0.15, 0.34, 0.16), man); b.ellisse((0, 0.05, 0.64), (0.14, 0.16, 0.17), man); b.ellisse((0, 0.56, 0.64), (0.145, 0.16, 0.165), man)
    for x, y, pi in ((0.08, 0.02, -0.12), (-0.08, 0.05, 0.03), (0.08, 0.58, 0.04), (-0.08, 0.62, -0.06)):
        b.tubo([(x, y, 0.56), (x, y + pi * 0.5, 0.30), (x, y + pi + 0.02, 0.05), (x, y + pi - 0.02, 0.02)], [0.062, 0.034, 0.024, 0.032], man, 8)
    b.tubo([(0, 0.70, 0.70), (0, 0.80, 0.62), (0.02, 0.84, 0.42), (0.03, 0.82, 0.28)], [0.030, 0.042, 0.040, 0.014], SCURO, 8)
    r = uomo(b, dict(pelvi=0.74, busto=4, testa=(0, -60), bS=((0.9, 0.05, 0.05), (0.9, 0.1, 0.05)), bD=((0.8, -0.1, 0.05), (-0.9, 0.35, 0.05)), senza_gambe=True), k=1.0, muscoli=1.15, barba=True, perizoma=False, chioma=0.14)
    p = r["mani"]["bS"][0]
    b.tubo([p + Vector((-0.10 * abs(math.sin(a)) ** 2 + 0.03, 0.0, 0.30 * math.sin(a))) for a in np.linspace(-1.5, 1.5, 9)], [0.009] + [0.014] * 7 + [0.009], (0.42, 0.28, 0.14), 6)
    b.arto(p + Vector((-0.26, 0, 0)), p + Vector((0.09, 0, 0)), 0.009, 0.009, (0.60, 0.50, 0.32), 6)

@figura("Gerione", 5200, 0.016, liscia=3, ao=0.4)
def _(b):     # faccia d'uom giusto, fusto di serpente, branche pelose, coda di scorpione
    man, ser = (0.44, 0.30, 0.16), (0.26, 0.42, 0.28)
    asse = [Vector((0.0, -0.95, 0.62)), Vector((0, -0.72, 0.52)), Vector((0, -0.42, 0.42)), Vector((0.02, -0.08, 0.38)), Vector((0.10, 0.26, 0.36)), Vector((0.24, 0.56, 0.34)), Vector((0.26, 0.90, 0.34)),
            Vector((0.10, 1.20, 0.36)), Vector((-0.12, 1.46, 0.42)), Vector((-0.20, 1.72, 0.54)), Vector((-0.10, 1.92, 0.70)), Vector((0.06, 2.00, 0.88))]
    b.tubo(asse, [0.075, 0.13, 0.19, 0.20, 0.185, 0.165, 0.14, 0.115, 0.09, 0.07, 0.055, 0.045], ser, 14)
    cap = Vector((0, -1.04, 0.70)); pel = (0.78, 0.62, 0.50)
    b.ellisse(cap, (0.085, 0.10, 0.11), pel); b.ellisse(cap + Vector((0, -0.035, -0.06)), (0.060, 0.062, 0.060), pel); b.ellisse(cap + Vector((0, -0.108, -0.012)), (0.016, 0.026, 0.032), pel)
    b.ellisse(cap + Vector((0, 0.035, 0.03)), (0.098, 0.10, 0.105), (0.52, 0.46, 0.40)); b.tubo([cap + Vector((0, 0.06, 0.02)), cap + Vector((0, 0.16, -0.06)), cap + Vector((0, 0.30, -0.10))], [0.085, 0.080, 0.04], (0.52, 0.46, 0.40))
    b.ellisse(cap + Vector((0, -0.055, -0.125)), (0.050, 0.045, 0.075), (0.52, 0.46, 0.40))
    for s in (1, -1): b.macchie.append((cap + Vector((0.034 * s, -0.095, 0.012)), 0.017, SCURO))
    for s in (1, -1):    # le due branche pelose insin l'ascelle, e le zampe dietro
        b.tubo([(0.13 * s, -0.48, 0.40), (0.33 * s, -0.55, 0.28), (0.36 * s, -0.82, 0.14), (0.35 * s, -0.95, 0.12)], [0.105, 0.080, 0.058, 0.066], man, 10)
        for g in (-1, 0, 1): b.tubo([(0.35 * s + g * 0.035, -0.98, 0.115), (0.35 * s + g * 0.045, -1.06, 0.085)], [0.026, 0.009], SCURO, 6)
        b.tubo([(0.12 * s + 0.02, 0.02, 0.32), (0.32 * s, 0.10, 0.20), (0.36 * s, -0.08, 0.06)], [0.095, 0.070, 0.05], man, 10)
    fi = asse[-1]
    for s in (1, -1): b.tubo([fi, fi + Vector((0.09 * s, -0.02, 0.10)), fi + Vector((0.07 * s, -0.14, 0.17))], [0.045, 0.030, 0.010], (0.20, 0.14, 0.10), 8)

def disegno_gerione(p, c):      # «dipinti avea di nodi e di rotelle»
    if p.y < -0.60 or p.y > 1.75: return c
    if c[0] > c[1] * 1.15: return c
    u, v = p.y * 7.2, math.atan2(p.z - 0.38, p.x - (0.12 if p.y > 0.2 else 0)) * 2.6
    d = math.hypot((u % 1) - 0.5, (v % 1) - 0.5)
    if d < 0.16: return (0.72, 0.56, 0.20)
    if d < 0.30: return (0.50, 0.14, 0.12)
    if d < 0.38: return (0.80, 0.72, 0.50)
    return c
FIGURE["Gerione"][3]["disegno"] = disegno_gerione

def taglia(b, z):
    """toglie i volumi del tutto sotto z e schiaccia il resto: le figure conficcate non hanno bisogno di ciò che non si vede"""
    b.v = [(p[0], p[1], max(p[2], z)) for p in b.v]


# ---------- la barca di Flegiàs e gli alberi ----------

def ramo(b, rnd, p, d, r, l, livello, colore, foglie, storto=0.30):
    punti, raggi = [p], [r]
    n = 5 if storto > 0.3 else 4
    for i in range(n):
        d = (d + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.55, 0.75))) * storto).normalized()
        p = p + d * l / n; punti.append(p); raggi.append(r * (1 - 0.55 * (i + 1) / n))
    b.tubo(punti, [max(x, 0.0135) for x in raggi], colore, 7)
    if livello == 0:
        foglie.append((p, d)); return
    for i in range(rnd.choice((2, 3)) if livello > 1 else 2):
        a = rnd.uniform(0, 6.283); fuori = Vector((math.cos(a), math.sin(a), rnd.uniform(0.05, 0.8)))
        k = rnd.randint(2, n)
        ramo(b, rnd, punti[k], (d * 0.45 + fuori).normalized(), raggi[k] * 0.75, l * rnd.uniform(0.55, 0.78), livello - 1, colore, foglie, storto)

def albero(nome, seme, chioma, facce, livelli=2, tronco=(0.25, 0.19, 0.15), foglia=(0.17, 0.23, 0.13), foglie=0, voxel=0.015, misura=(0.020, 0.036), radici=5, storto=0.30):
    @figura(nome, facce, voxel, liscia=1, ao=0.35, fondo=0.35)
    def f(b):
        rnd = random.Random(seme); fo = []
        ramo(b, rnd, Vector((0, 0, -0.03)), Vector((rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), 1)).normalized(), 0.058, 0.52, livelli, tronco, fo, storto)
        for i in range(radici):
            a = i * 6.283 / radici + rnd.random() * 0.8; k = rnd.uniform(0.10, 0.19); b.tubo([(0, 0, 0.07), (math.cos(a) * k * 0.5, math.sin(a) * k * 0.5, 0.012), (math.cos(a + 0.35) * k, math.sin(a + 0.35) * k, -0.025)], [0.044, 0.026, 0.014], tronco, 7)
        if foglie:
            for p, d in fo:
                g = rnd.uniform(0.7, 1.25); r = rnd.uniform(0.15, 0.22)
                for i in range(foglie):
                    u = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 0.75))).normalized()
                    q = p + u * r * rnd.uniform(0.55, 1.05); q.z = p.z + (q.z - p.z) * 0.75
                    b.foglie.append((q, u, rnd.uniform(*misura), rnd.uniform(0, 6.283), tuple(x * g * (0.62 + 0.45 * max(0, u.z) + rnd.uniform(-0.08, 0.08)) for x in foglia)))

for nome, seme in (("AlberoA", 11), ("AlberoB", 23), ("AlberoC", 37)):      # da vicino foglie piccole e fitte, da lontano poche e grandi
    albero(nome, seme, True, 620, foglie=120, voxel=0.0125, radici=7, storto=0.42); albero(nome + "_L", seme, True, 90, foglie=17, misura=(0.055, 0.085), radici=4, storto=0.42)
    albero(nome + "_M", seme, True, 40, foglie=5, misura=(0.105, 0.150), radici=0, storto=0.42)
for nome, seme in (("SeccoA", 7), ("SeccoB", 58)):      # alberi morti, contorti
    albero(nome, seme, False, 900, livelli=3, voxel=0.0115, radici=8, storto=0.55, tronco=(0.23, 0.19, 0.16))
PR = dict(voxel=0.0125, livelli=3)
albero("PrunoA", 5, False, 1000, tronco=(0.36, 0.29, 0.25), **PR); albero("PrunoB", 19, False, 1000, tronco=(0.33, 0.27, 0.23), **PR); albero("PrunoC", 42, False, 1000, tronco=(0.35, 0.27, 0.22), **PR)

@figura("Barca", 1500, 0.013, liscia=1, ao=0.35)
def _(b):     # Flegiàs in piedi a poppa col remo
    legno = (0.27, 0.19, 0.13)
    n = 12
    for i in range(n):
        t0, t1 = i / n * 2 - 1, (i + 1) / n * 2 - 1
        for h, k in ((0.03, 0.55), (0.10, 0.85), (0.17, 1.0)):
            for s in (1, -1):
                w0, w1 = 0.21 * k * (1 - abs(t0) ** 2.4), 0.21 * k * (1 - abs(t1) ** 2.4)
                z0, z1 = h + 0.16 * abs(t0) ** 3, h + 0.16 * abs(t1) ** 3
                b.arto((w0 * s, t0 * 0.75, z0), (w1 * s, t1 * 0.75, z1), 0.036, 0.036, legno, 6)
        b.ellisse((0, (t0 + t1) / 2 * 0.72, 0.045), (0.13 * (1 - abs((t0 + t1) / 2) ** 2.4) + 0.01, 0.09, 0.025), (0.20, 0.14, 0.10))
    r = uomo(b, dict(pelvi=0.52, inclina=(10, 0, 0), busto=12, testa=(4, 0), bS=((0.2, 0.7, -0.6), (-0.4, 0.8, -0.1)), bD=((0.35, 0.5, -0.4), (-0.2, 0.7, 0.4))), base=(0, 0.42, 0.10), muscoli=1.1, barba=True)
    a, c = r["mani"]["bD"][0], r["mani"]["bS"][0]; d = (c - a).normalized()
    b.arto(a - d * 0.15, c + Vector((0.28, -0.05, -0.42)), 0.014, 0.013, (0.32, 0.24, 0.16), 6)
    b.ellisse(c + Vector((0.31, -0.05, -0.47)), (0.045, 0.02, 0.09), (0.32, 0.24, 0.16))


# ---------- la rupe della porta: un masso spaccato, attraversato da una galleria ----------

GALLERIA = (0.115, 0.165)      # mezza larghezza e altezza delle spalle dell'arco (la rupe è alta circa 1)

def scolpisci_rupe(ob, mod):
    from mathutils import noise
    me = ob.data; me.update(); nn = [v.normal.copy() for v in me.vertices]
    for v, n in zip(me.vertices, nn):
        p = v.co; q = p * 2.3 + Vector((3.1, 7.7, 1.3))
        d = 0.115 * (noise.ridged_multi_fractal(q, 0.9, 2.1, 5, 1.0, 2.0) - 0.9) + 0.030 * noise.noise(Vector((p.x * 1.5, p.y * 1.5, p.z * 15))) + 0.018 * noise.noise(p * 17)
        v.co = p + n * d
        if v.co.z < -0.06: v.co.z = -0.06
    larg, spalla = GALLERIA; prof = [(-larg, -0.2), (larg, -0.2), (larg, spalla)] + [(math.cos(a) * larg, spalla + math.sin(a) * larg * 0.95) for a in np.linspace(0.25, math.pi - 0.25, 9)] + [(-larg, spalla)]
    def scavo(contorno, y0, y1):
        bm = bmesh.new(); a = [bm.verts.new((x, y0, z)) for x, z in contorno]; c = [bm.verts.new((x, y1, z)) for x, z in contorno]; k = len(contorno)
        bm.faces.new(a); bm.faces.new(c[::-1])
        for i in range(k): bm.faces.new((a[i], c[i], c[(i + 1) % k], a[(i + 1) % k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m = bpy.data.meshes.new("scavo"); bm.to_mesh(m); bm.free(); o = bpy.data.objects.new("scavo", m); bpy.context.collection.objects.link(o)
        mod('BOOLEAN', operation='DIFFERENCE', object=o, solver='MANIFOLD')      # EXACT qui restituisce una mesh vuota
        bpy.data.objects.remove(o, do_unlink=True)
    scavo(prof, -2, 2); scavo([(-0.225, -0.2), (0.225, -0.2), (0.225, 0.40), (-0.225, 0.40)], -2, -0.17)      # la galleria e la nicchia della facciata

@figura("Rupe", 8000, 0.017, liscia=1, ao=0.20, variazione=0.05, scolpisci=scolpisci_rupe)
def _(b):
    c = (0.62, 0.58, 0.54)
    for p, r in (((0, 0.0, 0.28), (0.44, 0.30, 0.42)), ((-0.10, 0.05, 0.55), (0.23, 0.20, 0.42)), ((0.20, 0.02, 0.48), (0.24, 0.20, 0.34)), ((-0.46, 0.02, 0.14), (0.34, 0.28, 0.40)), ((0.50, 0.03, 0.10), (0.36, 0.28, 0.34)),
                 ((-0.84, 0.05, 0.0), (0.26, 0.24, 0.26)), ((0.90, 0.02, 0.0), (0.28, 0.24, 0.22)), ((-0.36, 0.08, 0.38), (0.15, 0.14, 0.34)), ((0.44, 0.06, 0.34), (0.15, 0.13, 0.28)), ((-0.66, 0.10, 0.22), (0.12, 0.11, 0.24))):
        b.ellisse(p, r, c, fasce=14, spicchi=22)


# ---------- esecuzione ----------

LEGGERE = {"Cammina", "Corre", "Spinge", "Prostrato", "Rannicchiato", "Invoca", "Dispera", "Supino", "Siede", "VolaA", "VolaB", "Testa", "TestaSu", "Gambe", "Indovino", "Ladro", "Ipocrita", "PrunoA", "PrunoB", "PrunoC", "SeccoA", "SeccoB", "Savio"}

def sfoltita(ob, nome, facce):
    o = bpy.data.objects.new(nome, ob.data.copy()); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    md = o.modifiers.new("m", 'DECIMATE'); md.ratio = min(1.0, facce / len(o.data.polygons)); md.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier=md.name)
    o.select_set(False); return o

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
fatti, inizio = [], time.time()
for nome, (fn, facce, voxel, kw) in FIGURE.items():
    if SOLO and nome not in SOLO: continue
    t = time.time(); b = Corpo(); fn(b)
    ob = b.intera(nome) if b.intera else fondi(nome, b, facce, voxel, **kw); fatti.append(ob)
    if nome in LEGGERE:      # la stessa posa con un terzo delle facce, per la folla lontana dal percorso
        c = Corpo(); fn(c); fatti.append(fondi(nome + "_L", c, max(110, int(facce * 0.34)), voxel, **kw))
    if nome != "Rupe" and not nome.startswith("Albero"):      # da lontano bastano poche facce: «_L» a media distanza, «_M» quando la figura è alta pochi punti
        tri = len(ob.data.polygons)
        if nome not in LEGGERE: fatti.append(sfoltita(ob, nome + "_L", max(110, min(2600, int(tri * 0.34)))))
        fatti.append(sfoltita(ob, nome + "_M", 48 if tri < 300 else max(70, min(420, int(tri * 0.08)))))
    d = ob.dimensions
    print(f"[figure] {nome}: {len(ob.data.vertices)} vertici, {len(ob.data.polygons)} facce, {d.x:.2f}x{d.y:.2f}x{d.z:.2f}, {time.time() - t:.1f}s", flush=True)

mat = bpy.data.materials.new("Anima")
for o in fatti: o.data.materials.append(mat); o.select_set(True)
bpy.ops.export_scene.fbx(filepath=USCITA, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                         object_types={'MESH'}, use_mesh_modifiers=False, mesh_smooth_type='OFF', colors_type='SRGB', add_leaf_bones=False, bake_anim=False)
print(f"[figure] scritte {len(fatti)} figure in {USCITA} ({time.time() - inizio:.0f}s)", flush=True)

if ANTEPRIMA:
    col = 8; righe = math.ceil(len(fatti) / col)
    for i, o in enumerate(fatti):
        s = 1.0 / max(o.dimensions.x, o.dimensions.z, o.dimensions.y * 0.8, 0.3)
        o.scale = (s, s, s); o.rotation_euler = (0, 0, math.radians(32))
        cz = (max(v.co.z for v in o.data.vertices) + min(v.co.z for v in o.data.vertices)) / 2
        o.location = ((i % col) * 1.3, 0, -(i // col) * 1.35 - cz * s)
    nt = mat; nt.use_nodes = True
    n = nt.node_tree.nodes; a = n.new("ShaderNodeVertexColor"); a.layer_name = "Col"
    nt.node_tree.links.new(a.outputs["Color"], next(x for x in n if x.type == 'BSDF_PRINCIPLED').inputs["Base Color"])
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); bpy.context.collection.objects.link(cam)
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(col * 1.3, righe * 1.35 * 1.0) + 0.3
    cam.location = ((col - 1) * 0.65, -20, -(righe - 1) * 0.675 + 0.0); cam.rotation_euler = (math.radians(90), 0, 0)
    sc = bpy.context.scene; sc.camera = cam
    for e, ro in ((3.2, (50, 0, 35)), (1.2, (70, 0, -70))):
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", 'SUN')); l.data.energy = e; l.rotation_euler = [math.radians(x) for x in ro]; bpy.context.collection.objects.link(l)
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'VERTEX'; sc.display.shading.show_cavity = True
    sc.render.resolution_x = 1600; sc.render.resolution_y = int(1600 * min(1.0, (righe * 1.35 + 0.2) / (col * 1.3 + 0.2)) * 1.0) or 900
    sc.render.filepath = ANTEPRIMA; bpy.ops.render.render(write_still=True)
    print("[figure] anteprima", ANTEPRIMA, flush=True)
