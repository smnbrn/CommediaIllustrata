using System.Collections.Generic;
using UnityEngine;

// Rumore a gradiente (Perlin) in tre dimensioni: dà forma alla roccia. Sempre uguale a ogni avvio.
public static class Rumore
{
    static readonly int[] P = Prepara();
    static int[] Prepara()
    {
        var p = new int[256]; for (int i = 0; i < 256; i++) p[i] = i;
        var r = new System.Random(1300);
        for (int i = 255; i > 0; i--) { int j = r.Next(i + 1); int t = p[i]; p[i] = p[j]; p[j] = t; }
        var q = new int[512]; for (int i = 0; i < 512; i++) q[i] = p[i & 255];
        return q;
    }
    static float G(int h, float x, float y, float z)
    {
        h &= 15; float u = h < 8 ? x : y, v = h < 4 ? y : (h == 12 || h == 14 ? x : z);
        return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
    }
    public static float N(float x, float y, float z)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
        x -= xi; y -= yi; z -= zi; xi &= 255; yi &= 255; zi &= 255;
        float u = x * x * x * (x * (x * 6f - 15f) + 10f), v = y * y * y * (y * (y * 6f - 15f) + 10f), w = z * z * z * (z * (z * 6f - 15f) + 10f);
        int a = P[xi] + yi, aa = P[a] + zi, ab = P[a + 1] + zi, b = P[xi + 1] + yi, ba = P[b] + zi, bb = P[b + 1] + zi;
        float x1 = G(P[aa], x, y, z), x2 = G(P[ab], x, y - 1, z), x3 = G(P[aa + 1], x, y, z - 1), x4 = G(P[ab + 1], x, y - 1, z - 1);
        x1 += u * (G(P[ba], x - 1, y, z) - x1); x2 += u * (G(P[bb], x - 1, y - 1, z) - x2);
        x3 += u * (G(P[ba + 1], x - 1, y, z - 1) - x3); x4 += u * (G(P[bb + 1], x - 1, y - 1, z - 1) - x4);
        x1 += v * (x2 - x1); x3 += v * (x4 - x3);
        return x1 + w * (x3 - x1);
    }
    public static float Fbm(float x, float y, float z, int ottave)
    {
        float s = 0f, a = 0.5f;
        for (int i = 0; i < ottave; i++) { s += a * N(x, y, z); a *= 0.5f; x = x * 2.03f + 7.1f; y = y * 2.03f + 3.7f; z = z * 2.03f + 1.9f; }
        return s;
    }
    public static float Creste(float x, float y, float z, int ottave)
    {
        float s = 0f, a = 0.5f;
        for (int i = 0; i < ottave; i++) { float n = 1f - Mathf.Abs(N(x, y, z)) * 1.6f; s += a * n * n; a *= 0.5f; x = x * 2.1f + 5.3f; y = y * 2.1f + 1.7f; z = z * 2.1f + 8.9f; }
        return s;
    }
}

// Le luci dei fuochi, ferme: si calcolano una volta sola nei vertici della roccia e delle figure, così non costano nulla a ogni fotogramma.
public static class LuciFisse
{
    struct L { public Vector3 p, c; public float r; }
    static readonly List<L> luci = new List<L>();
    static readonly Dictionary<int, List<int>> celle = new Dictionary<int, List<int>>();
    const float CELLA = 8f;
    public static int Quante { get { return luci.Count; } }

    public static void Svuota() { luci.Clear(); celle.Clear(); }
    static int Chiave(int x, int y, int z) { return (x + 64) + (y + 64) * 128 + (z + 64) * 16384; }

    public static void Aggiungi(Vector3 p, Color c, float raggio, float forza)
    {
        int id = luci.Count; luci.Add(new L { p = p, c = new Vector3(c.r, c.g, c.b) * forza, r = raggio });
        int x0 = Mathf.FloorToInt((p.x - raggio) / CELLA), x1 = Mathf.FloorToInt((p.x + raggio) / CELLA);
        int y0 = Mathf.FloorToInt((p.y - raggio) / CELLA), y1 = Mathf.FloorToInt((p.y + raggio) / CELLA);
        int z0 = Mathf.FloorToInt((p.z - raggio) / CELLA), z1 = Mathf.FloorToInt((p.z + raggio) / CELLA);
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
        {
            int k = Chiave(x, y, z);
            if (!celle.TryGetValue(k, out var l)) celle[k] = l = new List<int>();
            l.Add(id);
        }
    }

    // n = Vector3.zero: luce media, senza direzione
    public static Vector3 Luce(Vector3 p, Vector3 n)
    {
        Vector3 s = Vector3.zero;
        if (!celle.TryGetValue(Chiave(Mathf.FloorToInt(p.x / CELLA), Mathf.FloorToInt(p.y / CELLA), Mathf.FloorToInt(p.z / CELLA)), out var l)) return s;
        bool dir = n.sqrMagnitude > 0.1f;
        for (int i = 0; i < l.Count; i++)
        {
            var u = luci[l[i]]; Vector3 d = u.p - p; float q = d.sqrMagnitude, r2 = u.r * u.r;
            if (q >= r2) continue;
            float a = 1f - q / r2; a *= a;
            if (dir) a *= 0.22f + 0.78f * Mathf.Clamp01(Vector3.Dot(n, d) / Mathf.Sqrt(q + 0.01f));
            else a *= 0.62f;
            s += u.c * a;
        }
        return s;
    }
}

// La forma dell'Inferno: un profilo (raggio, quota) che gira attorno all'asse, increspato dal rumore, con le discese
// scavate nelle pareti. Roccia, figure, cammino e camera leggono tutti la stessa funzione Quota().
// Le coordinate di data/luoghi.json restano astratte: qui ogni cerchio riceve lo spazio che serve alla sua scena.
public static class Voragine
{
    public const float R = 104f;       // raggio della bocca
    public const float FONDO = 112f;   // profondità totale
    public const int BOLGE = 10;
    public static float RaggioBolgia(int k) { return 40.2f - 2.2f * (k - 1); }          // centro della fossa k (1..10)
    public static float QuotaArgine(float r) { return Mathf.Lerp(-97f, -90f, Mathf.InverseLerp(18.2f, 41.3f, r)); }

