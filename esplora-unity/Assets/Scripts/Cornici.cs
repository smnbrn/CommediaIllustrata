using System.Collections.Generic;
using UnityEngine;

// Chi e che cosa si incontra sul monte, luogo per luogo. Disponi() prima della roccia (posa anche le luci dei fuochi), Costruisci() dopo.
// Le misure stanno in unità lungo la cornice: u positivo = nel verso del viaggio; t = 0 contro la parete, 1 sul ciglio; yaw 0 = guarda fuori, 90 = nel verso del viaggio.
public class Cornici
{
    const float S = 1.75f;
    readonly Cammino via; readonly bool leggero; readonly System.Random rnd = new System.Random(1300); readonly Schiera[] genti = new Schiera[14]; readonly Schiera angeli;
    readonly Fuochi fuochi; readonly Muratura pietra = new Muratura(); public readonly Dictionary<string, Vector3> posti = new Dictionary<string, Vector3>();
    static readonly Color OMBRA = new Color(0.90f, 0.88f, 0.90f), CARNE = new Color(1f, 0.93f, 0.86f), MARMO = new Color(0.93f, 0.92f, 0.89f), ORO = new Color(0.86f, 0.62f, 0.22f);

    public Cornici(Cammino via, bool leggero)
    {
        this.via = via; this.leggero = leggero; fuochi = new Fuochi(leggero ? 4 : 8); angeli = new Schiera("Angeli", 0f, 0f, 0f, 1.1f); angeli.mat.SetColor("_LuceProp", new Color(0.30f, 0.27f, 0.20f, 0f));
        for (int i = 0; i < genti.Length; i++) genti[i] = new Schiera("Genti " + i);
    }

    float U { get { return (float)rnd.NextDouble(); } }
    float Tra(float a, float b) { return a + (b - a) * U; }
    T Uno<T>(params T[] x) { return x[rnd.Next(x.Length)]; }
    Color Vario(Color c) { float k = Tra(0.84f, 1.08f), h = Tra(-0.03f, 0.03f); return new Color(c.r * (k + h), c.g * k, c.b * (k - h), 1f); }
    static float Ang(int i, float u, float r) { return Montagna.liv[i].ang - u / r * Mathf.Rad2Deg; }
    static float Raggio(int i, float t) { return Mathf.LerpUnclamped(Montagna.liv[i].rInt, Montagna.liv[i].rEst, t); }
    public static Vector3 P(int i, float u, float t, float su = 0f) { float r = Raggio(i, t); return Montagna.ATerra(Ang(i, u, r), r, su); }
    public static Quaternion Q(int i, float u, float yaw, float t = 0.5f) { return Quaternion.Euler(0f, 90f - Ang(i, u, Raggio(i, t)) + yaw, 0f); }

    // le figure (tutte, anche quelle riprese dall'Inferno) hanno il davanti su -Z: G le gira perché yaw 0 guardi davvero fuori
    static Quaternion G(int i, float u, float yaw, float t = 0.5f) { return Q(i, u, yaw + 180f, t); }

