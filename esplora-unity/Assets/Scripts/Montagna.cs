using System.Collections.Generic;
using UnityEngine;

// Il monte del Purgatorio: un'unica superficie continua, dalla spiaggia al Paradiso terrestre.
// Si lavora in coordinate (gradi, r0): r0 è il raggio "ideale" dei dati; Vero() lo sposta con insenature e contrafforti.
// Quota(x,z) è esatta ovunque: la usano la mesh, i passi dei poeti, le figure e gli ostacoli della camera.
public static class Montagna
{
    public const float R = 170f, H = 150f, BASE = 1.1f, MARE = 0f, BORDO = 184f;
    public class Livello { public string id, nome; public float y, r, rInt, rEst, ang; }
    public static readonly List<Livello> liv = new List<Livello>();
    public const int SPIAGGIA = 0, SCOMUNICATI = 1, PIGRI = 2, VIOLENTI = 3, VALLETTA = 4, PORTA = 5, EDEN = 13;     // le cornici sono 5 + k (k = 1..7)
    const float SCALA = 12f;                                     // la scala verso il livello seguente parte e arriva a 12 gradi dal luogo

    static float[] gradino, pendio, alto, centro; const int NT = 5520;         // per r0: quota a terrazze, quota del pendio, quota liscia fra le cornici, angolo da tenere libero
    static readonly float[,] MURO = { { 0f, 0f }, { .16f, .05f }, { .32f, .40f }, { .47f, .52f }, { .63f, .90f }, { .82f, .975f }, { 1f, 1f } };