    public static float QuotaFossa(int k) { return QuotaArgine(RaggioBolgia(k)) - 1.75f; }

    enum Tipo { Terra, Ripiano, Muro, Letto, Ghiaccio }
    struct Punto { public float r, y; public Tipo t; public int c; public Color col; public Vector4 stile; public float ao; }
    static readonly List<Punto> profilo = new List<Punto>();
    static float[] tabQuota, tabOnda; const int NT = 4400; const float RMAX = 110f;

    // ---------- profilo ----------

    static Color colR, colM; static Vector4 stR, stM; static int cer;
    static void Tinta(int cerchio, Color ripiano, Color muro, Vector4 sr, Vector4 sm) { cer = cerchio; colR = ripiano; colM = muro; stR = sr; stM = sm; }
    static void P(float r, float y, Tipo t, float ao = 1f)
    {
        bool m = t == Tipo.Muro;
        profilo.Add(new Punto { r = r, y = y, t = t, c = cer, col = m ? colM : colR, stile = m ? stM : stR, ao = ao });
    }
    // parete: scende dall'ultimo punto fino a y1, con un piede di detriti
    static void Muro(float y1, float spessore)
    {
        var a = profilo[profilo.Count - 1]; float h = a.y - y1;
        P(a.r - 0.06f * spessore, a.y - 0.05f * h, Tipo.Muro, 0.98f);
        P(a.r - 0.26f * spessore, a.y - 0.40f * h, Tipo.Muro, 0.86f);
        P(a.r - 0.44f * spessore, a.y - 0.74f * h, Tipo.Muro, 0.68f);
        P(a.r - 0.70f * spessore, a.y - 0.93f * h, Tipo.Muro, 0.52f);
        P(a.r - spessore, y1, Tipo.Ripiano, 0.55f);
        P(a.r - spessore - 0.6f, y1, Tipo.Ripiano, 0.92f);
    }
    // letto di un fiume tra due rive
    static void Letto(float rEst, float rInt, float y, float prof)
    {
        P(rEst, y, Tipo.Ripiano); P(rEst - 0.35f, y - prof, Tipo.Letto, 0.6f); P(rInt + 0.35f, y - prof, Tipo.Letto, 0.6f); P(rInt, y, Tipo.Ripiano);
    }

    static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

    public static void Prepara()
    {
        profilo.Clear();
        // stile = suolo crepato, brace, umido, gelo
        Tinta(0, C(0.17f, 0.19f, 0.13f), C(0.38f, 0.35f, 0.32f), new Vector4(-1f, 0, 0, 0), Vector4.zero);
        P(R + 6f, 0f, Tipo.Terra); P(R + 0.8f, 0.05f, Tipo.Terra); P(R, -0.10f, Tipo.Terra);
        Tinta(0, C(0.40f, 0.37f, 0.31f), C(0.38f, 0.35f, 0.32f), new Vector4(0.55f, 0, 0, 0), Vector4.zero);
        Muro(-6f, 1.0f); P(100f, -6f, Tipo.Ripiano);
        Muro(-10f, 0.8f); Letto(98.3f, 95.5f, -10f, 1.1f); P(94f, -10f, Tipo.Ripiano);
        Tinta(1, C(0.21f, 0.26f, 0.15f), C(0.35f, 0.36f, 0.38f), new Vector4(-1f, 0, 0, 0), Vector4.zero);
        Muro(-17f, 1.0f); P(87f, -17f, Tipo.Ripiano);
        Tinta(2, C(0.34f, 0.31f, 0.34f), C(0.33f, 0.30f, 0.34f), new Vector4(0.35f, 0, 0, 0), Vector4.zero);
        Muro(-27f, 1.1f); P(81f, -27f, Tipo.Ripiano);
        Tinta(3, C(0.24f, 0.22f, 0.16f), C(0.31f, 0.30f, 0.25f), new Vector4(0.75f, 0, 0.9f, 0), new Vector4(0, 0, 0.35f, 0));
        Muro(-36f, 1.1f); P(75f, -36f, Tipo.Ripiano);
        Tinta(4, C(0.44f, 0.37f, 0.26f), C(0.38f, 0.33f, 0.26f), new Vector4(0.65f, 0, 0, 0), Vector4.zero);
        Muro(-44f, 1.0f); P(69.5f, -44f, Tipo.Ripiano);
        Tinta(5, C(0.21f, 0.22f, 0.18f), C(0.28f, 0.30f, 0.28f), new Vector4(0.55f, 0, 0.8f, 0), new Vector4(0, 0, 0.45f, 0));
        Muro(-52f, 0.9f); Letto(67.9f, 64.3f, -52f, 1.0f); P(62.4f, -52f, Tipo.Ripiano);
        Tinta(6, C(0.30f, 0.23f, 0.19f), C(0.33f, 0.24f, 0.20f), new Vector4(1f, 0.55f, 0, 0), new Vector4(0, 0.16f, 0, 0));
        Muro(-55f, 0.6f); P(57.2f, -55f, Tipo.Ripiano);
        Tinta(7, C(0.36f, 0.22f, 0.17f), C(0.38f, 0.21f, 0.16f), new Vector4(0.7f, 0.10f, 0.1f, 0), new Vector4(0, 0.10f, 0, 0));
        Muro(-64f, 1.0f); Letto(55.0f, 53.0f, -64f, 0.9f); P(51.6f, -64f, Tipo.Ripiano);
        Tinta(7, C(0.24f, 0.21f, 0.17f), C(0.32f, 0.23f, 0.18f), new Vector4(0.5f, 0, 0, 0), Vector4.zero);
        Muro(-66.5f, 0.6f); P(47f, -66.5f, Tipo.Ripiano);
        Tinta(7, C(0.60f, 0.44f, 0.27f), C(0.40f, 0.25f, 0.18f), new Vector4(0.45f, 0.22f, 0, 0), new Vector4(0, 0.06f, 0, 0));
        Muro(-68.5f, 0.5f); P(43f, -68.5f, Tipo.Ripiano);
        // Malebolge: «tutto di pietra di color ferrigno»
        Tinta(8, C(0.31f, 0.30f, 0.31f), C(0.31f, 0.29f, 0.30f), new Vector4(0.45f, 0, 0, 0), Vector4.zero);
        Muro(-90f, 0.9f);
        for (int k = 1; k <= BOLGE; k++)
        {
            float rc = RaggioBolgia(k), ya = QuotaArgine(rc + 0.95f), yb = QuotaArgine(rc - 0.95f), yf = QuotaFossa(k);
            colR = colM = COL_BOLGE[k - 1]; stR = STILE_BOLGE[k - 1]; stM = new Vector4(0, STILE_BOLGE[k - 1].y * 0.4f, 0, 0);
            var ferro = C(0.31f, 0.30f, 0.31f); var tc = colR; colR = ferro; var ts = stR; stR = new Vector4(0.45f, 0, 0, 0);
            P(rc + 0.86f, ya, Tipo.Ripiano, 1f); colR = tc; stR = ts;
            P(rc + 0.72f, ya - 0.7f, Tipo.Muro, 0.75f); P(rc + 0.56f, yf, Tipo.Ripiano, 0.55f); P(rc, yf - 0.05f, Tipo.Ripiano, 0.62f); P(rc - 0.56f, yf, Tipo.Ripiano, 0.55f);
            P(rc - 0.72f, yb - 0.7f, Tipo.Muro, 0.75f); colR = ferro; stR = new Vector4(0.45f, 0, 0, 0); P(rc - 0.86f, yb, Tipo.Ripiano, 1f);
        }
        Tinta(9, C(0.36f, 0.37f, 0.41f), C(0.30f, 0.33f, 0.38f), new Vector4(0.45f, 0, 0, 0), new Vector4(0, 0, 0.1f, 0.10f));
        P(18.2f, -97f, Tipo.Ripiano);
        Tinta(9, C(0.40f, 0.50f, 0.58f), C(0.34f, 0.39f, 0.46f), new Vector4(1f, 0, 0.5f, 1f), new Vector4(0, 0, 0.3f, 0.35f));
        Muro(-110f, 1.1f);
        P(12f, -110.4f, Tipo.Ghiaccio); P(6f, -110.8f, Tipo.Ghiaccio); P(0f, -111f, Tipo.Ghiaccio);

        // tabelle per leggere in fretta la quota e quanto il bordo ondeggia
        tabQuota = new float[NT + 1]; tabOnda = new float[NT + 1];
        int j = profilo.Count - 1;
        for (int i = 0; i <= NT; i++)
        {
            float r = RMAX * i / NT;
            while (j > 0 && profilo[j - 1].r <= r) j--;
            var a = profilo[Mathf.Max(j - 1, 0)]; var b = profilo[j];
            tabQuota[i] = r >= profilo[0].r ? 0f : Mathf.Lerp(b.y, a.y, a.r > b.r ? (r - b.r) / (a.r - b.r) : 0f);
            tabOnda[i] = r > 102.8f ? Mathf.Lerp(0.45f, 1.7f, Mathf.InverseLerp(102.8f, 104f, r)) : r > 98.6f ? 0.45f : r > 44f ? 0.75f : r > 41f ? Mathf.Lerp(0.22f, 0.75f, (r - 41f) / 3f) : r > 18.5f ? 0.22f : r > 14f ? 0.35f : 0.1f;
        }
        discese.Clear();
        // le discese tra un cerchio e l'altro: angolo e raggio di partenza e di arrivo
        Discesa(19.5f, 104.8f, 25.5f, 101.9f); Discesa(26.5f, 101.3f, 30.2f, 98.85f); Discesa(36.6f, 94.8f, 43.5f, 90.7f); Discesa(54f, 88.0f, 66f, 83.7f);
        Discesa(72f, 82.0f, 82.5f, 77.8f); Discesa(93f, 75.9f, 103f, 72.1f); Discesa(111f, 70.4f, 122f, 68.35f); Discesa(140.6f, 63.4f, 141.6f, 60.6f);
        Discesa(152f, 58.0f, 164f, 55.8f); Discesa(171f, 52.2f, 175.6f, 50.2f); Discesa(181f, 47.9f, 185f, 45.9f);
    }

