using System.Collections.Generic;
using UnityEngine;

// Il mondo dei vivi sopra la voragine: la selva oscura di notte, il colle illuminato dall'alba, la rupe con la porta e la sua iscrizione,
// e il coperchio di terra e alberi che si consuma quando l'Inferno si apre.
public class Superficie
{
    public static readonly Vector3 SELVA = Voragine.Polare(316f, 141f, 0f), COLLE = Voragine.Polare(343f, 143f, 0f), ALBA = Voragine.Polare(343f, 1f, 0.05f), LUCE_ALBA = Voragine.Polare(268f, 1f, 0.42f);      // il chiarore è dietro il colle, ma la luce ne «veste le spalle» di lato, dove la si vede
    const float ANG_PORTA = 19.5f, R_RUPE = 113.4f, LATO = 19f, R_COLLE = 37f, F = 4.05f;     // la rupe sta a cavallo del cammino, che la attraversa in galleria

    readonly Transform radice; readonly Transform coperchio; readonly List<Material> apribili = new List<Material>(); readonly bool leggero;
    readonly Schiera alberi = new Schiera("Alberi", 0, 0, 0, 0.35f), alberiCoperchio = new Schiera("Alberi del coperchio", 0, 0, 0, 0.35f); readonly Material roccia; Cammino via;
    public Transform Caverna { get; private set; } public Vector3 Bocca { get; private set; } public Vector3 CentroPorta { get; private set; } public Vector3 CentroColle { get; private set; }
    readonly Muratura pietre = new Muratura(), colle = new Muratura(); Quaternion giroPorta;
    public readonly List<Vector4> ingombri = new List<Vector4>();
    public float Apertura { get; private set; }

    public static Vector3 PuntoPorta { get { return Voragine.Polare(ANG_PORTA, 122.5f, 0f); } }

    public static Vector3 SuPorta { get { return Voragine.Polare(ANG_PORTA, 115.5f, 7f); } }      // dove guarda la vista di apertura

    public Superficie(Transform padre, Material roccia, bool leggero)
    {
        this.leggero = leggero; this.roccia = roccia; radice = new GameObject("Superficie").transform; radice.SetParent(padre, false); coperchio = new GameObject("Coperchio").transform; coperchio.SetParent(padre, false);
    }

    // dove guarda la camera nelle tappe all'aperto (da, a): lì in mezzo niente alberi
    public System.Func<List<KeyValuePair<Vector3, Vector3>>> Sguardi; List<KeyValuePair<Vector3, Vector3>> sguardi = new List<KeyValuePair<Vector3, Vector3>>();
    bool SulloSguardo(Vector3 p, float largo)
    {
        foreach (var k in sguardi) { Vector2 a = new Vector2(k.Key.x, k.Key.z), b = new Vector2(k.Value.x, k.Value.z), q = new Vector2(p.x, p.z); float t = Mathf.Clamp01(Vector2.Dot(q - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 0.01f)); if ((a + (b - a) * t - q).magnitude < Mathf.Lerp(largo, 13f, t * 1.6f - 0.4f)) return true; }      // più spazio attorno alla camera
        return false;
    }

    public void Disponi(Cammino via)
    {
        CentroColle = COLLE + new Vector3(COLLE.x, 0, COLLE.z).normalized * (R_COLLE + 1.5f); ingombri.Add(new Vector4(CentroColle.x, 0f, CentroColle.z, 21f));
        CentroPorta = Voragine.Polare(ANG_PORTA, R_RUPE, -0.4f); giroPorta = Quaternion.LookRotation(Voragine.Polare(ANG_PORTA, 1f, 0f)); Porta();
        for (int i = 0; i < 5; i++) { float y = Statue.Verso(-CentroPorta) - 38f + i * 12f; var q = SuPorta; sguardi.Add(new KeyValuePair<Vector3, Vector3>(q, q - Quaternion.Euler(0f, y, 0f) * Vector3.forward * 52f)); }      // la vista della porta resta sgombra
        // la selva: fitta attorno al punto in cui Dante si ritrova
        this.via = via; if (Sguardi != null) sguardi.AddRange(Sguardi()); Bosco();
    }