    public static float Liscio(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Tab(float[] t, float r) { float x = Mathf.Clamp(r / BORDO * NT, 0f, NT - 0.01f); int i = (int)x; return t[i] + (t[i + 1] - t[i]) * (x - i); }
    static float MezzoMuro(int i) { return i >= PORTA ? 1.1f : 2.3f; }     // mezzo spessore della parete fra il livello i e il seguente

    public static void Aggiungi(string id, string nome, float altezza, float raggio, float angolo)
    { liv.Add(new Livello { id = id, nome = nome, y = BASE + altezza * H, r = raggio * R, ang = angolo }); }

    public static void Prepara()
    {
        int n = liv.Count;
        for (int i = 0; i < n; i++)
        {
            liv[i].rEst = i == 0 ? 166f : (liv[i - 1].r + liv[i].r) * 0.5f - MezzoMuro(i - 1);
            liv[i].rInt = i == n - 1 ? 0f : (liv[i].r + liv[i + 1].r) * 0.5f + MezzoMuro(i);
        }
        gradino = new float[NT + 2]; pendio = new float[NT + 2]; alto = new float[NT + 2]; centro = new float[NT + 2];
        for (int k = 0; k <= NT + 1; k++)
        {
            float r = k * BORDO / NT, y = 0f, p = 0f;
            if (r > liv[0].rInt)       // riva e fondale
                y = p = r > 158f ? Mathf.Lerp(BASE * 0.55f, -7f, Mathf.Pow(Mathf.InverseLerp(158f, BORDO, r), 0.85f)) : Mathf.Lerp(BASE * 1.6f, BASE * 0.55f, Mathf.InverseLerp(liv[0].rInt, 158f, r));
            else
                for (int i = 0; i < n; i++)
                {
                    if (r >= liv[i].rInt && r <= liv[i].rEst) { y = liv[i].y; break; }
                    if (i + 1 < n && r < liv[i].rInt && r > liv[i + 1].rEst)
                    {
                        float t = Mathf.InverseLerp(liv[i].rInt, liv[i + 1].rEst, r), s = 1f;
                        for (int m = 1; m < 7; m++) if (t <= MURO[m, 0]) { s = Mathf.Lerp(MURO[m - 1, 1], MURO[m, 1], Mathf.InverseLerp(MURO[m - 1, 0], MURO[m, 0], t)); break; }
                        y = Mathf.Lerp(i == 0 ? BASE * 1.6f : liv[i].y, liv[i + 1].y, s); break;
                    }
                }
            if (r <= liv[0].rInt) p = r > liv[PORTA].r ? Mathf.Lerp(BASE * 1.6f, liv[PORTA].y, Mathf.Pow(Mathf.InverseLerp(liv[0].rInt, liv[PORTA].r, r), 1.12f)) : y;
            gradino[k] = y; pendio[k] = p; alto[k] = y; centro[k] = liv[r > liv[0].r ? 0 : n - 1].ang;
            for (int i = 0; i + 1 < n; i++)
                if (r <= liv[i].r && r > liv[i + 1].r) { float t = Mathf.InverseLerp(liv[i].r, liv[i + 1].r, r); centro[k] = Mathf.Lerp(liv[i].ang, liv[i + 1].ang, t); alto[k] = Mathf.Lerp(liv[i].y, liv[i + 1].y, t); }
        }
        PreparaLetti();
    }

    // insenature e contrafforti: lo spostamento cambia piano con il raggio, così le cornici restano larghe uguale
    static float Onda(float cx, float sz, float r)
    {
        float a = Mathf.Lerp(3.6f, 10.5f, Liscio(70f, 165f, r)) * Liscio(4f, 34f, r);
        float cr = 1f - 2.6f * Mathf.Abs(Rumore.N(cx * 2.3f + 1.7f, sz * 2.3f, r * 0.007f + 4f));        // costoloni: spigoli in fuori, canaloni in dentro
        return a * (0.85f * cr * cr * cr + Rumore.N(cx * 1.35f + 7.1f, sz * 1.35f, r * 0.010f) + 0.42f * Rumore.N(cx * 3.9f, sz * 3.9f + 3.3f, r * 0.021f));
    }
    // quanto il monte è selvatico: zero attorno ai luoghi e alle scale, uno dove nessuno passa (lì le cornici franano e si spezzano)
    public static float Brado(float gradi, float r0) { float b = BradoPieno(gradi, r0); return b <= 0f || E0 <= 0f || r0 < E0 ? b : b * Liscio(2.5f, 9f, DistAcqua(gradi, r0)); }
    static float BradoPieno(float gradi, float r0)
    {
        if (r0 > liv[PORTA].r || r0 < liv[EDEN].rEst) return 0f;
        return Liscio(33f, 56f, Mathf.Abs(Scarto(gradi, Tab(centro, r0)))) * Liscio(liv[EDEN].rEst + 0.2f, liv[EDEN].rEst + 2.2f, r0) * (1f - Liscio(liv[PORTA].rInt, liv[PORTA].r, r0)) * Liscio(2f, 5.5f, DistFiume(gradi, liv[EDEN].rEst));
    }
    public static float Vero(float gradi, float r) { float a = gradi * Mathf.Deg2Rad; return r + Onda(Mathf.Cos(a), Mathf.Sin(a), r); }
    public static float Ideale(float x, float z)
    {
        float q = Mathf.Sqrt(x * x + z * z); if (q < 0.01f) return q; float c = x / q, s = z / q, r = q;
        for (int i = 0; i < 4; i++) r = q - Onda(c, s, r);
        return Mathf.Max(0f, r);
    }

    static float Scarto(float a, float b) { return Mathf.DeltaAngle(b, a); }

    // la scala fra il livello i e il seguente; torna quanto si è sopra (0..1) e la quota del gradino
    static float SuScala(float gradi, float r, out float y)
    {
        y = 0f; float peso = 0f;
        for (int i = 0; i + 1 < liv.Count; i++)
        {
            var a = liv[i]; var b = liv[i + 1]; if (r > a.r + 3f || r < b.r - 3f) continue;
            float corsa = a.ang - b.ang - 2f * SCALA, u = -Scarto(gradi, a.ang - SCALA) / corsa; if (u < -0.06f || u > 1.06f) continue;
            float t = Mathf.Clamp01(u), rc = Mathf.Lerp(a.r, b.r, Mathf.Lerp(t, Liscio(0f, 1f, t), 0.5f));
            float w = 1f - Liscio(1.25f, 2.3f, Mathf.Abs(r - rc)); w *= 1f - Liscio(0f, 0.06f, Mathf.Abs(u - t));
            if (w > peso) { peso = w; y = Mathf.Lerp(i == 0 ? BASE * 1.6f : a.y, b.y, t); }
        }
        return peso;
    }

    // i due fiumi dell'Eden: nascono in mezzo alla foresta e cadono dal ciglio. Distanza dall'asse del letto
    public static readonly float[] FIUMI = { 188f, 318f };      // Letè, Eunoè: dove cadono dal ciglio, ai due lati della vista intera
    public static float AngoloFiume(int k, float r) { return (k == 0 ? Mathf.Lerp(82f, FIUMI[0], Liscio(20f, 43f, r)) : FIUMI[1]) + 13f * Mathf.Sin(r * 0.13f + k * 2f) * Liscio(3f, 14f, r) * (1f - Liscio(34f, 44f, r)); }      // il Letè passa davanti al luogo di Beatrice
    public static float DistFiume(float gradi, float r)
    {
        float m = 99f;
        for (int k = 0; k < 2; k++)
        {   // dove il letto gira attorno al centro la distanza vera è più corta di quella lungo l'arco
            float a = AngoloFiume(k, r), g = (AngoloFiume(k, r + 0.5f) - a) * 2f * Mathf.Deg2Rad * r;
            m = Mathf.Min(m, Mathf.Abs(Scarto(gradi, a)) * Mathf.Deg2Rad * Mathf.Max(r, 0.5f) / Mathf.Sqrt(1f + g * g));
        }
        return m;
    }

    // le acque fuori dall'Eden: quota del pelo lungo la discesa (mai in salita), calcolata una volta sul monte ancora senza gole
    static float[][] letto; static float E0; const float PL = 0.5f;
    public static float AngoloAcqua(int k, float r) { return r < E0 ? AngoloFiume(k, r) : FIUMI[k] + (Rumore.N(r * 0.05f, k * 9f, 1.5f) * 7f + Rumore.N(r * 0.13f, k * 9f, 4.5f) * 2.5f) * Liscio(E0 + 6f, E0 + 34f, r); }
    static float Letto(int k, float r) { float q = Mathf.Clamp((r - E0) / PL, 0f, letto[k].Length - 1.001f); int i = (int)q; return Mathf.Lerp(letto[k][i], letto[k][i + 1], q - i); }
    public static float DistAcqua(float gradi, float r) { if (r < E0) return DistFiume(gradi, r); float m = 99f; for (int k = 0; k < 2; k++) m = Mathf.Min(m, Mathf.Abs(Scarto(gradi, AngoloAcqua(k, r))) * Mathf.Deg2Rad * r); return m; }
    static void PreparaLetti()
    {
        letto = null; E0 = liv[EDEN].rEst; int n = (int)((BORDO - E0) / PL) + 2; var l = new float[2][];
        for (int k = 0; k < 2; k++) { l[k] = new float[n]; float m = 999f; for (int i = 0; i < n; i++) { float r = E0 + i * PL; m = Mathf.Min(m, ATerra(AngoloAcqua(k, r), r).y); l[k][i] = m; } }
        letto = l;
    }
    // nastri d'acqua e spruzzi, una mesh sola (shader Acqua)
    public static Mesh Acque()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector4>(); var t = new List<int>();
        for (int k = 0; k < 2; k++)
        {
            var asse = new List<Vector3>(); for (float r = 3f; r < E0; r += 0.8f) { var p = ATerra(AngoloFiume(k, r), r); asse.Add(p); }
            for (int g = 0; g < 4; g++) for (int i = 1; i < asse.Count - 1; i++) { var p = asse[i]; p.y = (asse[i - 1].y + asse[i].y * 2f + asse[i + 1].y) * 0.25f; asse[i] = p; }
            for (int i = 0; i < asse.Count; i++) asse[i] += Vector3.up * 0.62f; float y0 = asse[asse.Count - 1].y, salto = 0f;
            for (int i = 0; i < letto[k].Length; i++)
            {
                float r = E0 + i * PL; var p = Polare(AngoloAcqua(k, r), Vero(AngoloAcqua(k, r), r), 0f); p.y = Mathf.Min(y0, letto[k][i] - 0.22f); float giu = i > 0 ? y0 - p.y : 0f; if (giu > 0.9f) p += Fuori(FIUMI[k]) * 0.55f;
                asse.Add(p); if (p.y < MARE + 0.05f) break; y0 = p.y; salto = giu > 0.7f ? salto + giu : 0f;
                if (salto > 3.5f && (i + 1 >= letto[k].Length || p.y - letto[k][i + 1] < 1f)) { for (int q = 0; q < 4; q++) Spruzzo(v, n, u, t, p + Fuori(FIUMI[k]) * (0.9f + q * 0.25f) + new Vector3((q % 2 - 0.5f) * 1.4f, 0.6f + q * 0.55f, (q / 2 - 0.5f) * 1.4f), 2.6f + Mathf.Min(salto, 14f) * 0.22f, k * 3f + i * 0.13f + q); salto = 0f; }
            }
            int b = v.Count; float s = 0f;
            for (int i = 0; i < asse.Count; i++)
            {
                var d = asse[Mathf.Min(i + 1, asse.Count - 1)] - asse[Mathf.Max(i - 1, 0)]; if (i > 0) s += (asse[i] - asse[i - 1]).magnitude; var piano = new Vector3(d.x, 0f, d.z).normalized; var lato = new Vector3(piano.z, 0f, -piano.x);
                float cade = Mathf.Clamp01(-d.normalized.y * 1.25f - 0.12f), r = new Vector2(asse[i].x, asse[i].z).magnitude, m = Mathf.Lerp(1.55f, 1.25f, cade) + Mathf.Max(0f, r - 60f) * 0.010f; var no = Vector3.Cross(d, lato).normalized; if (no.y < 0f) no = -no;
                for (int q = 0; q < 3; q++) { v.Add(asse[i] + lato * m * (q - 1)); n.Add(no); u.Add(new Vector4(s, q - 1, cade, 0f)); }
                if (i > 0) for (int q = 0; q < 2; q++) { int x = b + i * 3 + q; t.AddRange(new[] { x - 3, x, x - 2, x - 2, x, x + 1 }); }
            }
        }
        var h = new Mesh { name = "Acque" }; h.SetVertices(v); h.SetNormals(n); h.SetUVs(0, u); h.SetTriangles(t, 0); h.RecalculateBounds(); return h;
    }
    static void Spruzzo(List<Vector3> v, List<Vector3> n, List<Vector4> u, List<int> t, Vector3 p, float lato, float seme)
    {
        int b = v.Count; for (int q = 0; q < 4; q++) { v.Add(p); n.Add(new Vector3(q == 0 || q == 3 ? -0.5f : 0.5f, q < 2 ? -0.5f : 0.5f, lato)); u.Add(new Vector4(seme, 0f, 0f, 1f)); }
        t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
    }