    public static readonly Color[] COL_BOLGE =
    {
        C(0.36f,0.31f,0.28f), C(0.27f,0.22f,0.12f), C(0.38f,0.36f,0.35f), C(0.31f,0.32f,0.35f), C(0.17f,0.15f,0.15f),
        C(0.38f,0.34f,0.26f), C(0.27f,0.30f,0.21f), C(0.27f,0.21f,0.18f), C(0.38f,0.22f,0.20f), C(0.32f,0.32f,0.23f)
    };
    static readonly Vector4[] STILE_BOLGE =
    {
        new Vector4(0.5f,0,0,0), new Vector4(0.7f,0,0.7f,0), new Vector4(0.3f,0.10f,0,0), new Vector4(0.4f,0,0.2f,0), new Vector4(0.4f,0.25f,0.8f,0),
        new Vector4(0.4f,0,0,0), new Vector4(0.8f,0,0.1f,0), new Vector4(0.9f,0.50f,0,0), new Vector4(0.6f,0,0.5f,0), new Vector4(0.8f,0,0.3f,0)
    };

    // ---------- quota ----------

    static float Tab(float[] t, float r) { float x = Mathf.Clamp(r / RMAX * NT, 0f, NT - 0.001f); int i = (int)x; return t[i] + (t[i + 1] - t[i]) * (x - i); }

    // il ripiano liscio, senza increspature né discese
    public static float QuotaLiscia(float r) { return Tab(tabQuota, r); }

    static float Onda(float x, float z, float r)
    {
        float a = Tab(tabOnda, r);
        return a * (Rumore.N(x * 0.085f, 3.3f, z * 0.085f) * 1.15f + Rumore.N(x * 0.24f, 9.1f, z * 0.24f) * 0.42f);
    }

    // il profilo è pensato su cerchi perfetti; qui il raggio vero del punto, con il bordo increspato
    public static float Vero(float gradi, float r) { float a = gradi * Mathf.Deg2Rad; return r > R + 2f || r < 0.5f ? r : r - Onda(Mathf.Cos(a) * r, Mathf.Sin(a) * r, r); }