    // un punto della rupe: x di lato, y in alto, z verso chi arriva
    Vector3 L(float x, float y, float z) { return CentroPorta + giroPorta * new Vector3(x, y, z); }
    void Porta()
    {
        var rupe = new Color(0.40f, 0.37f, 0.35f); var marmo = new Color(0.47f, 0.44f, 0.41f); var st = new Vector4(0f, 0.12f, 0f, 0f); 
        pietre.Scolpita("Rupe", CentroPorta, giroPorta, Vector3.one * LATO, rupe, Vector4.zero, 0.60f);
        foreach (float x in new[] { -2.95f, 2.95f })
        {
            pietre.Scatola(L(x, -0.3f, F), new Vector3(1.45f, 1.15f, 1.55f), giroPorta, marmo, st, 0.5f); pietre.Scatola(L(x, 0.85f, F), new Vector3(1.05f, 4.5f, 1.12f), giroPorta, marmo, st, 0.8f); pietre.Scatola(L(x, 5.35f, F), new Vector3(1.40f, 0.36f, 1.46f), giroPorta, marmo, st);
            // due bracieri
            var b = L(x * 1.72f, -0.3f, F + 1.5f); pietre.Tornio(b, new[] { new Vector2(0.42f, 0f), new Vector2(0.24f, 0.25f), new Vector2(0.17f, 1.15f), new Vector2(0.50f, 1.50f), new Vector2(0.54f, 1.62f), new Vector2(0.40f, 1.62f), new Vector2(0f, 1.52f) }, 10, marmo * 0.8f, st); bracieri.Add(b + Vector3.up * 1.55f); LuciFisse.Aggiungi(b + Vector3.up * 2.5f, Fuochi.FUOCO, 9f, 1.25f);
        }
        pietre.Scatola(L(0f, 5.71f, F), new Vector3(8.3f, 1.36f, 1.25f), giroPorta, marmo, st, 0.85f); pietre.Scatola(L(0f, 7.07f, F), new Vector3(8.8f, 0.30f, 1.62f), giroPorta, marmo, st); pietre.Scatola(L(0f, 7.37f, F - 0.1f), new Vector3(6.6f, 0.42f, 1.2f), giroPorta, marmo, st);
        // la galleria arrossata da ciò che c'è oltre
        var rosso = new Color(1f, 0.30f, 0.09f); foreach (float z in new[] { 0.5f, -3f, -6.5f }) LuciFisse.Aggiungi(L(0f, 2.4f, z), rosso, 7.5f, 0.85f - z * 0.05f);
        Bocca = L(0f, 1.6f, 0f);
    }
    readonly List<Vector3> bracieri = new List<Vector3>();

    // dentro la pietra della rupe? (la galleria è vuota)
    public bool Dentro(Vector3 p)
    {
        var q = Quaternion.Inverse(giroPorta) * (p - CentroPorta); float x = Mathf.Abs(q.x); if (x > 21f || Mathf.Abs(q.z) > 6.2f) return false; if (x < 1.9f && q.y < 4.7f) return false;
        return q.y < 17f * (1f - x / 23f) * (1f - 0.35f * Mathf.Abs(q.z) / 6.2f);
    }

    // il colle: un monte brullo che prende la prima luce sulla cima
    float Rilievo(float x, float z)
    {
        float d = new Vector2(x - CentroColle.x, z - CentroColle.z).magnitude / R_COLLE; if (d >= 1f) return 0f; float b = 1f - d * d; b *= b;
        return b * (13f + 24f * (Rumore.Creste(x * 0.040f, 3f, z * 0.040f, 5) - 0.30f)) + b * Rumore.Fbm(x * 0.22f, 8f, z * 0.22f, 3) * 2.2f;
    }
    void Monte()
    {
        int na = leggero ? 56 : 110, nr = leggero ? 18 : 36, i0 = -1;
        for (int i = 0; i <= nr; i++) for (int a = 0; a < na; a++)
        {
            float r = R_COLLE * Mathf.Pow(i / (float)nr, 0.85f), g = a * Mathf.PI * 2f / na, x = CentroColle.x + Mathf.Cos(g) * r, z = CentroColle.z + Mathf.Sin(g) * r; const float E = 0.7f; System.Func<float, float, float> h = (u, w) => Voragine.Quota(u, w) + Rilievo(u, w);
            float y = h(x, z); var n = new Vector3(h(x - E, z) - h(x + E, z), 2f * E, h(x, z - E) - h(x, z + E)).normalized; float su = Mathf.InverseLerp(3f, 17f, Rilievo(x, z)) + Rumore.N(x * 0.15f, 2f, z * 0.15f) * 0.4f;
            var c = Color.Lerp(new Color(0.17f, 0.19f, 0.13f), new Color(0.40f, 0.37f, 0.32f), Mathf.Clamp01(su + (1f - n.y) * 1.2f)); int k = colle.V(new Vector3(x, y - (i == nr ? 0.5f : 0f), z), n, c, 1f, new Vector4(-Mathf.Clamp01(1.25f - su * 1.6f), 0, 0, 0)); if (i0 < 0) i0 = k;
            if (i < nr) { int p = i0 + i * na + a, q = i0 + i * na + (a + 1) % na; colle.Tri(p, q, p + na); colle.Tri(q, q + na, p + na); }
        }
    }

