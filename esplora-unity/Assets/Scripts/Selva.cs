using System.Collections.Generic;
using UnityEngine;

// Il verde del Purgatorio: la «divina foresta spessa e viva» in cima (querce e pini a ombrello, come la pineta di Classe di Purg. XXVIII),
// boschetti, cipressi e macchia nell'Antipurgatorio, qualche arbusto sulle cornici franate. Tutto fatto dal codice e unito a spicchi:
// una mesh piena (tronchi e chiome) sempre accesa, una di carte di foglie accesa solo da vicino.
// COLOR = tinta e ombra (alfa); TEXCOORD0 = u, v, quanto si muove, tipo (0 tronco, 1 chioma, 2 foglie); TEXCOORD1 = orizzonte verso l'asse
public static class Selva
{
    public enum Specie { Quercia, Pino, Cipresso, Cespuglio }
    class Pezzo
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Color32> c = new List<Color32>(); public readonly List<Vector4> u = new List<Vector4>();
        public readonly List<float> o = new List<float>(); public readonly List<int> t = new List<int>();
        public void Metti(Vector3 p, Vector3 nn, Color k, float ao, float a, float b, float vento, float tipo, float oriz)
        { v.Add(p); n.Add(nn); k.a = Mathf.Clamp01(ao); c.Add(k); u.Add(new Vector4(a, b, vento, tipo)); o.Add(oriz); }
        public Mesh Fai(string nome)
        {
            var m = new Mesh { name = nome }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var q = new List<Vector2>(o.Count); foreach (var x in o) q.Add(new Vector2(x, 0f));
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, u); m.SetUVs(1, q); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
    }
    struct Vicina { public MeshRenderer r; public Bounds b;  public float d; }
    static readonly List<Vicina> carte = new List<Vicina>();
    public static float vista = 150f;       // oltre questa distanza bastano le chiome piene
    static System.Random caso; static float Q { get { return (float)caso.NextDouble(); } }
    static float Fra(float a, float b) { return a + (b - a) * Q; }

    static Vector3[] sferaV; static int[] sferaT;
    static void Sfera()
    {
        if (sferaV != null) return;
        float f = 1.618034f; var v = new List<Vector3>(); foreach (var p in new[] { new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0), new Vector3(0, -1, f), new Vector3(0, 1, f), new Vector3(0, -1, -f), new Vector3(0, 1, -f), new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1) }) v.Add(p.normalized);
        int[] t = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        var meta = new Dictionary<int, int>(); var q = new List<int>();
        System.Func<int, int, int> M = (a, b) => { int k = Mathf.Min(a, b) * 100 + Mathf.Max(a, b), i; if (!meta.TryGetValue(k, out i)) { i = v.Count; v.Add(((v[a] + v[b]) * 0.5f).normalized); meta[k] = i; } return i; };
        for (int i = 0; i < t.Length; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = M(a, b), y = M(b, c), z = M(c, a); q.AddRange(new[] { a, x, z, b, y, x, c, z, y, x, y, z }); }
        sferaV = v.ToArray(); sferaT = q.ToArray();
    }

    // una massa di foglie: sfera deformata; le normali guardano fuori dal centro dell'albero, così le masse si fondono in una chioma sola
    static void Massa(Pezzo p, Vector3 c, Vector3 raggi, Vector3 centro, Color k, float seme, float vento, float oriz, float punta, float base0, float alt)
    {
        int b = p.v.Count;
        foreach (var s in sferaV)
        {
            float g = 1f + 0.30f * Rumore.N(s.x * 1.5f + seme, s.y * 1.5f, s.z * 1.5f + seme * 0.7f) + 0.20f * Rumore.N(s.x * 3.4f, s.y * 3.4f + seme, s.z * 3.4f);
            float st = punta > 0f ? 1f - punta * Mathf.Clamp01(s.y * 0.5f + 0.5f) : 1f; var d = new Vector3(s.x * raggi.x * st, s.y * raggi.y * (s.y < 0f && punta <= 0f ? 0.62f : 1f), s.z * raggi.z * st) * g; var w = c + d;
            var n = (new Vector3(s.x / raggi.x, s.y / raggi.y, s.z / raggi.z).normalized * 0.65f + (w - centro).normalized * 0.45f).normalized;
            float h = Mathf.Clamp01((w.y - base0) / alt);
            p.Metti(w, n, k * (0.86f + 0.20f * h), 0.30f + 0.52f * h + 0.22f * s.y, 0f, 0f, vento * (0.4f + 0.6f * h), 1f, oriz);
        }
        foreach (var i in sferaT) p.t.Add(b + i);
    }
    static void Tronco(Pezzo p, Vector3 a, Vector3 b, float ra, float rb, Color k, float oriz, float vento)
    {
        const int L = 6; int s = p.v.Count; var m = Vector3.Lerp(a, b, 0.5f) + new Vector3(Fra(-.12f, .12f), 0f, Fra(-.12f, .12f)) * (b - a).magnitude * 0.5f;
        for (int j = 0; j < 3; j++) for (int i = 0; i < L; i++)
        {
            float g = i * Mathf.PI * 2f / L; var d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)); var c = j == 0 ? a : j == 1 ? m : b; float r = j == 0 ? ra * 1.35f : j == 1 ? Mathf.Lerp(ra, rb, 0.5f) : rb;
            p.Metti(c + d * r, d, k, j == 0 ? 0.55f : j == 1 ? 0.75f : 0.40f, i / (float)L, j * 0.5f, j * 0.5f * vento * 0.4f, 0f, oriz);
        }
        for (int j = 0; j < 2; j++) for (int i = 0; i < L; i++) { int x = s + j * L + i, y = s + j * L + (i + 1) % L; p.t.AddRange(new[] { x, x + L, y, y, x + L, y + L }); }
    }
    static void Carte(Pezzo p, Vector3 c, Vector3 raggi, Vector3 centro, Color k, int quante, float lato, float vento, float oriz, float base0, float alt, float punta)
    {
        for (int i = 0; i < quante; i++)
        {
            float y = Fra(-0.55f, 1f), g = Q * Mathf.PI * 2f, s = Mathf.Sqrt(1f - y * y), st = punta > 0f ? 1f - punta * (y * 0.5f + 0.5f) : 1f; var d = new Vector3(Mathf.Cos(g) * s, y, Mathf.Sin(g) * s);
            var w = c + new Vector3(d.x * raggi.x * st, d.y * raggi.y * (y < 0f && punta <= 0f ? 0.62f : 1f), d.z * raggi.z * st) * Fra(1.0f, 1.22f); var n = ((w - centro).normalized + d * 0.5f).normalized;
            // la carta sta quasi di piatto sulla chioma, inclinata a caso, e ne rompe il contorno
            var f = (d + new Vector3(Fra(-1f, 1f), Fra(-1f, 1f), Fra(-1f, 1f)) * 0.75f).normalized; var x = Vector3.Cross(f, Vector3.up).normalized; if (x.sqrMagnitude < 0.1f) x = Vector3.right; var z = Vector3.Cross(x, f); float gi = Fra(-0.8f, 0.8f), cs = Mathf.Cos(gi), sn = Mathf.Sin(gi), l = lato * Fra(0.75f, 1.25f);
            var X = (x * cs + z * sn) * l * 0.5f; var Z = (z * cs - x * sn) * l * 0.5f; float h = Mathf.Clamp01((w.y - base0) / alt), ao = 0.45f + 0.50f * h + 0.15f * y; int b = p.v.Count; var kk = k * Fra(0.88f, 1.22f);
            for (int q = 0; q < 4; q++) { float a = q == 0 || q == 3 ? -1f : 1f, e = q < 2 ? -1f : 1f; p.Metti(w + X * a + Z * e, n, kk, ao, a * 0.5f + 0.5f, e * 0.5f + 0.5f, vento * (0.6f + 0.6f * h) * (e > 0f ? 1.4f : 0.9f), 2f, oriz); }
            p.t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
    }
    static readonly Color LEGNO = new Color(.27f, .245f, .21f), PINO = new Color(.34f, .275f, .23f);
    static void Albero(Pezzo pieno, Pezzo foglie, Vector3 p, Specie s, float h, Color verde, float oriz, int carteN)
    {
        float seme = Q * 90f; var k = verde * Fra(0.85f, 1.15f); k.r *= Fra(0.90f, 1.12f); p.y -= 0.25f;
        if (s == Specie.Quercia)
        {
            var c = p + new Vector3(0f, h * 0.62f, 0f); float g0 = Q * 6.28f, gr = Fra(0.75f, 1.2f); var fo = p + new Vector3(Fra(-.05f, .05f) * h, h * Fra(0.30f, 0.40f), Fra(-.05f, .05f) * h); var legno = LEGNO * Fra(0.8f, 1.25f); Tronco(pieno, p, fo, h * 0.029f * gr, h * 0.019f * gr, legno, oriz, 0.2f);
            for (int i = 0; i < (carteN < 20 ? 2 : 3); i++)
            {
                float g = g0 + i * 2.09f; var q = i == 0 ? c + Vector3.up * h * 0.13f : c + new Vector3(Mathf.Cos(g) * h * 0.17f, Fra(-.06f, .04f) * h, Mathf.Sin(g) * h * 0.17f); var r = Vector3.one * h * (i == 0 ? 0.27f : Fra(0.21f, 0.25f)); r.y *= 0.85f; Tronco(pieno, fo - Vector3.up * h * 0.02f, Vector3.Lerp(fo, q, 0.85f), h * 0.014f * gr, h * 0.007f * gr, legno, oriz, 0.5f);
                Massa(pieno, q, r, c, k * Fra(0.92f, 1.08f), seme + i * 7f, 1f, oriz, 0f, p.y + h * 0.35f, h * 0.65f); if (carteN > 0) Carte(foglie, q, r, c, k, carteN / 3, h * 0.19f, 1f, oriz, p.y + h * 0.35f, h * 0.65f, 0f);
            }
        }
        else if (s == Specie.Pino)
        {
            var c = p + new Vector3(Fra(-.10f, .10f) * h, h * 0.84f, Fra(-.10f, .10f) * h); Tronco(pieno, p, c, h * 0.022f * Fra(0.8f, 1.25f), h * 0.013f, PINO * Fra(0.8f, 1.2f), oriz, 0.6f); float g0 = Q * 6.28f;
            for (int i = 0; i < 3; i++)
            {
                float g = g0 + i * 2.09f; var q = c + new Vector3(Mathf.Cos(g) * h * 0.15f, (i == 0 ? 0.05f : 0f) * h, Mathf.Sin(g) * h * 0.15f); var r = new Vector3(0.25f, 0.105f, 0.25f) * h * Fra(0.88f, 1.10f);
                Massa(pieno, q, r, c - Vector3.up * h * 0.25f, k, seme + i * 5f, 0.8f, oriz, 0f, p.y + h * 0.74f, h * 0.24f); if (carteN > 0) Carte(foglie, q, r, c - Vector3.up * h * 0.2f, k, carteN / 3, h * 0.13f, 0.8f, oriz, p.y + h * 0.74f, h * 0.24f, 0f);
            }
        }
        else if (s == Specie.Cipresso)
        {
            var c = p + new Vector3(0f, h * 0.53f, 0f); var r = new Vector3(0.115f, 0.48f, 0.115f) * h; Tronco(pieno, p, p + Vector3.up * h * 0.2f, h * 0.03f, h * 0.025f, LEGNO, oriz, 0f);
            Massa(pieno, c, r, c, k, seme, 0.6f, oriz, 0.72f, p.y, h); if (carteN > 0) Carte(foglie, c, r, c, k, carteN / 2, h * 0.10f, 0.6f, oriz, p.y, h, 0.72f);
        }
        else { var c = p + new Vector3(0f, h * 0.38f, 0f); var r = new Vector3(Fra(0.55f, 0.8f), 0.55f, Fra(0.55f, 0.8f)) * h; Massa(pieno, c, r, c - Vector3.up * h * 0.3f, k, seme, 0.4f, oriz, 0f, p.y, h); if (carteN > 0) Carte(foglie, c, r, c, k, carteN / 4, h * 0.55f, 0.5f, oriz, p.y, h, 0f); }
    }

    static float Pendenza(float x, float z) { const float D = 1.3f; float a = Montagna.Quota(x + D, z) - Montagna.Quota(x - D, z), b = Montagna.Quota(x, z + D) - Montagna.Quota(x, z - D); return Mathf.Sqrt(a * a + b * b) / (2f * D); }
    static float Orizzonte(Vector3 p) { float r = new Vector2(p.x, p.z).magnitude, m = 0f; foreach (var d in new[] { 4f, 10f, 22f }) if (r > d) { float k = 1f - d / r; m = Mathf.Max(m, (Montagna.Quota(p.x * k, p.z * k) - p.y - 1f) / d); } return m; }

    // cammino: i punti di Montagna.Sentiero, da lasciare liberi
    public static IEnumerator<string> Costruisci(Transform padre, Material piene, Material foglie, List<Vector3> cammino, bool leggero)
    {
        Sfera(); caso = new System.Random(2828); carte.Clear(); var passi = new HashSet<long>(); const float C = 1.5f;
        System.Func<float, float, long> K = (x, z) => (long)(Mathf.Floor(x / C) + 5000f) * 100000L + (long)(Mathf.Floor(z / C) + 5000f);
        if (cammino != null) foreach (var p in cammino) for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) passi.Add(K(p.x + i * C, p.z + j * C));
        var pieni = new Dictionary<int, Pezzo>(); var fogli = new Dictionary<int, Pezzo>(); var posti = new List<Vector4>(); int alberi = 0, cespugli = 0; var E = Montagna.liv[Montagna.EDEN];
        System.Func<Vector3, float, bool> Libero = (p, d) => { foreach (var q in posti) { float x = q.x - p.x, z = q.z - p.z, s = d + q.w; if (Mathf.Abs(q.y - p.y) < 12f && x * x + z * z < s * s) return false; } return !passi.Contains(K(p.x, p.z)); };
        System.Action<Vector3, Specie, float, Color, int, int> Pianta = (p, s, h, v, n, chiave) =>
        {
            Pezzo a, b; if (!pieni.TryGetValue(chiave, out a)) { pieni[chiave] = a = new Pezzo(); fogli[chiave] = b = new Pezzo(); } else b = fogli[chiave];
            Albero(a, b, p, s, h, v, Orizzonte(p), leggero ? n / 2 : n); posti.Add(new Vector4(p.x, p.y, p.z, s == Specie.Cespuglio ? h * 0.4f : s == Specie.Cipresso ? h * 0.10f : h * 0.17f)); if (s == Specie.Cespuglio) cespugli++; else alberi++;
        };
        // la foresta del Paradiso terrestre: più alta al centro, aperta attorno alla processione
        for (int i = 0; i < 9000 && alberi < (leggero ? 170 : 270); i++)
        {
            float g = Q * 360f, r = Mathf.Sqrt(Q) * (E.rEst - 1.8f), sc = Mathf.Abs(Mathf.DeltaAngle(g, E.ang)); if (r < 2f || Montagna.DistFiume(g, r) < 2.3f) continue;
            if (sc < 24f && r > 24f || sc < 32f && r > 30f && Q < 0.75f) continue;
            var p = Montagna.ATerra(g, r); bool pino = Rumore.N(p.x * 0.05f, p.z * 0.05f, 3f) + Fra(-.25f, .25f) > 0.05f; float h = Mathf.Lerp(12.5f, 5.6f, r / E.rEst) * Fra(0.80f, 1.20f) * (pino ? 1.15f : 1f); if (!Libero(p, h * 0.075f)) continue;
            var v = pino ? new Color(.235f, .36f, .15f) : Color.Lerp(new Color(.30f, .43f, .14f), new Color(.43f, .52f, .17f), Q); if (!pino && Q < 0.10f) v = Q < 0.5f ? new Color(.80f, .66f, .66f) : new Color(.80f, .78f, .66f);      // qualche albero in fiore: «qui primavera sempre»
            Pianta(p, pino ? Specie.Pino : Specie.Quercia, h, v, 57, (int)(g / 60f));
        }
        for (int i = 0; i < 1500 && cespugli < 90; i++) { float g = Q * 360f, r = Mathf.Sqrt(Q) * (E.rEst - 1.2f); if (Montagna.DistFiume(g, r) < 1.9f || Mathf.Abs(Mathf.DeltaAngle(g, E.ang)) < 20f && r > 26f) continue; var p = Montagna.ATerra(g, r); if (Libero(p, 0.4f)) Pianta(p, Specie.Cespuglio, Fra(0.8f, 1.5f), new Color(.36f, .47f, .17f), 32, (int)(g / 60f)); }
        Prato(padre, piene, posti, leggero ? 700 : 1700); Giunchi(padre, piene, (x, z) => passi.Contains(K(x, z)), leggero ? 320 : 860);
        int eden = alberi; yield return "foresta";
        // l'Antipurgatorio: macchie d'alberi sulle balze meno ripide
        float r1 = Montagna.liv[Montagna.PORTA].rEst + 2f;
        for (int i = 0; i < 30000 && (alberi - eden < 430 || cespugli < 640); i++)
        {
            float g = Q * 360f, r = Mathf.Sqrt(Mathf.Lerp(r1 * r1, 153f * 153f, Q)); bool vicino = false; for (int k = 1; k <= Montagna.PORTA; k++) if (Mathf.Abs(Mathf.DeltaAngle(g, Montagna.liv[k].ang)) < 17f && Mathf.Abs(r - Montagna.liv[k].r) < 6.5f) vicino = true;
            if (vicino || r > 146f && Mathf.Abs(Mathf.DeltaAngle(g, 250f)) < 14f || Montagna.DistAcqua(g, r) < 3f) continue;
            var p = Montagna.ATerra(g, r); float m = Rumore.Fbm(p.x * 0.026f, p.z * 0.026f, 4f, 2) + Fra(-.22f, .22f), pe = Pendenza(p.x, p.z); if (m < -0.10f || pe > 1.5f) continue; int ch = 100 + (int)(g / 30f);
            if (alberi - eden < 430 && pe < 1.05f && m > 0.03f)
            {
                float f = Q; var s = f < 0.55f ? Specie.Quercia : f < 0.80f ? Specie.Pino : Specie.Cipresso; float h = s == Specie.Cipresso ? Fra(5.0f, 8.0f) : Fra(3.8f, 6.4f);
                if (Libero(p, h * 0.08f)) Pianta(p, s, h, s == Specie.Cipresso ? new Color(.17f, .27f, .13f) : s == Specie.Pino ? new Color(.22f, .33f, .14f) : new Color(.31f, .38f, .15f), 14, ch);
            }
            else if (cespugli < 640) { float h = Fra(0.9f, 2.3f); if (Libero(p, h * 0.2f)) Pianta(p, Specie.Cespuglio, h, Color.Lerp(new Color(.30f, .37f, .15f), new Color(.44f, .43f, .20f), Q), 16, ch); }
        }
        yield return "macchia";
        // arbusti radi dove le cornici sono franate
        for (int i = 0, n = 0; i < 5000 && n < 110; i++)
        {
            float g = Q * 360f, r = Fra(E.rEst + 3f, Montagna.liv[Montagna.PORTA].rInt); if (Montagna.Brado(g, r) < 0.6f || Montagna.DistAcqua(g, r) < 2.5f) continue; var p = Montagna.ATerra(g, r); if (Pendenza(p.x, p.z) > 1.2f) continue;
            float h = Fra(0.6f, 1.4f); if (Libero(p, h * 0.3f)) { Pianta(p, Specie.Cespuglio, h, new Color(.36f, .38f, .18f), 24, 200 + (int)(g / 60f)); n++; }
        }
        int vt = 0, vf = 0;
        foreach (var c in pieni)
        {
            vt += c.Value.v.Count; vf += fogli[c.Key].v.Count; Oggetto(padre, "Selva " + c.Key, c.Value.Fai("Selva"), piene);
            var r = Oggetto(padre, "Foglie " + c.Key, fogli[c.Key].Fai("Foglie"), foglie); carte.Add(new Vicina { r = r, b = r.bounds });
        }
        esito = alberi + " alberi, " + cespugli + " cespugli, " + vt + " vertici pieni e " + vf + " di foglie"; yield return esito;
    }
    // «la gran variazion d'i freschi mai» (XXVIII 36): fili d'erba e fiori attorno alla processione e lungo il cammino; ogni ciuffo è fatto di triangoli, senza ritagli
    static void Prato(Transform padre, Material mat, List<Vector4> posti, int quanti)
    {
        var E = Montagna.liv[Montagna.EDEN]; var pp = new Pezzo[4]; for (int i = 0; i < 4; i++) pp[i] = new Pezzo(); int n = 0;
        for (int i = 0; i < quanti * 4 && n < quanti; i++)
        {
            float g = E.ang + Fra(-34f, 34f), r = Mathf.Sqrt(Mathf.Lerp(64f, (E.rEst - 0.8f) * (E.rEst - 0.8f), Q)); if (Montagna.DistFiume(g, r) < 1.4f) continue; var c = Montagna.ATerra(g, r); if (Rumore.N(c.x * 0.22f, c.z * 0.22f, 8f) + Fra(-.3f, .3f) < -0.08f) continue;
            var p = pp[(g > E.ang ? 1 : 0) + (r > E.rEst * 0.72f ? 2 : 0)]; float oriz = Orizzonte(c), alt = Fra(0.16f, 0.42f); var ve = Color.Lerp(new Color(.24f, .38f, .11f), new Color(.46f, .54f, .18f), Q); n++;
            for (int f = 0; f < 6; f++)
            {
                float a = Q * 6.28f, h = alt * Fra(0.6f, 1.2f); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var b = c + d * Fra(0f, 0.22f) - Vector3.up * 0.04f; var l = Vector3.Cross(d, Vector3.up) * 0.022f; var nn = (Vector3.up * 1.6f + d).normalized; int k = p.v.Count;
                p.Metti(b - l, nn, ve, 0.55f, 0f, 0f, 0f, 3f, oriz); p.Metti(b + l, nn, ve, 0.55f, 1f, 0f, 0f, 3f, oriz); p.Metti(b + d * h * 0.35f + Vector3.up * h, nn, ve * 1.15f, 0.95f, 0.5f, 1f, 0.9f, 3f, oriz); p.t.AddRange(new[] { k, k + 2, k + 1 });
            }
            if (Q > 0.42f) continue; float t = Q; var fi = t < 0.32f ? new Color(.86f, .16f, .13f) : t < 0.60f ? new Color(.95f, .80f, .22f) : t < 0.80f ? new Color(.93f, .92f, .88f) : new Color(.52f, .36f, .78f);     // «vermigli e gialli fioretti» (55-56)
            for (int f = 0, m = 1 + (int)(Q * 3f); f < m; f++)
            {
                float a = Q * 6.28f, w = Fra(0.045f, 0.075f); var o = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Fra(0.02f, 0.20f) + Vector3.up * alt * Fra(0.85f, 1.25f); int k = p.v.Count; p.Metti(o - Vector3.up * w * 0.25f, Vector3.up, fi * 0.55f, 1f, 0f, 0.6f, 0.8f, 3f, oriz);
                for (int q = 0; q < 5; q++) { float e = a + q * Mathf.PI * 0.4f; var d = new Vector3(Mathf.Cos(e), 0.45f, Mathf.Sin(e)); p.Metti(o + d * w, (Vector3.up + d * 0.4f).normalized, fi, 1f, 1f, 1f, 0.8f, 3f, oriz); }
                for (int q = 0; q < 5; q++) p.t.AddRange(new[] { k, k + 1 + (q + 1) % 5, k + 1 + q });
            }
        }
        for (int i = 0; i < 4; i++) if (pp[i].v.Count > 0) { var r = Oggetto(padre, "Prato " + i, pp[i].Fai("Prato"), mat); carte.Add(new Vicina { r = r, b = r.bounds, d = 60f }); }
    }
    // «Questa isoletta intorno ad imo ad imo, / là giù colà dove la batte l'onda, / porta di giunchi sovra 'l molle limo» (I 100-102)
    static void Giunchi(Transform padre, Material mat, System.Func<float, float, bool> passo, int quanti)
    {
        var pp = new Dictionary<int, Pezzo>(); float ang = Montagna.liv[Montagna.SPIAGGIA].ang; int n = 0;
        for (int i = 0; i < 60000 && n < quanti; i++)
        {
            float g = Q < 0.55f ? ang + Fra(-16f, 16f) : Q * 360f, r = Fra(150f, 186f); var c = Montagna.ATerra(g, r); if (c.y < -0.18f || c.y > 0.75f || passo(c.x, c.z)) continue;
            if (Rumore.N(c.x * 0.16f, c.z * 0.16f, 5f) + Fra(-.35f, .35f) < 0.02f) continue; n++;
            int ch = (int)(Mathf.Repeat(g, 360f) / 20f); Pezzo p; if (!pp.TryGetValue(ch, out p)) pp[ch] = p = new Pezzo(); float oriz = Orizzonte(c), alt = Fra(0.85f, 1.55f); var ve = Color.Lerp(new Color(.27f, .36f, .16f), new Color(.50f, .50f, .24f), Q);
            for (int f = 0, m = 8 + (int)(Q * 6f); f < m; f++)
            {
                float a = Q * 6.28f, h = alt * Fra(0.65f, 1.15f), piega = Fra(0.04f, 0.22f); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var b = c + d * Fra(0f, 0.28f) - Vector3.up * 0.1f; var l = Vector3.Cross(d, Vector3.up) * 0.017f; var nn = (Vector3.up * 0.9f + d).normalized; int k = p.v.Count;
                var me = b + d * h * piega * 0.35f + Vector3.up * h * 0.55f; var ci = b + d * h * piega + Vector3.up * h;
                p.Metti(b - l, nn, ve * 0.7f, 0.5f, 0f, 0.15f, 0f, 3f, oriz); p.Metti(b + l, nn, ve * 0.7f, 0.5f, 1f, 0.15f, 0f, 3f, oriz); p.Metti(me - l * 0.8f, nn, ve, 0.9f, 0f, 0.75f, 0.7f, 3f, oriz); p.Metti(me + l * 0.8f, nn, ve, 0.9f, 1f, 0.75f, 0.7f, 3f, oriz); p.Metti(ci, nn, ve * 1.2f, 1f, 0.5f, 1f, 1.7f, 3f, oriz);
                p.t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3, k + 2, k + 4, k + 3 });
                if (f % 3 != 0) continue;      // il fiore bruno, poco sotto la punta
                int j = p.v.Count; var o = Vector3.Lerp(me, ci, 0.72f); var br = new Color(.36f, .25f, .15f); var la = l * 2.6f;
                p.Metti(o - Vector3.up * 0.07f, nn, br * 0.8f, 0.9f, 0f, 0.7f, 1.3f, 3f, oriz); p.Metti(o - la, nn, br, 0.9f, 0f, 0.8f, 1.3f, 3f, oriz); p.Metti(o + la, nn, br, 0.9f, 1f, 0.8f, 1.3f, 3f, oriz); p.Metti(o + Vector3.up * 0.09f, nn, br * 1.2f, 0.9f, 0.5f, 1f, 1.4f, 3f, oriz); p.t.AddRange(new[] { j, j + 1, j + 2, j + 2, j + 1, j + 3 });
            }
        }
        foreach (var x in pp) { var r = Oggetto(padre, "Giunchi " + x.Key, x.Value.Fai("Giunchi"), mat); carte.Add(new Vicina { r = r, b = r.bounds, d = 85f }); }
    }
    public static string esito = "";
    static MeshRenderer Oggetto(Transform padre, string nome, Mesh m, Material mat)
    {
        var o = new GameObject(nome); o.transform.SetParent(padre, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return r;
    }
    public static void Aggiorna(Vector3 cam) { foreach (var c in carte) { float d = c.d > 0f ? c.d : vista; bool s = c.b.SqrDistance(cam) < d * d; if (c.r.enabled != s) c.r.enabled = s; } }

    // un ciuffo di foglie disegnato dal codice: rametti e foglie a mandorla. R = chiaro e scuro, A = ritaglio
    public static Texture2D Ciuffo()
    {
        const int N = 256; var a = new float[N * N]; var l = new float[N * N]; var q = new System.Random(77); System.Func<float, float, float> f = (x, y) => x + (y - x) * (float)q.NextDouble();
        for (int i = 0; i < 74; i++)
        {
            float g = f(0f, 6.283f), d = Mathf.Sqrt(f(0f, 1f)) * 88f, cx = 128f + Mathf.Cos(g) * d, cy = 128f + Mathf.Sin(g) * d, dir = g + f(-.9f, .9f), lu = f(22f, 34f), la = lu * f(0.26f, 0.36f), ch = f(0.55f, 1f), cs = Mathf.Cos(dir), sn = Mathf.Sin(dir);
            for (int y = Mathf.Max(1, (int)(cy - lu)); y < Mathf.Min(N - 1, cy + lu); y++) for (int x = Mathf.Max(1, (int)(cx - lu)); x < Mathf.Min(N - 1, cx + lu); x++)
            {
                float u = ((x - cx) * cs + (y - cy) * sn) / lu, v = (-(x - cx) * sn + (y - cy) * cs) / la; if (Mathf.Abs(u) >= 1f) continue; float w = (1f - u * u) * (1f - 0.35f * u), s = (w - Mathf.Abs(v)) * la;
                if (s > 0f) { a[y * N + x] = Mathf.Max(a[y * N + x], Mathf.Clamp01(s)); l[y * N + x] = ch * (0.80f + 0.20f * v) * (Mathf.Abs(v) < 0.09f ? 1.18f : 1f); }
            }
        }
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Ciuffo", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
        int m = N; for (int liv = 0; liv < t.mipmapCount; liv++)
        {   // ogni livello ripara la trasparenza persa, così le chiome non si diradano in lontananza
            var px = new Color32[m * m]; float forza = 1f + liv * 0.22f; for (int i = 0; i < px.Length; i++) { byte c = (byte)(Mathf.Clamp01(l[i] > 0f ? l[i] : 0.6f) * 255f); px[i] = new Color32(c, c, c, (byte)(Mathf.Clamp01(a[i] * forza) * 255f)); }
            t.SetPixels32(px, liv); if (m == 1) break; int h = m / 2; var a2 = new float[h * h]; var l2 = new float[h * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < h; x++) { float sa = 0f, sl = 0f; for (int k = 0; k < 4; k++) { int j = (y * 2 + k / 2) * m + x * 2 + k % 2; sa += a[j]; sl += l[j] * a[j]; } a2[y * h + x] = sa * 0.25f; l2[y * h + x] = sa > 0.001f ? sl / sa : 0f; }
            a = a2; l = l2; m = h;
        }
        t.Apply(false, true); return t;
    }
}