    static float Gobbe(float x, float z, float r)
    {
        if (r > R + 1f)
        {   // colline basse attorno alla voragine
            float f = Mathf.SmoothStep(0f, 1f, (r - R - 1f) / 60f);
            return f * (Rumore.Fbm(x * 0.014f, 1.7f, z * 0.014f, 4) * 11f + 1.0f) + Rumore.N(x * 0.13f, 4f, z * 0.13f) * 0.35f * Mathf.Clamp01((r - R) / 6f);
        }
        float k = r < 17.5f ? 0.35f : r < 41.5f ? 0.45f : 1f;
        return k * (Rumore.N(x * 0.33f, 5f, z * 0.33f) * 0.14f + Rumore.N(x * 0.9f, 2f, z * 0.9f) * 0.05f);
    }

    class Rampa { public Vector2[] p; public float[] y; public float x0, x1, z0, z1; }
    static readonly List<Rampa> discese = new List<Rampa>();
    const float MEZZA = 0.80f;   // mezza larghezza del sentiero scavato

    static void Discesa(float a0, float r0, float a1, float r1)
    {
        float lung = Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * (r0 + r1) * 0.5f + Mathf.Abs(r1 - r0);
        int n = Mathf.Max(4, Mathf.CeilToInt(lung / 0.6f));
        var d = new Rampa { p = new Vector2[n + 1], y = new float[n + 1], x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f };
        float y0 = QuotaLiscia(r0 >= R ? R + 1f : r0), y1 = QuotaLiscia(r1);
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, g = Mathf.Lerp(a0, a1, t), a = g * Mathf.Deg2Rad, r = Vero(g, Mathf.Lerp(r0, r1, t));
            d.p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            d.y[i] = Mathf.Lerp(y0, y1, t * 0.6f + 0.4f * t * t * (3f - 2f * t));
            d.x0 = Mathf.Min(d.x0, d.p[i].x - 2.5f); d.x1 = Mathf.Max(d.x1, d.p[i].x + 2.5f); d.z0 = Mathf.Min(d.z0, d.p[i].y - 2.5f); d.z1 = Mathf.Max(d.z1, d.p[i].y + 2.5f);
        }
        discese.Add(d);
    }

    // quanto il punto sta su una discesa (0..1) e a che quota
    static float SuDiscesa(float x, float z, out float y)
    {
        y = 0f;
        for (int k = 0; k < discese.Count; k++)
        {
            var d = discese[k]; if (x < d.x0 || x > d.x1 || z < d.z0 || z > d.z1) continue;
            float best = 1e9f, by = 0f; var q = new Vector2(x, z);
            for (int i = 0; i < d.p.Length - 1; i++)
            {
                Vector2 ab = d.p[i + 1] - d.p[i]; float t = Mathf.Clamp01(Vector2.Dot(q - d.p[i], ab) / ab.sqrMagnitude);
                float s = (d.p[i] + ab * t - q).sqrMagnitude; if (s < best) { best = s; by = Mathf.Lerp(d.y[i], d.y[i + 1], t); }
            }
            float m = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Sqrt(best) - MEZZA) / 0.75f);
            if (m > 0.001f) { y = by; return m; }
        }
        return 0f;
    }

    // 1 sulle discese e subito accanto, 0 da tre passi in poi: lì la parete resta liscia
    static float VicinoDiscesa(float x, float z)
    {
        float m = 0f; var q = new Vector2(x, z);
        foreach (var d in discese)
        {
            if (x < d.x0 - 1.5f || x > d.x1 + 1.5f || z < d.z0 - 1.5f || z > d.z1 + 1.5f) continue;
            for (int i = 0; i < d.p.Length; i++) m = Mathf.Max(m, 1f - Mathf.SmoothStep(0f, 1f, ((d.p[i] - q).magnitude - 1.3f) / 2.4f));
        }
        return m;
    }

    public static float Quota(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        float y = (r > RMAX - 2f ? 0f : QuotaLiscia(r + Onda(x, z, r))) + Gobbe(x, z, r);
        float m = SuDiscesa(x, z, out float yd);
        return m > 0f ? Mathf.Lerp(y, yd, m) : y;
    }
    public static float Quota(Vector3 p) { return Quota(p.x, p.z); }

    // il cerchio (0 = Antinferno, -1 = fuori) a cui appartiene una quota
    public static int Cerchio(float y)
    { return y > -2f ? -1 : y > -12f ? 0 : y > -19f ? 1 : y > -29f ? 2 : y > -38f ? 3 : y > -46f ? 4 : y > -53.6f ? 5 : y > -57f ? 6 : y > -72f ? 7 : y > -99f ? 8 : 9; }

    public static Vector3 Polare(float gradi, float r, float y) { float a = gradi * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
    public static Vector3 ATerra(float gradi, float r, float sopra = 0f) { var p = Polare(gradi, Vero(gradi, r), 0f); p.y = Quota(p.x, p.z) + sopra; return p; }

    // vero se tra i due punti c'è la roccia
    public static bool Coperto(Vector3 da, Vector3 a)
    {
        float l = Vector3.Distance(da, a); int n = Mathf.Clamp((int)(l / 1.6f), 8, 60);
        for (int i = 1; i < n; i++)
        {
            var p = Vector3.Lerp(a, da, (i + 0.0f) / n);
            float r2 = p.x * p.x + p.z * p.z; if (p.y > 14f) return false;
            float r = Mathf.Sqrt(r2); if (r < RMAX - 3f && p.y > QuotaLiscia(Mathf.Min(r + 1.6f, RMAX - 3f)) + 0.6f) continue;   // ben sopra: inutile il conto preciso
            if (p.y < Quota(p.x, p.z) - 0.05f) return true;
        }
        return false;
    }

    // ---------- mesh ----------

    // colore, stile e ombra nel punto s del profilo
    static Vector3 Forma(float ang, Punto p, float muro, out float r)
    {
        // il bordo ondeggia: il punto del profilo si sposta di quanto Quota() si aspetta
        float cx = Mathf.Cos(ang), cz = Mathf.Sin(ang);
        r = p.r - Onda(cx * p.r, cz * p.r, p.r); if (p.r < 0.01f) r = 0f;
        float x = cx * r, z = cz * r, y = p.y + Gobbe(x, z, r) * (1f - muro);
        if (muro > 0f)
        {   // rocce sporgenti e banchi quasi orizzontali, solo sulle pareti
            float n = Rumore.Creste(x * 0.13f, y * 0.10f, z * 0.13f, 4) - 0.55f, s = Rumore.N(x * 0.05f, y * 0.75f, z * 0.05f) * 0.55f + Rumore.N(x * 0.5f, y * 0.6f, z * 0.5f) * 0.35f;
            float am = p.r < 42f && p.y > -98f ? 0.10f : 1f;
            float d = (n * 1.5f + s) * muro * am * (1f - VicinoDiscesa(x, z)); r = Mathf.Max(0f, r - d); x = cx * r; z = cz * r;
        }
        float m = SuDiscesa(x, z, out float yd); if (m > 0f) y = Mathf.Lerp(y, yd, m);
        return new Vector3(x, y, z);
    }

    class Anello { public Punto p; public float muro; public bool spigolo; }

    static List<Anello> Anelli(float rDa, float rA, float passoRip, float passoMuro)
    {
        var l = new List<Anello>();
        for (int i = 0; i < profilo.Count - 1; i++)
        {
            var a = profilo[i]; var b = profilo[i + 1];
            if (a.r > rDa + 0.001f || b.r < rA - 0.001f) continue;
            bool mu = a.t == Tipo.Muro || b.t == Tipo.Muro; float alt = Mathf.Abs(a.y - b.y);
            float lung = Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + alt * alt); int n = Mathf.Max(1, Mathf.CeilToInt(lung / (mu ? passoMuro : passoRip)));
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)n; var q = a; q.r = Mathf.Lerp(a.r, b.r, t); q.y = Mathf.Lerp(a.y, b.y, t);
                q.col = Color.Lerp(a.col, b.col, t); q.stile = Vector4.Lerp(a.stile, b.stile, t); q.ao = Mathf.Lerp(a.ao, b.ao, t);
                float ma = a.t == Tipo.Muro ? 1f : 0f, mb = b.t == Tipo.Muro ? 1f : 0f;
                l.Add(new Anello { p = q, muro = Mathf.Lerp(ma, mb, t), spigolo = k == 0 });
            }
            if (i == profilo.Count - 2 || profilo[i + 1].r <= rA + 0.001f) { l.Add(new Anello { p = b, muro = b.t == Tipo.Muro ? 1f : 0f }); break; }
        }
        return l;
    }

    // una fascia della voragine divisa in spicchi (così quelli fuori dalla vista non si disegnano)
    static void Fascia(Transform padre, Material mat, string nome, List<Anello> an, int segmenti, int spicchi)
    {
        int na = an.Count, ns = segmenti; float verso = an[0].p.r > an[na - 1].p.r ? 1f : -1f;      // il profilo può andare verso l'asse o verso l'orizzonte: le normali guardano sempre in su
        var pos = new Vector3[na * ns]; var nor = new Vector3[na * ns];
        for (int s = 0; s < ns; s++)
        {
            float ang = s / (float)ns * Mathf.PI * 2f;
            for (int i = 0; i < na; i++) pos[i * ns + s] = Forma(ang, an[i].p, an[i].muro, out _);
        }
        for (int i = 0; i < na; i++)
            for (int s = 0; s < ns; s++)
            {
                Vector3 u = pos[i * ns + (s + 1) % ns] - pos[i * ns + (s + ns - 1) % ns];
                Vector3 v = pos[Mathf.Min(i + 1, na - 1) * ns + s] - pos[Mathf.Max(i - 1, 0) * ns + s];
                var n = Vector3.Cross(v, u); n = n.sqrMagnitude > 1e-10f ? n.normalized * verso : Vector3.up;
                nor[i * ns + s] = n;
            }
        int per = ns / spicchi;
        for (int q = 0; q < spicchi; q++)
        {
            int w = per + 1; var vv = new Vector3[na * w]; var nn = new Vector3[na * w]; var cc = new Color32[na * w]; var l0 = new Vector4[na * w]; var l1 = new Vector4[na * w];
            for (int i = 0; i < na; i++)
                for (int s = 0; s < w; s++)
                {
                    int g = i * ns + (q * per + s) % ns, k = i * w + s; var p = pos[g]; var n = nor[g]; var a = an[i];
                    vv[k] = p; nn[k] = n;
                    float mac = Rumore.N(p.x * 0.06f, p.y * 0.09f, p.z * 0.06f), mi = Rumore.N(p.x * 0.4f, p.y * 0.5f, p.z * 0.4f);
                    var tinta = a.p.t == Tipo.Terra && p.y < -0.3f ? Color.Lerp(a.p.col, C(0.38f, 0.35f, 0.32f), Mathf.Clamp01(-p.y - 0.3f)) : a.p.col;      // dove la discesa taglia l'orlo si vede la roccia
                    var st = a.p.stile; if (st.x < 0f && a.p.y < -1f && n.y < 0.74f) { float ri = Mathf.Clamp01((0.74f - n.y) / 0.25f); tinta = Color.Lerp(tinta, C(0.35f, 0.35f, 0.34f), ri); st.x *= 1f - ri; }      // sul ripido niente erba
                    Color c = tinta * (1f + 0.26f * mac + 0.12f * mi); c.a = Mathf.Clamp01(a.p.ao + 0.1f * mi);
                    cc[k] = c;
                    Vector3 f = LuciFisse.Luce(p + n * 0.25f, n); l0[k] = new Vector4(f.x, f.y, f.z, (Mathf.Sin(p.x * 0.31f) + Mathf.Cos(p.z * 0.27f)) * 0.5f);
                    st.y *= Mathf.Clamp01(0.62f + 1.3f * Rumore.N(p.x * 0.11f + 5f, p.y * 0.1f, p.z * 0.11f)); l1[k] = st;
                }
            var tri = new int[(na - 1) * per * 6]; int t = 0;
            for (int i = na - 2; i >= 0; i--)      // dall'asse verso l'esterno: guardando la parete, prima il vicino e poi il lontano
                for (int s = 0; s < per; s++)
                { int k = i * w + s; tri[t++] = k; tri[t++] = k + 1; tri[t++] = k + w; tri[t++] = k + 1; tri[t++] = k + w + 1; tri[t++] = k + w; }
            var liv = new Renderer[3];
            for (int l = 0; l < 3; l++)
            {
                var m = new Mesh { name = nome, indexFormat = vv.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                if (l == 0) { m.vertices = vv; m.normals = nn; m.colors32 = cc; m.SetUVs(0, l0); m.SetUVs(1, l1); m.triangles = tri; }
                else
                {
                    var x = Rada(an, per, l == 1 ? 2 : 4); var mappa = new int[vv.Length]; var usati = new List<int>(); for (int i = 0; i < x.Count; i++) { int k = x[i]; if (mappa[k] == 0) { usati.Add(k); mappa[k] = usati.Count; } x[i] = mappa[k] - 1; }
                    System.Func<Vector4[], Vector4[]> qua = o => { var z = new Vector4[usati.Count]; for (int i = 0; i < z.Length; i++) z[i] = o[usati[i]]; return z; }; var v3 = new Vector3[usati.Count]; var n3 = new Vector3[usati.Count]; var c3 = new Color32[usati.Count];
                    for (int i = 0; i < usati.Count; i++) { int k = usati[i]; v3[i] = vv[k]; n3[i] = nn[k]; c3[i] = cc[k]; } m.vertices = v3; m.normals = n3; m.colors32 = c3; m.SetUVs(0, qua(l0)); m.SetUVs(1, qua(l1)); m.SetTriangles(x, 0);
                }
                m.RecalculateBounds(); m.UploadMeshData(true);
                var go = new GameObject(nome + " " + q + (l == 0 ? "" : " livello " + l)); go.transform.SetParent(padre, false);
                go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; liv[l] = mr;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            }
            Livelli.Aggiungi(liv, 36f, 92f, false);
        }
    }

    // la stessa maglia più rada: un anello e uno spicchio ogni «salto». Restano tutti gli spigoli del profilo (orli, cenge, argini)
    // e i bordi del pezzo restano fitti, così due pezzi vicini a livelli diversi combaciano senza fessure
    static List<int> Rada(List<Anello> an, int per, int salto)
    {
        int na = an.Count, w = per + 1; var t = new List<int>(); var file = new List<int> { 0 }; var giro = new List<int>();
        for (int i = 1, u = 0; i < na; i++) if (i == na - 1 || an[i].spigolo || i - u >= salto) { file.Add(i); u = i; }
        for (int f = file.Count - 2; f >= 0; f--) for (int s = 0; s < per; s += salto)
        {
            int i0 = file[f], i1 = file[f + 1], s1 = Mathf.Min(s + salto, per); giro.Clear();
            int su = i0 == 0 ? 1 : s1 - s, giu = i1 == na - 1 ? 1 : s1 - s, sx = s == 0 ? 1 : i1 - i0, dx = s1 == per ? 1 : i1 - i0;
            for (int x = s; x < s1; x += su) giro.Add(i0 * w + x); for (int i = i0; i < i1; i += dx) giro.Add(i * w + s1);
            for (int x = s1; x > s; x -= giu) giro.Add(i1 * w + x); for (int i = i1; i > i0; i -= sx) giro.Add(i * w + s);
            if (giro.Count == 4) { t.Add(giro[0]); t.Add(giro[1]); t.Add(giro[3]); t.Add(giro[1]); t.Add(giro[2]); t.Add(giro[3]); continue; }
            int c = (i0 + i1) / 2 * w + (s + s1) / 2;      // un bordo fitto: ventaglio dal centro
            for (int k = 0; k < giro.Count; k++) { int a = giro[k], b = giro[(k + 1) % giro.Count]; if (a != c && b != c) { t.Add(a); t.Add(b); t.Add(c); } }
        }
        return t;
    }

    // la stessa roccia per una parte della scena: prima si disegna ciò che di solito sta davanti, così il resto, coperto, non si calcola
    public static Material Copia(Material m, int coda, bool fuori)
    { var c = new Material(m) { renderQueue = 2000 + coda }; if (fuori) c.EnableKeyword("FUORI"); else c.DisableKeyword("FUORI"); return c; }

    public static Material MaterialeRoccia()
    {
        var m = new Material(Resources.Load<Shader>("Inferno/Roccia"));
        m.SetTexture("_Roccia", Resources.Load<Texture2D>("Modelli/Terra/Roccia")); m.SetTexture("_Suolo", Resources.Load<Texture2D>("Modelli/Terra/Suolo")); m.EnableKeyword("FUORI");
        return m;
    }

    // a pezzi, un pezzo per fotogramma: la pagina non resta bloccata
    public static IEnumerator<string> Costruisci(Transform padre, Material mat, bool leggero)
    {
        var radice = new GameObject("Voragine").transform; radice.SetParent(padre, false);
        float k = leggero ? 1.7f : 1f;
        Fascia(radice, Copia(mat, 5, true), "Cerchi alti", Anelli(R + 6f, 75f, 0.80f * k, 0.95f * k), leggero ? 384 : 768, 8); yield return "Scavo i primi cerchi…";
        Fascia(radice, Copia(mat, 4, false), "Dite", Anelli(75f, 43f, 0.70f * k, 0.90f * k), leggero ? 320 : 640, 8); yield return "Innalzo le mura di Dite…";
        Fascia(radice, Copia(mat, 3, false), "Malebolge", Anelli(43f, 18.2f, 0.40f * k, 0.80f * k), leggero ? 256 : 448, 8); yield return "Scavo le dieci bolge…";
        Fascia(radice, Copia(mat, 2, false), "Cocito", Anelli(18.2f, 0f, 0.70f * k, 0.80f * k), leggero ? 128 : 224, 4); yield return "Gelo il lago di Cocito…";

        // la terra attorno, fino all'orizzonte
        Tinta(0, C(0.17f, 0.19f, 0.13f), C(0.2f, 0.2f, 0.2f), new Vector4(-1f, 0, 0, 0), Vector4.zero);
        var an = new List<Anello>(); float rr = R + 6f, passo = 1.6f * k;
        while (rr < 760f) { an.Add(new Anello { p = new Punto { r = rr, y = 0f, col = colR, stile = stR, ao = 1f } }); rr += passo; passo *= 1.11f; }
        Fascia(radice, Copia(mat, 6, true), "Selva", an, leggero ? 192 : 384, 8);
        yield return "Pianto la selva oscura…";
    }

    // striscia d'acqua ad anello (o ad arco) tra due raggi
    public static Mesh Fluido(float rEst, float rInt, float y, float a0, float a1, int segmenti, int file)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>();
        float rm = (rEst + rInt) * 0.5f, giro = (a1 - a0) * Mathf.Deg2Rad * rm; if (a1 - a0 > 359f) giro = Mathf.Round(giro / 100f) * 100f;   // le onde si chiudono senza cucitura
        for (int s = 0; s <= segmenti; s++)
        {
            float f = s / (float)segmenti, a = Mathf.Lerp(a0, a1, f);
            for (int i = 0; i <= file; i++)
            {
                float g = i / (float)file, r = Mathf.Lerp(rEst, rInt, g); var p = Polare(a, r, 0f); r -= Onda(p.x, p.z, r); p = Polare(a, r, y);
                v.Add(p); n.Add(Vector3.up); u.Add(new Vector2(f * giro, (r - rm))); c.Add(new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(1f - Mathf.Abs(g - 0.5f) * 2f))));
            }
        }
        int w = file + 1;
        for (int s = 0; s < segmenti; s++) for (int i = 0; i < file; i++) { int k = s * w + i; t.Add(k); t.Add(k + 1); t.Add(k + w); t.Add(k + 1); t.Add(k + w + 1); t.Add(k + w); }
        var m = new Mesh { name = "Fluido" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }
}