    readonly System.Random rnd = new System.Random(1307); float U { get { return (float)rnd.NextDouble(); } }
    bool vicinoPorta;
    string Lod(string f, float d) { return !leggero && (d < 12f || vicinoPorta) || !Statue.Esiste(f + "_L") ? f : f + "_L"; }
    void Albero(Schiera s, Vector3 p, float h)
    {
        float d = via.Distanza(p); if (d < 2.6f) return; var dp = p - Voragine.Polare(ANG_PORTA, 145f, 0f); dp.y = 0f; vicinoPorta = dp.magnitude < 22f; if (new Vector2(p.x - CentroPorta.x, p.z - CentroPorta.z).magnitude < 15f || new Vector2(p.x - CentroColle.x, p.z - CentroColle.z).magnitude < R_COLLE - 5f * U) return;
        if (SulloSguardo(p, 3.6f)) return; bool secco = U < 0.38f; float k = 0.72f + 0.42f * U; string f = secco ? (U < 0.5f ? "SeccoA" : "SeccoB") : U < 0.4f ? "AlberoA" : U < 0.6f ? "AlberoB" : "AlberoC";
        s.Metti(Lod(f, d), p, Quaternion.Euler(5f * (U - 0.5f), 360f * U, 5f * (U - 0.5f)), secco ? h * 0.85f : h, secco ? new Color(0.62f * k, 0.62f * k, 0.66f * k) : new Color(0.55f * k, 0.70f * k, 0.55f * k), secco ? 0.06f : 0.30f, U);
    }
    void Bosco()
    {
        int n = leggero ? 220 : 560; for (int i = 0; i < n; i++) { float r = Mathf.Sqrt(U) * (Voragine.R - 1.5f); var p = Voragine.Polare(360f * U, r, 0.02f); Albero(alberiCoperchio, p, 6.5f + 5f * U); }
        n = leggero ? 200 : 520; for (int i = 0; i < n; i++) { float r = Voragine.R + 4f + 150f * Mathf.Pow(U, 1.5f); var p = Voragine.Polare(360f * U, r, 0f); p.y = Voragine.Quota(p) - 0.15f; Albero(alberi, p, 7f + 6f * U); }
        n = leggero ? 80 : 190; for (int i = 0; i < n; i++) { float a = 360f * U, r = 3f + 28f * Mathf.Sqrt(U); var p = SELVA + Voragine.Polare(a, r, 0f); if (new Vector2(p.x, p.z).magnitude < Voragine.R + 4f) continue; p.y = Voragine.Quota(p) - 0.15f; Albero(alberi, p, 8f + 5f * U); }
    }