    public static float Quota(float x, float z) { float s; return Quota(x, z, Ideale(x, z), out s); }
    public static float Quota(Vector3 p) { return Quota(p.x, p.z); }
    static float Quota(float x, float z, float r0, out float scala)
    {
        float gradi = Mathf.Atan2(z, x) * Mathf.Rad2Deg; scala = 0f;
        // le pareti sono frastagliate: nervature strette e scheggioni
        float rib = (Rumore.N(x * 0.17f, z * 0.17f, 5.5f) * 1.5f + Rumore.N(x * 0.47f, z * 0.47f, 1.5f) * 0.75f) * (r0 > liv[PORTA].r ? 1.5f : 0.62f) * Liscio(30f, 46f, r0) * (1f - Liscio(140f, 150f, r0));
        float brado = Brado(gradi, r0), cx = x / Mathf.Max(0.01f, Mathf.Sqrt(x * x + z * z)), sz = z / Mathf.Max(0.01f, Mathf.Sqrt(x * x + z * z));
        if (brado > 0f) rib += brado * (Rumore.N(cx * 2.9f + 3f, sz * 2.9f, r0 * 0.12f) * 5.2f + Rumore.N(cx * 7.5f, sz * 7.5f + 5f, r0 * 0.15f) * 2.4f);
        float yT = Tab(gradino, r0 + rib), y = yT;
        if (brado > 0f)
        {   // tratti franati, guglie e massi sul ciglio
            float fr = Liscio(-0.04f, 0.26f, Rumore.N(cx * 2.4f + 9f, sz * 2.4f, r0 * 0.040f + 2f)), a = Tab(alto, r0 + rib * 0.5f) + Rumore.Fbm(x * 0.10f, z * 0.10f, 3.1f, 3) * 9f;
            y = Mathf.Lerp(y, a, brado * fr * 0.88f);
            y += brado * Mathf.Pow(Mathf.Max(0f, Rumore.N(x * 0.21f, z * 0.21f, 7.7f) - 0.06f), 1.15f) * (3.5f + 9.5f * Liscio(-0.05f, 0.45f, Rumore.N(x * 0.034f, z * 0.034f, 12f)));
        }
        if (r0 > liv[PORTA].rInt && r0 < 156f)
        {   // Antipurgatorio: balze solo attorno ai luoghi, altrove un pendio di rocce e prati
            float f = 0.22f;
            for (int i = SCOMUNICATI; i <= PORTA; i++)
                f = Mathf.Max(f, (1f - Liscio(15f, 30f, Mathf.Abs(Scarto(gradi, liv[i].ang)))) * (1f - Liscio(5.5f, 11f, Mathf.Abs(r0 - liv[i].r))));
            f = Mathf.Max(f, 1f - Liscio(0f, 6f, r0 - liv[PORTA].rInt));
            float s = Tab(pendio, r0) + (Rumore.Fbm(x * 0.045f, z * 0.045f, 2.2f, 3) * 8.5f + Rumore.N(x * 0.21f, z * 0.21f, 0f) * 1.6f) * Liscio(157f, 142f, r0);
            {   // fasce di rupi: il pendio si spezza in balze scoscese, più in certi canaloni che in altri
                const float PASSO = 10.5f; float q = (s + Rumore.N(x * 0.022f, z * 0.022f, 6f) * 15f) / PASSO, b = q - Mathf.Floor(q), m = Liscio(-0.16f, 0.14f, Rumore.N(cx * 3.3f, sz * 3.3f + 2f, r0 * 0.022f)) * Liscio(150f, 138f, r0);
                s += (Liscio(0.52f, 0.86f, b) - b) * PASSO * 0.85f * m;
            }
            y = Mathf.Lerp(s, yT, f);
            float dv = new Vector2(Scarto(gradi, liv[VALLETTA].ang) * Mathf.Deg2Rad * r0 / 15f, (r0 - liv[VALLETTA].r) / 6.2f).magnitude;      // la valletta è un grembo nella costa
            if (dv < 1.45f) y += -2.6f * (1f - Liscio(0.30f, 0.95f, dv)) + 1.5f * Mathf.Exp(-Mathf.Pow((dv - 1.10f) / 0.16f, 2f));
        }
        if (r0 < liv[EDEN].rEst)
        {   // il Paradiso terrestre: dolci ondulazioni, un poggio al centro, i letti dei due fiumi
            float d = Liscio(liv[EDEN].rEst, liv[EDEN].rEst - 6f, r0);
            y += d * (Rumore.Fbm(x * 0.06f, z * 0.06f, 9f, 2) * 2.2f + 3.2f * (1f - Liscio(0f, 24f, r0)));
            y -= (1f - Liscio(1.0f, 2.5f, DistFiume(gradi, r0))) * 1.15f * Liscio(1.5f, 5f, r0);
        }
        else if (r0 < liv[EDEN].rEst + 2.4f) y -= (1f - Liscio(0.9f, 2.1f, DistFiume(gradi, r0))) * 2.2f;     // la tacca da cui l'acqua cade
        if (letto != null && r0 >= E0) for (int k = 0; k < 2; k++)
        {   // il ruscello che scende di cornice in cornice si è scavato una gola
            float d = Mathf.Abs(Scarto(gradi, AngoloAcqua(k, r0))) * Mathf.Deg2Rad * r0, m = 1.3f + r0 * 0.008f;
            if (d < m + 6f) y = Mathf.Min(y, Letto(k, r0) - 0.85f + Mathf.Max(0f, d - m) * 2.4f);
        }
        float ys, w = SuScala(gradi, r0, out ys);
        if (w > 0f) { y = Mathf.Lerp(y, ys, w); scala = w; }
        y += (Rumore.N(x * 0.33f, z * 0.33f, 3f) * 0.16f + Rumore.N(x * 0.9f, z * 0.9f, 8f) * 0.06f) * (1f - scala);
        return y;
    }