// Il cammino dei due poeti: una spezzata fitta che poggia sul terreno (o sull'acqua, sui ponti, in groppa a Gerione) e le tappe lungo di essa.
public class Cammino
{
    public readonly List<Vector3> punti = new List<Vector3>();
    public readonly List<float> dist = new List<float>();
    public readonly List<float> passo = new List<float>();        // quanto si va veloci in quel punto (1 = a piedi)
    public readonly Dictionary<string, float> tappe = new Dictionary<string, float>();
    public float InizioVoragine, InizioVolo = -1f, FineVolo = -1f;
    public float Lunghezza { get { return dist.Count > 0 ? dist[dist.Count - 1] : 0f; } }
    float a, r;

    void Punto(Vector3 p, float v = 1f)
    {
        float d = punti.Count == 0 ? 0f : dist[dist.Count - 1] + Vector3.Distance(p, punti[punti.Count - 1]);
        if (punti.Count > 0 && Vector3.Distance(p, punti[punti.Count - 1]) < 0.02f) return;
        punti.Add(p); dist.Add(d); passo.Add(v);
    }
    public void Tappa(string id) { tappe[id] = Lunghezza; }
    public readonly Dictionary<string, float> segni = new Dictionary<string, float>();     // inizio e fine dei tratti in barca o in volo
    void Segna(string id) { segni[id] = Lunghezza; }