    public IEnumerator<string> Costruisci()
    {
        // il coperchio: terra viva sopra il vuoto, un po' oltre il bordo
        var mat = new Material(roccia); mat.SetFloat("_Apri", -10f); mat.SetFloat("_RagApri", Voragine.R); apribili.Add(mat); int nr = leggero ? 24 : 44, ns = leggero ? 72 : 144; const float RE = Voragine.R + 2.6f;
        var v = new Vector3[(nr + 1) * ns]; var no = new Vector3[v.Length]; var c = new Color32[v.Length]; var l0 = new Vector4[v.Length]; var l1 = new Vector4[v.Length]; var t = new int[nr * ns * 6]; int q = 0;
        for (int i = 0; i <= nr; i++) for (int s = 0; s < ns; s++)
        {
            float r = RE * i / nr, a = s / (float)ns * Mathf.PI * 2f, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, h = 0.10f + 0.30f * Rumore.N(x * 0.10f, 4f, z * 0.10f) * Mathf.Clamp01((Voragine.R - 4f - r) / 14f) - (i == nr ? 0.35f : 0f); int k = i * ns + s;
            v[k] = new Vector3(x, h, z); no[k] = new Vector3(-Rumore.N(x * 0.3f, 1f, z * 0.3f) * 0.12f, 1f, -Rumore.N(x * 0.3f, 7f, z * 0.3f) * 0.12f).normalized; float m = 1f + 0.35f * Rumore.N(x * 0.06f, 2f, z * 0.06f); c[k] = new Color(0.17f * m, 0.19f * m, 0.13f * m, 1f); l1[k] = new Vector4(-1f, 0, 0, 0);
            if (i < nr) { int w = i * ns + (s + 1) % ns; t[q++] = k; t[q++] = w; t[q++] = k + ns; t[q++] = w; t[q++] = w + ns; t[q++] = k + ns; }
        }
        var me = new Mesh { name = "Coperchio", vertices = v, normals = no, colors32 = c }; me.SetUVs(0, l0); me.SetUVs(1, l1); me.triangles = t; me.RecalculateBounds();
        var go = new GameObject("Terra"); go.transform.SetParent(coperchio, false); go.AddComponent<MeshFilter>().sharedMesh = me; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; Statue.Pulito(mr);
        alberiCoperchio.mat.SetFloat("_Apri", -10f); alberiCoperchio.mat.SetFloat("_RagApri", Voragine.R); apribili.Add(alberiCoperchio.mat); yield return "Pianto la selva oscura…";
        alberiCoperchio.Costruisci(coperchio, 6); yield return "Pianto la selva oscura…"; alberi.Costruisci(radice, 8);
        Atmosfera.CreaVolta(radice, ALBA).name = "Volta";
        Monte(); colle.Costruisci(radice, "Colle", roccia, 1); Caverna = pietre.Costruisci(radice, "Porta", roccia, 1); var isc = new GameObject("Iscrizione"); isc.transform.SetParent(radice, false); isc.transform.position = L(0f, 6.39f, F + 0.66f); isc.transform.rotation = giroPorta;
        isc.AddComponent<MeshFilter>().sharedMesh = new Mesh { vertices = new[] { new Vector3(3.9f, -0.49f, 0), new Vector3(-3.9f, -0.49f, 0), new Vector3(-3.9f, 0.49f, 0), new Vector3(3.9f, 0.49f, 0) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
        var im = isc.AddComponent<MeshRenderer>(); im.sharedMaterial = new Material(Statue.Ombra("Iscrizione")) { mainTexture = Resources.Load<Texture2D>("Modelli/Terra/Iscrizione") }; Statue.Pulito(im); yield return "Alzo la porta…";
        var f = new Fuochi(1); f.Alone(L(0f, 2.2f, -1f), 6f, 6f, new Color(1f, 0.34f, 0.10f), 0.55f); f.Alone(L(0f, 2.4f, -5f), 8f, 7f, Fuochi.FUOCO, 0.45f); foreach (var b in bracieri) f.Rogo(b, 0.75f, 1.35f, Fuochi.FUOCO, 0f, 3);
        for (int i = 0; i < (leggero ? 18 : 40); i++) { var p = i % 2 == 0 ? SELVA + Voragine.Polare(360f * U, 5f + 24f * U, 0) : Voragine.Polare(300f + 90f * U, 112f + 34f * U, 0); p.y = Voragine.Quota(p) + 0.8f; f.Alone(p, 16f, 3.2f, new Color(0.17f, 0.20f, 0.30f), 0.5f, 1); } f.Costruisci(radice, "Nebbie della selva");
        yield return "Pianto la selva oscura…";
    }

    // 0 = chiuso, 1 = aperto
    public void Apri(float t)
    {
        Apertura = t; bool c = t < 0.999f; if (coperchio.gameObject.activeSelf != c) coperchio.gameObject.SetActive(c); if (!c) return;
        float a = t <= 0.001f ? -10f : Mathf.Lerp(-0.22f, 1.30f, t); foreach (var m in apribili) { m.SetFloat("_Apri", a); if (a > -5f) m.EnableKeyword("COPERCHIO"); else m.DisableKeyword("COPERCHIO"); }
    }
}