    // dove i poeti si fermano serve un po' di spazio attorno a loro
    bool Addosso(int i, Vector3 p)
    {
        float d; if (!via.tappe.TryGetValue(Montagna.liv[i].id, out d)) return false; for (int k = 0; k < 2; k++) { var q = via.A(d + (k == 0 ? -0.25f : 1.25f)) - p; q.y = 0f; if (q.sqrMagnitude < 1.45f * 1.45f) return true; } return false;
    }
    // una figura sul posto; false se è sul cammino
    bool A(int i, string f, float u, float t, float yaw, Color c, float scala = 1f, float amp = 0.4f, float largo = 0.8f, float su = 0f)
    {
        var p = P(i, u, t, su); if (largo > 0f && via.Vicino(p, largo)) return false; bool l = (leggero || via.Distanza(p) > 11f) && Statue.Esiste(f + "_L");
        float sc = S * scala * Tra(0.95f, 1.05f), fase = U; var tinta = Vario(c); if (largo > 0f && Addosso(i, p)) return false;
        genti[i].Metti(l ? f + "_L" : f, p, G(i, u, yaw, t), sc, tinta, amp, fase); return true;
    }
    // chi ha un nome: resta sempre con tutti i dettagli e se ne ricorda il posto
    void N(string id, int i, string f, float u, float t, float yaw, Color c, float scala = 1.05f, float amp = 0.35f, float su = 0f)
    { var p = P(i, u, t, su); posti[id] = p; genti[i].Metti(f, p, G(i, u, yaw, t), S * scala, c, amp, U); }
    void Angelo(string id, int i, string f, float u, float t, float yaw, Color c, float scala = 1.35f, float su = 0f, float alone = 0.34f)
    {
        var p = P(i, u, t, su); posti[id] = p; angeli.Metti(f, p, G(i, u, yaw, t), S * scala, c, 0.25f, U);
        if (alone > 0f) { fuochi.Alone(p + Vector3.up * 1.6f * scala, 7f * scala, 7f * scala, new Color(1f, 0.88f, 0.62f), alone); LuciFisse.Aggiungi(p + Vector3.up * 2f, new Color(1f, 0.86f, 0.6f), 9f, 0.55f); }
    }
    void Folla(int i, int quanti, float u0, float u1, float t0, float t1, float yaw, float sbanda, Color c, float amp, params string[] f)
    { if (leggero) quanti = quanti * 2 / 3; for (int k = 0; k < quanti; k++) A(i, Uno(f), Mathf.Lerp(u0, u1, (k + U) / quanti), Tra(t0, t1), yaw + Tra(-sbanda, sbanda), c, 1f, amp); }