    public static Vector3 Polare(float gradi, float r, float y) { float a = gradi * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
    public static Vector3 Fuori(float gradi) { return Polare(gradi, 1f, 0f); }
    public static Vector3 ATerra(float gradi, float r, float sopra = 0f) { var p = Polare(gradi, Vero(gradi, r), 0f); p.y = Quota(p.x, p.z) + sopra; return p; }
    // punto sul livello i: scarto in gradi dal luogo, t = 0 contro la parete, 1 sul ciglio
    public static Vector3 Punto(int i, float scarto, float t, float sopra = 0f) { return ATerra(liv[i].ang + scarto, Mathf.Lerp(liv[i].rInt, liv[i].rEst, t), sopra); }
    public static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
    public static bool Solido(Vector3 p, float margine) { return p.y < Mathf.Max(Quota(p.x, p.z), MARE) + margine; }
    // la roccia copre la vista da un punto all'altro?
    public static bool Coperto(Vector3 da, Vector3 a)
    {
        float l = Vector3.Distance(da, a); int n = Mathf.Clamp((int)(l / 1.2f), 4, 120);
        for (int i = 1; i < n; i++) { var p = Vector3.Lerp(da, a, i / (float)n); if (p.y < H + 12f && Quota(p.x, p.z) > p.y + 0.1f) return true; }
        return false;
    }

    // il cammino dei poeti: lungo ogni cornice e su per le scale. tappe[i] = indice del punto davanti al luogo i
    public static List<Vector3> Sentiero(float passo, List<int> tappe)
    {
        var l = new List<Vector3>(); tappe.Clear();
        for (int i = 0; i < liv.Count; i++)
        {
            var v = liv[i]; float da = v.ang + (i == 0 ? 9f : SCALA), a = i == liv.Count - 1 ? v.ang - 34f : v.ang - SCALA; bool preso = false;
            for (float g = da; g > a; g -= passo / v.r * Mathf.Rad2Deg) { if (!preso && g <= v.ang) { tappe.Add(l.Count); preso = true; } l.Add(ATerra(g, v.r)); }
            if (i + 1 == liv.Count) break;
            var b = liv[i + 1]; float corsa = v.ang - b.ang - 2f * SCALA; int n = Mathf.CeilToInt(corsa * Mathf.Deg2Rad * v.r / passo);
            for (int k = 0; k < n; k++) { float t = k / (float)n; l.Add(ATerra(v.ang - SCALA - corsa * t, Mathf.Lerp(v.r, b.r, Mathf.Lerp(t, Liscio(0f, 1f, t), 0.5f)))); }
        }
        return l;
    }

    // lo stesso cammino con distanze e tappe (chiave = id del luogo)
    public static Cammino Via(float passo)
    {
        var via = new Cammino(); var t = new List<int>(); var l = Sentiero(passo, t); float d = 0f;
        for (int i = 0; i < l.Count; i++) { if (i > 0) d += Vector3.Distance(l[i], l[i - 1]); via.punti.Add(l[i]); via.dist.Add(d); via.passo.Add(1f); }
        for (int i = 0; i < t.Count; i++) via.tappe[liv[i].id] = via.dist[t[i]];
        return via;
    }

    // ---- colori: sabbia, prati e rupi dell'Antipurgatorio, poi una pietra diversa per ogni cornice, e il verde dell'Eden
    static readonly Color[] PIETRA =
    {
        new Color(.80f, .70f, .53f), new Color(.56f, .52f, .44f), new Color(.55f, .50f, .42f), new Color(.54f, .47f, .39f), new Color(.52f, .49f, .41f), new Color(.60f, .55f, .48f),
        new Color(.86f, .84f, .80f), new Color(.42f, .45f, .52f), new Color(.46f, .43f, .42f), new Color(.66f, .60f, .50f), new Color(.70f, .60f, .47f), new Color(.64f, .55f, .42f), new Color(.65f, .50f, .39f),
        new Color(.58f, .53f, .42f)
    };
    static Color Tinta(float r0, float y)
    {
        for (int i = 0; i + 1 < liv.Count; i++)
            if (r0 > liv[i + 1].rEst) return Color.Lerp(PIETRA[i], PIETRA[i + 1], i >= PORTA ? Liscio(liv[i].y + 5f, liv[i + 1].y - 1f, y) : Liscio(liv[i].rInt, liv[i + 1].rEst, r0));
        return PIETRA[EDEN];
    }

    static List<float> Anelli(out List<int> tagli)
    {
        var l = new List<float>(); tagli = new List<int>();
        for (float r = BORDO; r > 157f; r -= 3f) l.Add(r);
        for (float r = 157f; r > liv[PORTA].rEst + 1.2f; r -= 1.25f) l.Add(r);
        tagli.Add(l.Count - 1);
        for (int i = PORTA; i < EDEN; i++)
        {
            float a = liv[i].rEst, b = liv[i].rInt, c = liv[i + 1].rEst; int nr = Mathf.CeilToInt((a - b) / 1.15f);
            for (int k = 0; k < nr; k++) l.Add(Mathf.Lerp(a, b, k / (float)nr));
            for (int k = 0; k < 9; k++) l.Add(Mathf.Lerp(b, c, k / 9f));
            if (i == 8) tagli.Add(l.Count - 1);
        }
        float e = liv[EDEN].rEst; for (float r = e; r > e - 4f; r -= 1f) l.Add(r);
        tagli.Add(l.Count - 1);
        for (float r = e - 4f; r > 1.2f; r -= Mathf.Clamp(r * 0.045f, 0.9f, 1.35f)) l.Add(r);
        l.Add(0.05f);
        return l;
    }

    // costruisce le mesh a spicchi e fasce; ogni passo torna un nome per la barra di caricamento
    public static IEnumerator<string> Costruisci(Transform padre, Material mat, bool leggero, int strato = 0)
    {
        List<int> tagli; var an = Anelli(out tagli); int S = leggero ? 324 : 432, K = an.Count; const int SPICCHI = 18;
        var pos = new Vector3[K, S]; var scala = new float[K, S]; var ideale = new Vector2[S];
        for (int s = 0; s < S; s++) { float a = s * Mathf.PI * 2f / S; ideale[s] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
        for (int k = 0; k < K; k++)
        {
            for (int s = 0; s < S; s++)
            {
                float q = an[k] + Onda(ideale[s].x, ideale[s].y, an[k]), x = ideale[s].x * q, z = ideale[s].y * q, sc;
                pos[k, s] = new Vector3(x, Quota(x, z, an[k], out sc), z); scala[k, s] = sc;
            }
            if (k % 40 == 39) yield return "roccia";
        }
        var nor = Normali(pos, K, S); yield return "roccia";
        for (int k = 0; k < K; k++)       // le pareti si gonfiano e si scavano anche in fuori: non è più solo una quota
            for (int s = 0; s < S; s++)
            {
                var n = nor[k, s]; var p = pos[k, s]; float w = (1f - Liscio(0.42f, 0.78f, n.y)) * (1f - scala[k, s]) * Liscio(168f, 158f, an[k]); if (w < 0.01f) continue;
                pos[k, s] = p + n * (w * (Rumore.Fbm(p.x * 0.16f, p.y * 0.13f, p.z * 0.16f, 3) * 1.9f - 0.15f));
            }
        nor = Normali(pos, K, S); yield return "roccia";
        for (int f = 0; f < 4; f++)
        {
            int k0 = f == 0 ? 0 : tagli[f - 1], k1 = f == 3 ? K - 1 : tagli[f], salto = f == 3 ? 2 : 1;
            for (int c = 0; c < SPICCHI; c++) { Fetta(padre, mat, "Monte " + f + "-" + c, an, pos, nor, scala, k0, k1, c * S / SPICCHI, (c + 1) * S / SPICCHI, S, salto, strato); if (c % 6 == 5) yield return "roccia"; }
        }
    }

    static Vector3[,] Normali(Vector3[,] p, int K, int S)
    {
        var n = new Vector3[K, S];
        for (int k = 0; k < K; k++)
            for (int s = 0; s < S; s++)
            {
                var a = p[Mathf.Max(k - 1, 0), s] - p[Mathf.Min(k + 1, K - 1), s]; var b = p[k, (s + 1) % S] - p[k, (s + S - 1) % S]; var c = Vector3.Cross(b, a);
                n[k, s] = c.normalized;       // mai girata a forza: nelle parti strapiombanti guarda in basso
            }
        return n;
    }

    static void Fetta(Transform padre, Material mat, string nome, List<float> an, Vector3[,] pos, Vector3[,] nor, float[,] scala, int k0, int k1, int s0, int s1, int S, int salto, int strato)
    {
        var v = new List<Vector3>(); var nn = new List<Vector3>(); var co = new List<Color32>(); var lu = new List<Vector4>(); var st = new List<Vector4>(); var tr = new List<int>(); int col = (s1 - s0) / salto + 1;
        for (int k = k0; k <= k1; k++)
            for (int j = 0; j < col; j++)
            {
                int s = (s0 + j * salto) % S; var p = pos[k, s]; var n = nor[k, s]; float r0 = an[k], g = s * 360f / S;
                // orizzonte verso l'asse (a che altezza dev'essere il sole per arrivare quaggiù) e quanto cielo si vede
                float or = 0f; for (int m = k + 1; m < Mathf.Min(k + 26, an.Count); m++) { float dr = an[k] - an[m]; if (dr > 0.35f) or = Mathf.Max(or, (pos[m, s].y - p.y) / (dr + 0.4f)); }
                float cava = 0f; for (int m = -2; m <= 2; m++) cava += pos[Mathf.Clamp(k + m, 0, an.Count - 1), (s + 3 * m + S) % S].y + pos[Mathf.Clamp(k - m, 0, an.Count - 1), (s + 3 * m + S) % S].y;
                float ao = Mathf.Clamp(1f - 0.45f * Mathf.Atan(or) / 1.5708f - Mathf.Clamp((cava / 10f - p.y) * 0.10f, -0.12f, 0.32f), 0.25f, 1f);
                float mac = Rumore.Fbm(p.x * 0.05f, p.y * 0.05f, p.z * 0.05f, 3), piano = Liscio(0.55f, 0.86f, n.y), erba;
                Color c = Tinta(r0, p.y) * (1f + 0.35f * mac);
                if (r0 > 150f) erba = piano * Liscio(157f, 150f, r0 + mac * 8f) * 0.9f;
                else if (r0 > liv[PORTA].r) erba = Liscio(0.50f, 0.78f, n.y) * Mathf.Clamp01(0.86f + mac * 1.5f + Mathf.Clamp((cava / 10f - p.y) * 0.25f, -0.25f, 0.35f));       // prati, più folti nei canaloni
                else if (r0 > liv[EDEN].rEst) erba = piano * Mathf.Clamp01(mac * 1.3f - 0.12f + 0.62f * Brado(g, r0));
                else erba = Liscio(0.35f, 0.75f, n.y);
                erba *= 1f - scala[k, s] * 0.92f; if (r0 < liv[EDEN].rEst) erba *= Liscio(0.9f, 1.9f, DistFiume(g, r0));
                float umido = Mathf.Clamp01(1f - (p.y - MARE) / 0.9f) * Liscio(145f, 155f, r0);
                if (umido > 0f) c = Color.Lerp(c, c * 0.52f, umido);
                v.Add(p); nn.Add(n); c.a = ao; co.Add(c); var L = LuciFisse.Luce(p + n * 0.05f, n); lu.Add(new Vector4(L.x, L.y, L.z, Mathf.Repeat(g * 0.137f, 1f)));
                st.Add(new Vector4(erba, scala[k, s] > 0.01f ? scala[k, s] : -Liscio(149f, 156f, r0 + mac * 6f) * piano, umido, or));      // negativo = sabbia
            }
        for (int k = 0; k < k1 - k0; k++)
            for (int j = 0; j + 1 < col; j++) { int a = k * col + j, b = a + col; tr.Add(a); tr.Add(b); tr.Add(a + 1); tr.Add(a + 1); tr.Add(b); tr.Add(b + 1); }
        var me = new Mesh { name = nome }; me.SetVertices(v); me.SetNormals(nn); me.SetColors(co); me.SetUVs(0, lu); me.SetUVs(1, st); me.SetTriangles(tr, 0); me.RecalculateBounds(); me.UploadMeshData(true);
        var o = new GameObject(nome); o.transform.SetParent(padre, false); o.layer = strato; o.isStatic = true;
        o.AddComponent<MeshFilter>().sharedMesh = me; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
    }

    // il mare: fitto alla riva (dove si vede il fondale), largo fino all'orizzonte. uv.x = profondità dell'acqua
    public static Mesh Mare()
    {
        var rr = new List<float>(); for (float r = 148f; r < 190f; r += 1.6f) rr.Add(r); float q = 7f; for (float r = 190f; r < 2500f; r += q) { rr.Add(r); q *= 1.28f; }
        const int S = 288; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        for (int k = 0; k < rr.Count; k++)
            for (int s = 0; s <= S; s++)
            { var p = Polare(s * 360f / S, rr[k], 0f); float y = rr[k] < 200f ? Quota(p.x, p.z) : -40f; v.Add(new Vector3(p.x, MARE, p.z)); u.Add(new Vector2(MARE - Mathf.Min(y, MARE + 3f), 0f)); }
        for (int k = 0; k + 1 < rr.Count; k++)
            for (int s = 0; s < S; s++) { int a = k * (S + 1) + s, b = a + S + 1; t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b); }
        var m = new Mesh { name = "Mare", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
    }
}