    void Da(float ang, float rag) { a = ang; r = rag; Punto(Voragine.ATerra(a, r, 0.03f)); }
    // a terra, cambiando insieme angolo e raggio; 'y' fissa = in barca
    void Va(float ang, float rag, float? y = null, float v = 1f)
    {
        float l = Mathf.Abs(ang - a) * Mathf.Deg2Rad * (r + rag) * 0.5f + Mathf.Abs(rag - r); int n = Mathf.Max(2, Mathf.CeilToInt(l / 0.45f));
        for (int i = 1; i <= n; i++)
        {
            float t = i / (float)n, aa = Mathf.Lerp(a, ang, t), rr = Mathf.Lerp(r, rag, t);
            Punto(y.HasValue ? Voragine.Polare(aa, Voragine.Vero(aa, rr), y.Value) : Voragine.ATerra(aa, rr, 0.03f), v);
        }
        a = ang; r = rag;
    }

    public static float AngoloPonte(int k) { return 205f + 5f * (k - 1); }

    public void Traccia(Vector3 selva, Vector3 colle, Vector3 bocca)
    {
        // fuori: dalla selva al colle in linea retta, poi alla bocca della caverna
        Retta(selva, colle, "selva-oscura", "colle"); Retta(colle, bocca, null, "porta-inferno");
        Vector3 orlo = Voragine.ATerra(19.5f, 104.9f, 0.03f), da = punti[punti.Count - 1];
        for (int i = 1; i <= 20; i++) { var p = Vector3.Lerp(da, orlo, i / 20f); p.y = Voragine.Quota(p) + 0.03f; Punto(p); }
        InizioVoragine = Lunghezza; a = 19.5f; r = 104.9f;
        Va(25.5f, 101.9f); Tappa("vestibolo"); Va(26.5f, 101.3f); Va(30.2f, 98.85f); Tappa("acheronte");
        Va(31.3f, 97.7f, -10.10f, 0.8f); Segna("caronte-da"); Va(35.5f, 96.0f, -10.10f, 0.8f); Segna("caronte-a"); Va(36.6f, 94.8f);
        Va(43.5f, 90.7f); Tappa("cerchio-1"); Va(47f, 88.6f); Va(52f, 88.3f); Tappa("nobile-castello"); Va(54f, 88.0f);
        Va(66f, 83.7f); Va(68f, 83.4f); Tappa("cerchio-2"); Va(72f, 82.0f);
        Va(82.5f, 77.8f); Va(85f, 77.4f); Tappa("cerchio-3"); Va(93f, 75.9f);
        Va(103f, 72.1f); Va(106f, 70.9f); Tappa("cerchio-4"); Va(111f, 70.4f);
        Va(122f, 68.35f); Va(124f, 68.3f); Tappa("cerchio-5"); Va(126f, 67.0f, -52.08f, 1.1f); Segna("flegias-da"); Va(137f, 65.1f, -52.08f, 1.1f); Segna("flegias-a"); Va(139.6f, 63.6f); Tappa("citta-di-dite");
        Va(140.6f, 63.4f); Va(141.6f, 60.6f); Va(144f, 59.4f); Va(149f, 59.2f); Tappa("cerchio-6"); Va(152f, 58.0f);
        Va(158.5f, 56.81f); Tappa("cerchio-7"); Va(164f, 55.8f); Va(165.3f, 55.6f); Tappa("girone-7-1"); Va(166.5f, 54.6f, -64.1f); Va(169.5f, 53.2f, -64.1f); Va(171f, 52.2f);
        Va(175.6f, 50.2f); Va(177f, 49.3f); Tappa("girone-7-2"); Va(181f, 47.9f); Va(185f, 45.9f); Va(187f, 45.0f); Tappa("girone-7-3"); Va(191f, 43.6f); Tappa("burrato");
        // in groppa a Gerione: un giro largo nel vuoto del burrato, «rota e discende»
        InizioVolo = Lunghezza; Segna("gerione-da"); Vector3 p0 = punti[punti.Count - 1], p1 = Voragine.ATerra(202f, 41.9f, 0.03f);
        for (int i = 1; i <= 220; i++)
        {
            float t = i / 220f, e = Mathf.SmoothStep(0f, 1f, t), ang = 191f + 371f * t;
            float rr = Mathf.Lerp(43.6f, 41.9f, t) - 11f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.0f)) * (1f - 0.25f * t);
            Punto(Voragine.Polare(ang, rr, Mathf.Lerp(p0.y, p1.y, e) + 1.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 6f)) * (t < 0.17f ? 1f : 0f)), 1f + 1.1f * Mathf.Sin(Mathf.PI * t));
        }
        FineVolo = Lunghezza; Segna("gerione-a"); a = 202f; r = 41.9f; Tappa("cerchio-8");
        // Malebolge: di ponte in ponte, e lungo l'argine fino al ponte dopo
        for (int k = 1; k <= Voragine.BOLGE; k++)
        {
            float ap = AngoloPonte(k), rc = Voragine.RaggioBolgia(k);
            Va(ap, rc + 1.10f);
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f, rr = rc + 1.10f - 2.20f * t; Punto(Voragine.Polare(ap, rr, AltezzaPonte(k, t) + 0.05f));
                if (i == 6) Tappa("bolgia-" + k);
            }
            a = ap; r = rc - 1.10f;
        }
        Va(257f, 18.95f); Va(260f, 18.7f); Tappa("pozzo-giganti");
        // Anteo li posa sul fondo
        Vector3 g0 = Voragine.ATerra(262.5f, 18.45f, 0.03f), g1 = Voragine.ATerra(268f, 15.7f, 0.03f); Punto(g0);
        for (int i = 1; i <= 26; i++)
        {
            float t = i / 26f; var p = Vector3.Lerp(g0, g1, t); var f = new Vector3(-g0.x, 0, -g0.z).normalized;
            p += f * 1.5f * Mathf.Sin(Mathf.PI * t); p.y = Mathf.Lerp(g0.y, g1.y, Mathf.SmoothStep(0f, 1f, t)) + 0.9f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 3f)) * (t < 0.34f ? 1f : 0f); Punto(p, 0.8f);
        }
        a = 268f; r = 15.7f; Tappa("cerchio-9");
        Va(276f, 14.7f); Tappa("caina"); Va(287f, 12.8f); Tappa("antenora"); Va(297f, 11.1f); Tappa("tolomea"); Va(306f, 9.6f); Tappa("giudecca"); Va(315f, 8.7f); Tappa("lucifero");
        Va(338f, 8.0f); Va(352f, 7.5f); Tappa("natural-burella");
    }

    public static float AltezzaPonte(int k, float t)
    {
        float rc = Voragine.RaggioBolgia(k), y0 = Voragine.QuotaArgine(rc + 1.1f), y1 = Voragine.QuotaArgine(rc - 1.1f);
        return Mathf.Lerp(y0, y1, t) + 0.10f + 0.42f * Mathf.Sin(Mathf.PI * t);
    }

    void Retta(Vector3 da, Vector3 fino, string idDa, string idA)
    {
        int n = Mathf.CeilToInt(Vector3.Distance(da, fino) / 1.2f);
        for (int i = 0; i <= n; i++)
        {
            var p = Vector3.Lerp(da, fino, i / (float)n); float rr = new Vector2(p.x, p.z).magnitude;
            p.y = (rr < Voragine.R + 1.5f ? 0.05f : Voragine.Quota(p)) + 0.03f; Punto(p, 1.5f);      // sopra il coperchio il suolo è a quota zero
            if (i == 0 && idDa != null) Tappa(idDa);
        }
        if (idA != null) Tappa(idA);
    }

    int ultimo;
    int Indice(float d)
    {
        if (ultimo >= dist.Count - 1 || dist[ultimo] > d) ultimo = 0;
        if (d - dist[ultimo] > 30f) { int lo = 0, hi = dist.Count - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (dist[m] <= d) lo = m; else hi = m; } ultimo = lo; }
        while (ultimo < dist.Count - 2 && dist[ultimo + 1] < d) ultimo++;
        return ultimo;
    }
    public Vector3 A(float d)
    {
        if (punti.Count == 0) return Vector3.zero; d = Mathf.Clamp(d, 0f, Lunghezza); int i = Indice(d);
        return Vector3.Lerp(punti[i], punti[i + 1], Mathf.InverseLerp(dist[i], dist[i + 1], d));
    }
    public float Passo(float d) { return punti.Count == 0 ? 1f : passo[Mathf.Min(Indice(Mathf.Clamp(d, 0f, Lunghezza)) + 1, passo.Count - 1)]; }
    public Vector3 Direzione(float d) { var v = A(d + 0.6f) - A(d - 0.6f); return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

    public float Distanza(Vector3 p) { float b = 1e9f; for (int i = 0; i < punti.Count; i += 4) { float q = (punti[i] - p).sqrMagnitude; if (q < b) b = q; } return Mathf.Sqrt(b); }

    // distanza (in pianta e in quota) dal cammino: le figure non ci si mettono sopra
    readonly Dictionary<long, List<int>> griglia = new Dictionary<long, List<int>>();
    static long K(float x, float y, float z) { return ((long)Mathf.FloorToInt(x / 4f) + 1000) * 4000000L + ((long)Mathf.FloorToInt(y / 6f) + 1000) * 2000L + Mathf.FloorToInt(z / 4f) + 1000; }
    public bool Vicino(Vector3 p, float d)
    {
        if (griglia.Count == 0)
            for (int i = 0; i < punti.Count; i++) { long k = K(punti[i].x, punti[i].y, punti[i].z); if (!griglia.TryGetValue(k, out var l)) griglia[k] = l = new List<int>(); l.Add(i); }
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
            if (griglia.TryGetValue(K(p.x + x * 4f, p.y + y * 6f, p.z + z * 4f), out var l))
                foreach (int i in l) { var q = punti[i] - p; if (Mathf.Abs(q.y) < 4f && q.x * q.x + q.z * q.z < d * d) return true; }
        return false;
    }
}