    // blocco di pietra girato come la cornice
    void Blocco(int i, float u, float t, float su, Vector3 dim, Color c, float yaw = 0f, float levigato = 0.7f) { pietra.Scatola(P(i, u, t, su), dim, Q(i, u, yaw, t), c, new Vector4(0, levigato, 0, 0)); }
    void Masso(Vector3 p, float r, Color c)
    {
        const int L = 12, H = 7; int b = -1; float s = U * 50f; var pt = new Vector3[(L + 1) * (H + 1)];
        for (int y = 0; y <= H; y++) for (int x = 0; x <= L; x++)
        {
            float a = (x % L) * Mathf.PI * 2f / L, e = (y / (float)H - 0.35f) * Mathf.PI / 1.3f; e = Mathf.Min(e, Mathf.PI / 2f);
            var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e) * 0.85f, Mathf.Sin(a) * Mathf.Cos(e)); pt[y * (L + 1) + x] = p + d * r * (1f + 0.55f * Rumore.N(d.x * 1.3f + s, d.y * 1.3f, d.z * 1.3f));
        }
        for (int y = 0; y <= H; y++) for (int x = 0; x <= L; x++)
        {
            int k = y * (L + 1) + x; int x0 = (x + L - 1) % L, x1 = (x + 1) % L; var dx = pt[y * (L + 1) + x1] - pt[y * (L + 1) + x0]; var dy = pt[Mathf.Min(y + 1, H) * (L + 1) + x] - pt[Mathf.Max(y - 1, 0) * (L + 1) + x];
            var n = Vector3.Cross(dy, dx); n = n.sqrMagnitude < 1e-6f ? Vector3.up : n.normalized; int id = pietra.V(pt[k], n, c, Mathf.Lerp(0.5f, 1f, y / (H * 0.5f)), new Vector4(0.25f * n.y, 0, 0, 0)); if (b < 0) b = id;
        }
        for (int y = 0; y < H; y++) for (int x = 0; x < L; x++) { int k = b + y * (L + 1) + x; pietra.Tri(k, k + L + 1, k + 1); pietra.Tri(k + 1, k + L + 1, k + L + 2); }
    }

    public void Disponi()
    {
        Spiaggia(); Antipurgatorio(); Valletta(); Porta(); Superbi(); Invidiosi(); Iracondi(); Accidiosi(); Avari(); Golosi(); Lussuriosi(); Eden();
        for (int k = 1; k <= 7; k++) { int i = 5 + k; float u = Montagna.liv[i].r * 9.5f * Mathf.Deg2Rad; Angelo("angelo-" + k, i, "AngeloPasso", u, 0.16f, -75f, Color.white, 1.3f); }
    }

    void Spiaggia()
    {
        float ang = Montagna.liv[0].ang, r = Montagna.liv[0].r; while (r < 200f && Montagna.Quota(Montagna.ATerra(ang, r)) > -0.35f) r += 0.5f;
        float t = (r + 2.6f - Montagna.liv[0].rInt) / (Montagna.liv[0].rEst - Montagna.liv[0].rInt); var b = P(0, 0f, t); b.y = 0.05f; var q = Q(0, 0f, 215f, t); posti["barca"] = b;
        genti[0].Metti("BarcaAngelo", b, q, 5.4f, new Color(0.80f, 0.74f, 0.66f), 0f, 0f);
        for (int k = 0; k < 12; k++) genti[0].Metti(Uno("Siede_L", "InGinocchio_L", "Savio_L"), b + q * new Vector3((k % 2 - 0.5f) * 1.0f, 0.35f, -2.2f + (k / 2) * 0.72f), q * Quaternion.Euler(0, 180f + Tra(-40f, 40f), 0), S * 0.95f, Vario(new Color(1.05f, 1.02f, 1f)), 0.2f, U);
        var an = b + q * new Vector3(0f, 1.0f, -3.4f); angeli.Metti("AngeloNocchiero", an, q * Quaternion.Euler(0, 180f, 0), S * 1.5f, new Color(0.84f, 0.82f, 0.80f), 0.2f, U); posti["angelo-nocchiero"] = an;
        fuochi.Alone(an + Vector3.up * 2.4f, 13f, 13f, new Color(1f, 0.86f, 0.62f), 0.2f); LuciFisse.Aggiungi(an + Vector3.up * 5f, new Color(1f, 0.84f, 0.6f), 16f, 0.28f);
        N("catone", 0, "Catone", 5.5f, 0.35f, -60f, Color.white, 1.15f); N("casella", 0, "Savio", -3.2f, 0.62f, 60f, new Color(0.75f, 0.82f, 1f)); Folla(0, 22, -13f, 2f, 0.30f, 0.62f, 150f, 50f, OMBRA, 0.4f, "Savio", "Cammina", "Invoca", "InGinocchio");
    }

    void Antipurgatorio()
    {
        N("manfredi", 1, "PrincipeC", 1.6f, 0.30f, -40f, new Color(1f, 0.95f, 0.82f)); Folla(1, 30, 4f, 22f, 0.05f, 0.6f, -90f, 14f, OMBRA, 0.45f, "Savio", "Cammina", "Cammina", "Seniore");
        Masso(P(2, 3.2f, -0.12f, 0.2f), 3.1f, new Color(0.60f, 0.55f, 0.48f)); Masso(P(2, 8.4f, -0.08f), 2.2f, new Color(0.56f, 0.52f, 0.46f));
        N("belacqua", 2, "Belacqua", -4.6f, 0.36f, -35f, CARNE); Folla(2, 11, -11f, -0.6f, 0.10f, 0.40f, 0f, 50f, OMBRA, 0.2f, "Siede", "Rannicchiato", "Supino", "Belacqua");
        N("iacopo", 3, "Invoca", 2.2f, 0.72f, -120f, CARNE); N("bonconte", 3, "InGinocchio", 0.6f, 0.22f, -30f, new Color(0.9f, 0.7f, 0.62f)); N("pia", 3, "Matelda", -2.4f, 0.24f, -10f, new Color(0.86f, 0.88f, 1f)); N("sordello", 3, "Siede", 9.5f, 0.2f, -45f, new Color(0.9f, 0.86f, 0.8f), 1.2f);
        Folla(3, 34, 3f, 24f, 0.1f, 0.95f, -90f, 16f, CARNE, 0.7f, "Corre", "Corre", "Invoca", "Cammina");
    }

    static readonly Color[] VESTI = { new Color(0.55f, 0.80f, 1.45f), new Color(0.95f, 1.15f, 0.65f), new Color(1.05f, 0.80f, 1.35f), new Color(1.0f, 1.12f, 1.25f), new Color(0.60f, 1.20f, 0.95f) };
    void Valletta()
    {
        string[] re = { "PrincipeA", "PrincipeB", "PrincipeB", "PrincipeA", "PrincipeB", "PrincipeA", "PrincipeB", "PrincipeA" };
        for (int k = 0; k < re.Length; k++) A(4, re[k], -7f + k * 2f, 0.28f + 0.16f * Mathf.Abs(Mathf.Sin(k * 2.1f)), Tra(-40f, 40f), VESTI[k % VESTI.Length], 1.12f, 0.2f, 0.4f);
        N("nino", 4, "PrincipeC", 2.6f, 0.66f, -120f, Color.white); N("corrado", 4, "PrincipeC", 4.4f, 0.6f, -100f, new Color(0.8f, 0.95f, 1f)); Folla(4, 12, -9f, 10f, 0.12f, 0.9f, 0f, 60f, OMBRA, 0.25f, "InGinocchio", "Savio", "Seniore");
        Angelo("angelo-verde-1", 4, "AngeloVerde", -11f, 0.35f, 60f, new Color(0.80f, 1.04f, 0.84f), 1.3f, 1.6f, 0f); fuochi.Alone(posti["angelo-verde-1"] + Vector3.up * 2f, 8f, 8f, new Color(0.62f, 1f, 0.66f), 0.2f); LuciFisse.Aggiungi(posti["angelo-verde-1"] + Vector3.up * 3f, new Color(0.62f, 1f, 0.70f), 9f, 0.4f); Angelo("angelo-verde-2", 4, "AngeloVerde", 11f, 0.35f, -60f, new Color(0.80f, 1.04f, 0.84f), 1.3f, 1.6f, 0f); fuochi.Alone(posti["angelo-verde-2"] + Vector3.up * 2f, 8f, 8f, new Color(0.62f, 1f, 0.66f), 0.2f); LuciFisse.Aggiungi(posti["angelo-verde-2"] + Vector3.up * 3f, new Color(0.62f, 1f, 0.70f), 9f, 0.4f); N("serpente", 4, "Serpente", -4f, 0.95f, 60f, new Color(0.75f, 0.9f, 0.6f), 0.8f);
    }

    void Porta()
    {
        const int i = 5; var q = Q(i, 0, 0, 0); var p = P(i, 0, 0.10f); float y0 = p.y; var fuori = Montagna.Fuori(Montagna.liv[i].ang); var st = new Vector4(0, 0.9f, 0, 0);
        Color[] gr = { new Color(0.95f, 0.94f, 0.92f), new Color(0.27f, 0.20f, 0.29f), new Color(0.72f, 0.13f, 0.10f) };
        for (int k = 0; k < 3; k++) pietra.Scatola(new Vector3(p.x, y0 - 0.5f, p.z) + fuori * (2.0f - 0.62f * k) * 0.5f, new Vector3(5.2f - 0.5f * k, 0.5f + 0.42f * (k + 1), 3.6f - 0.62f * k * 1.0f), q, gr[k], new Vector4(0, k == 0 ? 2f : k == 1 ? 0.1f : 1f, 0, 0), 0.8f, 1f);
        var su = new Vector3(p.x, y0 + 1.26f, p.z) - fuori * 0.55f; pietra.Scatola(su, new Vector3(3.9f, 0.16f, 1.5f), q, new Color(0.78f, 0.86f, 0.95f), st);
        Color mu = new Color(0.80f, 0.74f, 0.64f); var x = q * Vector3.right; var fondo = su - fuori * 0.7f;
        for (int l = -1; l <= 1; l += 2) { pietra.Scatola(fondo + x * l * 1.95f - Vector3.up * 4f, new Vector3(1.15f, 9.7f, 1.7f), q, mu, new Vector4(0, 1.5f, 0, 0)); pietra.Scatola(fondo + x * l * 0.66f, new Vector3(1.28f, 4.4f, 0.22f), q, l < 0 ? new Color(0.70f, 0.52f, 0.20f) : new Color(0.62f, 0.64f, 0.68f), st);
            for (int k = 0; k < 4; k++) pietra.Scatola(fondo + x * l * 0.66f + fuori * 0.13f + Vector3.up * (0.3f + k * 1.05f), new Vector3(1.0f, 0.82f, 0.08f), q, new Color(0.50f, 0.36f, 0.15f), st); }
        for (int k = 0; k < 9; k++) { float a = Mathf.PI * (k + 0.5f) / 9f; pietra.Scatola(fondo + x * Mathf.Cos(a) * 1.95f + Vector3.up * (4.3f + Mathf.Sin(a) * 1.75f), new Vector3(0.95f, 0.85f, 1.8f), q * Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f), mu * 1.12f, new Vector4(0, 1.5f, 0, 0)); }
        pietra.Scatola(fondo + Vector3.up * 4.35f, new Vector3(2.9f, 1.7f, 0.3f), q, mu * 0.6f, st);
        var an = su + Vector3.up * 0.16f + fuori * 0.35f; angeli.Metti("AngeloPorta", an, G(i, 0, 0, 0), S * 1.35f, new Color(0.95f, 0.92f, 0.9f), 0.15f, U); posti["angelo-porta"] = an; posti["porta"] = su;
        fuochi.Alone(an + Vector3.up * 1.8f, 9f, 9f, new Color(1f, 0.86f, 0.6f), 0.36f); LuciFisse.Aggiungi(an + Vector3.up * 2f + fuori, new Color(1f, 0.86f, 0.62f), 13f, 0.9f); N("lucia", i, "Danzatrice", -5.5f, 0.35f, 40f, new Color(1f, 0.97f, 0.88f));
    }

    // un riquadro di marmo contro la parete: cornice, fondo e figure a rilievo (nome, x, scala, yaw)
    void Rilievo(string id, float u, float largo, params object[] f)
    {
        const int i = 6; var q = Q(i, u, 0, 0); var p = P(i, u, 0.20f); var z = q * Vector3.forward; var x = q * Vector3.right; var st = new Vector4(0, 2f, 0, 0); posti[id] = p + Vector3.up * 1.8f; const float H = 3.3f;
        pietra.Scatola(p - z * 1.2f - Vector3.up * 0.6f, new Vector3(largo, H + 1.3f, 2.4f), q, new Color(0.40f, 0.43f, 0.50f), st, 0.8f, 1f); pietra.Scatola(p + z * 0.1f - Vector3.up * 0.6f, new Vector3(largo + 0.5f, 1.05f, 0.75f), q, MARMO, st); pietra.Scatola(p + z * 0.1f + Vector3.up * (H + 0.45f), new Vector3(largo + 0.5f, 0.4f, 0.8f), q, MARMO, st);
        for (int l = -1; l <= 1; l += 2) pietra.Scatola(p + x * l * largo * 0.5f + Vector3.up * 0.4f, new Vector3(0.35f, H + 0.1f, 0.7f), q, MARMO, st);
        for (int k = 0; k + 3 < f.Length; k += 4) { float s = S * (float)f[k + 2]; pietra.Scolpita((string)f[k], p + x * (float)f[k + 1] + z * 0.12f + Vector3.up * 0.45f, q * Quaternion.Euler(0, (float)f[k + 3] + 180f, 0), Vector3.one * s, MARMO * 1.12f, st, 0.75f); }
    }
    void Superbi()
    {
        Rilievo("traiano", 11.5f, 5.6f, "CavalloTraiano", -0.9f, 1.0f, 62f, "InGinocchio", 1.6f, 1.05f, -70f); Rilievo("david", 2.4f, 6.4f, "Bue", 1.9f, 0.85f, -70f, "Arca", 0f, 1.15f, 0f, "Danzatrice", -2.1f, 1.15f, 30f); Rilievo("annunciazione", -6.8f, 5.6f, "AngeloQuieto", -1.4f, 1.0f, 60f, "InGinocchio", 1.4f, 1.1f, -60f);
        Folla(6, 24, -21f, 26f, 0.50f, 0.92f, -90f, 12f, CARNE, 0.15f, "SuperboA", "SuperboB"); N("oderisi", 6, "SuperboB", -1.9f, 0.86f, -70f, CARNE, 1.05f, 0.12f); N("omberto", 6, "SuperboA", 6.6f, 0.80f, -80f, CARNE, 1.05f, 0.12f);
        for (int k = 0; k < 9; k++) pietra.Scolpita(Uno("Supino_L", "Prostrato_L", "Dispera_L"), P(6, 13f + k * 2.3f, 0.45f + 0.18f * (k % 2), 0.0f), Q(6, 13f + k * 2.3f, Tra(60f, 120f)), new Vector3(S, S * 0.16f, S), MARMO, new Vector4(0, 2f, 0, 0), 0.75f);
    }
    void Invidiosi()
    {
        for (float u = -19f; u < 20f; u += leggero ? 2.2f : 1.55f) A(7, Uno("InvidiosoA", "InvidiosoB", "InvidiosoC"), u + Tra(-0.15f, 0.15f), 0.13f + Tra(0f, 0.05f), Tra(-22f, 22f), new Color(0.92f, 0.94f, 1f), 1f, 0.15f);
        N("sapia", 7, "InvidiosoC", 3.0f, 0.34f, -25f, Color.white, 1.1f, 0.15f); N("guido-del-duca", 7, "InvidiosoA", 5.4f, 0.32f, 10f, Color.white, 1.05f, 0.15f);
    }
    void Iracondi()
    { for (float u = -9f; u < 12f; u += 6f) LuciFisse.Aggiungi(P(8, u, 0.7f, 3.2f), new Color(0.92f, 0.80f, 0.68f), 7f, 0.42f);
        Folla(8, 18, -16f, 18f, 0.12f, 0.9f, 90f, 40f, new Color(0.62f, 0.60f, 0.62f), 0.35f, "InGinocchio", "Savio", "Cammina", "Invoca"); N("marco-lombardo", 8, "Savio", 1.8f, 0.30f, -70f, new Color(0.72f, 0.68f, 0.66f));
        int n = leggero ? 26 : 60; for (int k = 0; k < n; k++) { float q = (k + U) / n, t = k % 3 == 0 ? Tra(0.75f, 1.15f) : Tra(-0.05f, 0.55f), g = Tra(0.30f, 0.46f); fuochi.Alone(P(8, Mathf.Lerp(-26f, 28f, q), t, k % 3 == 0 ? Tra(0.6f, 2.2f) : Tra(0.8f, 5.2f)), Tra(8f, 13f), Tra(5f, 8f), new Color(g, g * 0.95f, g * 0.93f), k % 3 == 0 ? 0.80f : 1f, 1); }
    }
    void Accidiosi() { for (float u = -14f; u < 20f; u += 8f) LuciFisse.Aggiungi(P(9, u, 0.55f, 4.5f), new Color(0.62f, 0.74f, 1f), 9f, 0.75f); Folla(9, 46, -15f, 19f, 0.12f, 0.95f, 90f, 10f, CARNE * 1.35f, 0.9f, "Corre", "Corre", "Corre", "Corre", "Invoca"); N("abate-san-zeno", 9, "Corre", 2.4f, 0.75f, 88f, CARNE * 1.4f, 1.1f, 0.9f); }
    void Avari()
    {
        Folla(10, 34, -15f, 17f, 0.08f, 0.95f, 0f, 180f, CARNE, 0.12f, "Avaro", "Avaro", "Prostrato"); N("adriano-v", 10, "Avaro", 1.8f, 0.28f, 60f, CARNE, 1.1f, 0.1f); N("ugo-capeto", 10, "Avaro", 5.2f, 0.74f, -60f, CARNE, 1.1f, 0.1f); N("stazio", 10, "Savio", -3.4f, 0.32f, 70f, new Color(1f, 0.9f, 0.8f));
    }
    void Golosi()
    {
        genti[11].Metti("AlberoGolosi", P(11, 1f, 0.24f, -0.1f), Q(11, 1f, 0f), 2.3f, Color.white, 0.1f, 0.2f); posti["albero-golosi"] = P(11, 1f, 0.24f, 2.4f); genti[11].Metti("AlberoGolosi", P(11, -11f, 0.72f, -0.1f), Q(11, -11f, 140f), 2.1f, Color.white, 0.1f, 0.7f);
        for (int k = 0; k < 9; k++) { float a = k * 40f * Mathf.Deg2Rad; A(11, k % 3 == 2 ? "GolosoB" : "GolosoA", 1f + Mathf.Cos(a) * 2.4f, 0.24f + Mathf.Sin(a) * 0.36f, 180f - a * Mathf.Rad2Deg + 90f, CARNE, 1f, 0.4f); }
        Folla(11, 20, -14f, 16f, 0.1f, 0.95f, 90f, 18f, CARNE, 0.4f, "GolosoB", "GolosoB", "GolosoA"); N("forese", 11, "GolosoB", 4.6f, 0.76f, -110f, CARNE, 1.08f);
    }
    void Lussuriosi()
    {
        for (float u = -14f; u < 15f; u += leggero ? 1.6f : 1.15f) for (int k = 0; k < 2; k++)
        { var p = P(12, u + Tra(-0.3f, 0.3f), 0.04f + 0.17f * k + Tra(0f, 0.05f), -0.1f); fuochi.Fiamma(p, Tra(1.5f, 2.2f), Tra(2.6f, 4.4f) * (k == 0 ? 1.15f : 0.8f), new Color(1f, Tra(0.34f, 0.46f), 0.08f), 0.30f); if (k == 0 && Mathf.RoundToInt((u + 14f) / (leggero ? 1.6f : 1.15f)) % 4 == 0) { fuochi.Alone(p + Vector3.up * 1.8f, 11f, 9f, Fuochi.FUOCO, 0.10f); LuciFisse.Aggiungi(p + Vector3.up * 1.5f + Montagna.Fuori(Ang(12, u, 50f)), Fuochi.FUOCO, 10f, 0.42f); } }
        Folla(12, 22, -13f, 14f, 0.06f, 0.26f, 90f, 25f, new Color(1.25f, 0.82f, 0.55f), 0.5f, "Cammina", "Invoca", "Savio", "Dispera"); N("guinizzelli", 12, "Savio", 1.6f, 0.30f, -20f, new Color(1.3f, 0.95f, 0.65f)); N("arnaut", 12, "Invoca", 4.0f, 0.28f, -20f, new Color(1.3f, 0.9f, 0.6f));
    }

    // la processione passa ad arco nella radura; q = posto lungo il corteo, w = di lato (positivo verso chi guarda)
    void Corteo(string f, float u, float w, float yaw, Color c, float scala, string id = null, float su = 0f, bool luce = false)
    {
        float r = 31f + w, a = Montagna.liv[13].ang - u / 31f * Mathf.Rad2Deg; var p = Montagna.ATerra(a, r, su); (luce ? angeli : genti[13]).Metti(leggero && Statue.Esiste(f + "_L") ? f + "_L" : f, p, Quaternion.Euler(0, 90f - a + 90f + yaw + 180f, 0), S * scala, c, 0.2f, U); if (id != null) posti[id] = p;
    }
    void Eden()
    {
        for (int k = 0; k < 7; k++) { Corteo("Candelabro", 14.2f + (k % 2) * 0.9f, (k - 3) * 0.95f, 0, Color.white, 1.5f, k == 3 ? "candelabri" : null); float a = Montagna.liv[13].ang - (14.2f + (k % 2) * 0.9f) / 31f * Mathf.Rad2Deg; var p = Montagna.ATerra(a, 31f + (k - 3) * 0.95f, S * 1.5f); fuochi.Fiamma(p, 0.55f, 0.9f, Color.HSVToRGB(k / 7f, 0.35f, 1f)); fuochi.Alone(p + Vector3.up * 0.3f, 3f, 3f, new Color(1f, 0.85f, 0.55f), 0.4f); }
        for (int k = 0; k < 12; k++) for (int l = -1; l <= 1; l += 2) Corteo("Seniore", 0.6f + k * 1.08f, l * 0.75f, Tra(-8f, 8f), Vario(new Color(1.05f, 1.05f, 1.02f)), 1f, k == 6 && l > 0 ? "seniori" : null);
        Corteo("Grifone", -2.6f, 0f, 0, Color.white, 1.35f, "grifone"); Corteo("Carro", -5.6f, 0f, 0, Color.white, 2.3f, "carro"); Corteo("Beatrice", -5.9f, 0f, 70f, Color.white, 1.12f, "beatrice", 1.9f, true);
        Corteo("LeoneAlato", -3.4f, 2.9f, 0, Color.white, 1.0f, "animali"); Corteo("ToroAlato", -3.4f, -2.9f, 0, Color.white, 1.0f); Corteo("AquilaAlata", -8.0f, 2.9f, 0, Color.white, 0.95f); Corteo("AngeloQuieto", -8.0f, -2.9f, 0, new Color(0.8f, 1f, 0.8f), 1.0f);
        Color[] tre = { new Color(1f, 0.25f, 0.2f), new Color(0.25f, 0.85f, 0.4f), new Color(1.05f, 1.05f, 1.05f) }; for (int k = 0; k < 3; k++) Corteo("Danzatrice", -5.6f + (k - 1) * 1.1f, 2.7f + 0.4f * (k % 2), 90f + (k - 1) * 40f, tre[k], 0.98f, k == 1 ? "virtu" : null);
        for (int k = 0; k < 4; k++) Corteo("Danzatrice", -7.2f + k * 1.05f, -2.7f - 0.4f * (k % 2), -90f + (k - 1.5f) * 30f, new Color(0.72f, 0.30f, 0.80f), 0.98f);
        for (int k = 0; k < 7; k++) Corteo("Seniore", -10f - (k / 2) * 1.2f, (k % 2 - 0.5f) * 1.6f, Tra(-8f, 8f), Vario(new Color(1.05f, 0.92f, 0.9f)), 1f); Corteo("AlberoFiorito", 5.5f, -6.5f, 0, Color.white, 2.9f, "albero"); Corteo("Matelda", 2.6f, 5.2f, 80f, Color.white, 1.08f, "matelda");
        fuochi.Alone(posti["beatrice"] + Vector3.up * 2f, 9f, 9f, new Color(1f, 0.9f, 0.68f), 0.4f);
    }

    public string Costruisci(Transform padre, Material roccia)
    {
        var rad = new GameObject("Cornici").transform; rad.SetParent(padre, false); int q = 0; foreach (var g in genti) { g.Costruisci(rad, 1); q += g.Quante; } angeli.Costruisci(rad, leggero ? 4 : 8);
        pietra.Costruisci(rad, "Pietre", roccia, leggero ? 4 : 8); fuochi.Costruisci(rad, "Fuochi"); return q + " figure, " + angeli.Quante + " angeli";
    }
}
