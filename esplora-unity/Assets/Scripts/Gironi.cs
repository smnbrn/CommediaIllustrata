using System.Collections.Generic;
using UnityEngine;

// Le scene dei nove cerchi, canto per canto: dannati, custodi, fiumi, mura, tombe, ponti e giganti.
// Prima si decide dove sta ogni cosa e dove sono i fuochi (Disponi), poi si calcola la roccia con la loro luce, infine si creano le mesh (Costruisci).
public class Gironi
{
    // chi porta i due poeti: Caronte, Flegiàs, Gerione
    public class Mezzo { public Transform t; public float da, a, sotto, inclina; }

    readonly Transform radice; readonly Cammino via; readonly System.Random rnd = new System.Random(1300); readonly bool leggero; readonly int spicchi;
    readonly Material roccia; readonly Fuochi fuochi; readonly Muratura mura = new Muratura();
    readonly List<Schiera> schiere = new List<Schiera>(); readonly List<KeyValuePair<Transform, float>> girano = new List<KeyValuePair<Transform, float>>();
    public readonly List<Mezzo> mezzi = new List<Mezzo>();
    public readonly Dictionary<string, Transform> figure = new Dictionary<string, Transform>();       // i protagonisti di ogni luogo, per le inquadrature
    public readonly List<Vector4> ingombri = new List<Vector4>();                                      // centro e raggio dei solidi grandi: la camera non ci entra
    Ammasso massi, ghiaccio; Fuochi fiammeOtto; readonly Fronte[] fronti = new Fronte[2];

    class Fronte { public Transform avanti, indietro; public float segno; }

    static readonly Color PELLE = new Color(0.86f, 0.80f, 0.74f), LIVIDO = new Color(0.66f, 0.68f, 0.72f), FANGO = new Color(0.50f, 0.45f, 0.34f), ROSSO = new Color(0.86f, 0.52f, 0.44f), GELO = new Color(0.62f, 0.76f, 0.90f), CHIARO = new Color(1.02f, 1.0f, 0.95f);
    static readonly Vector4 NUDO = Vector4.zero, ROVENTE = new Vector4(0, 0.55f, 0, 0);

    public GameObject Tutto { get { return radice.gameObject; } }
    public Gironi(Transform padre, Cammino via, Material roccia, bool leggero)
    {
        radice = new GameObject("Gironi").transform; radice.SetParent(padre, false); this.via = via; this.roccia = Voragine.Copia(roccia, 1, false); this.leggero = leggero; spicchi = leggero ? 4 : 6; fuochi = new Fuochi(spicchi);
    }

    // ---------- aiuti ----------

    float U { get { return (float)rnd.NextDouble(); } }
    float Tra(float a, float b) { return a + (b - a) * U; }
    int N(int n) { return leggero ? Mathf.CeilToInt(n * 0.5f) : n; }
    static float LungoIl(float ang) { return -ang; }                 // verso l'angolo crescente
    static float Dentro(float ang) { return -ang - 90f; }            // verso l'asse
    static float Fuori(float ang) { return -ang + 90f; }
    Color Vario(Color c) { float k = Tra(0.84f, 1.14f); return new Color(c.r * k * Tra(0.96f, 1.04f), c.g * k, c.b * k * Tra(0.95f, 1.05f), 1f); }
    Schiera Nuova(string nome, float giro = 0f, float vuoto = 0f, float largo = 0f, float contro = 0.8f) { var s = new Schiera(nome, giro, vuoto, largo, contro); schiere.Add(s); return s; }
    string Lod(string f, Vector3 p, float d = 10f) { return (!leggero && via.Distanza(p) < d) || !Statue.Esiste(f + "_L") ? f : f + "_L"; }
    T Uno<T>(params T[] x) { return x[rnd.Next(x.Length)]; }

    // un'anima a terra; false se il posto è sul cammino
    bool Anima(Schiera s, string f, float ang, float r, float yaw, Color c, float amp = 0.5f, float scala = 0.85f, float su = 0f, float largo = 0.75f, float? quota = null)
    {
        var p = quota.HasValue ? Voragine.Polare(ang, Voragine.Vero(ang, r), quota.Value) : Voragine.ATerra(ang, r); if (largo > 0f && via.Vicino(p, largo)) return false;
        p.y += su; scala *= Tra(0.92f, 1.08f); s.Metti(Lod(f, p), p, Quaternion.Euler(0f, yaw, 0f), scala, Vario(c), amp, U); return true;
    }
    // chi gira attorno all'asse cammina su un piano liscio
    void InGiro(Schiera s, string f, float ang, float r, float y, float yaw, Color c, float amp, float scala = 0.85f)
    { s.Metti(leggero || !Statue.Esiste(f) ? f + "_L" : f + "_L", Voragine.Polare(ang, r, y), Quaternion.Euler(0f, yaw, 0f), scala * Tra(0.92f, 1.08f), Vario(c), amp, U); }

    Transform Solo(string id, string figura, Vector3 p, float yaw, float scala, Color c, float ondeggia = 0.25f)
    {
        var go = Statue.Sola(figura, radice, scala, c, ondeggia); go.transform.position = p; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); soli.Add(go); if (scala > 2.2f) go.GetComponent<Renderer>().sharedMaterial.SetFloat("_Grana", Mathf.Lerp(2.4f, 4.2f, Mathf.InverseLerp(2.2f, 12f, scala)) / scala);
        if (id != null) figure[id] = go.transform; return go.transform;
    }
    readonly List<GameObject> soli = new List<GameObject>(), modelli = new List<GameObject>();

    void Fluido(string nome, float rEst, float rInt, float y, Color fondo, Color cresta, Color brace, float forza, float corrente, float scala, float lucido, float bolle, Color schiuma, int file = 5)
    {
        var go = new GameObject(nome); go.transform.SetParent(radice, false); go.AddComponent<MeshFilter>().sharedMesh = Voragine.Fluido(rEst, rInt, y, 0f, 360f, leggero ? 180 : 360, file);
        go.AddComponent<MeshRenderer>().sharedMaterial = MatFluido(fondo, cresta, brace, forza, corrente, scala, lucido, bolle, schiuma); Statue.Pulito(go.GetComponent<MeshRenderer>());
    }
    static Material MatFluido(Color fondo, Color cresta, Color brace, float forza, float corrente, float scala, float lucido, float bolle, Color schiuma)
    {
        var m = new Material(Resources.Load<Shader>("Inferno/Fluido")); m.SetColor("_Fondo", fondo); m.SetColor("_Cresta", cresta); m.SetColor("_Brace", brace); m.SetFloat("_Forza", forza);
        m.SetFloat("_Corrente", corrente); m.SetFloat("_Scala", scala); m.SetFloat("_Lucido", lucido); m.SetFloat("_Bolle", bolle); m.SetColor("_Schiuma", schiuma); return m;
    }
    void Nebbia(float r0, float r1, float y, Color c, float forza, int quanti, float largo, float alto)
    { quanti = N(quanti); for (int i = 0; i < quanti; i++) { float a = (i + U) * 360f / quanti; fuochi.Alone(Voragine.Polare(a, Tra(r0, r1), y + Tra(0f, alto * 0.4f)), largo * Tra(0.8f, 1.3f), alto * Tra(0.8f, 1.2f), c, forza, 1); } }
    void LuciAnello(float r, float y, float passo, Color c, float raggio, float forza) { for (float a = 0f; a < 359f; a += passo) LuciFisse.Aggiungi(Voragine.ATerra(a + Tra(-1f, 1f), r) * 1f + new Vector3(0, y - Voragine.QuotaLiscia(r), 0), c, raggio, forza * Tra(0.7f, 1.2f)); }

    // ---------- dove sta ogni cosa ----------

    public void Disponi()
    {
        massi = new Ammasso("Modelli/Massi/Massi", true, 1.2f, 0f, 9); ghiaccio = new Ammasso("Modelli/Ghiaccio/Ghiaccio", false, 1.35f, 0.25f);
        Antinferno(); Limbo(); Lussuriosi(); Golosi(); Avari(); Stige(); Dite(); Violenti(); Malebolge(); Pozzo(); Cocito();
    }

    void Antinferno()
    {
        // gli ignavi corrono dietro un'insegna, senza riposo
        float y = Voragine.QuotaLiscia(101.5f); var s = Nuova("Ignavi", 0.024f, 23f, 4.5f); int n = N(96);
        for (int i = 0; i < n; i++) { float a = 78f - 200f * Mathf.Pow(U, 1.35f); InGiro(s, Uno("Corre", "Corre", "Corre", "Dispera"), a, Tra(100.9f, 102.3f), y, LungoIl(a) + Tra(-12f, 12f), PELLE, 0.7f); }
        var ins = new GameObject("Insegna").transform; ins.SetParent(radice, false); girano.Add(new KeyValuePair<Transform, float>(ins, 0.024f));
        InGiroInsegna(ins, 82f, 101.6f, y);
        // la riva dell'Acheronte: le anime si accalcano aspettando la barca
        var r = Nuova("Riva dell'Acheronte"); n = N(46);
        for (int i = 0; i < n; i++) { float a = 34f + Tra(-1f, 1f) * Tra(1.5f, 15f); Anima(r, Uno("Dispera", "Invoca", "Rannicchiato", "Siede", "Cammina", "Invoca"), a, Tra(98.45f, 99.2f), Dentro(a) + Tra(-35f, 35f), PELLE, 0.6f); }
        for (int i = 0; i < N(40); i++) { float a = Tra(52f, 380f); Anima(r, Uno("Dispera", "Rannicchiato", "Siede", "Invoca"), a, Tra(98.45f, 99.1f), Dentro(a) + Tra(-40f, 40f), PELLE, 0.6f); }
        Fluido("Acheronte", 98.7f, 95.1f, -10.30f, new Color(0.030f, 0.036f, 0.040f), new Color(0.16f, 0.17f, 0.16f), Color.black, 0f, 0.10f, 0.16f, 1.1f, 0f, new Color(0.22f, 0.21f, 0.18f));
        Nebbia(95.6f, 98f, -9.6f, new Color(0.30f, 0.29f, 0.26f), 0.42f, 34, 9f, 2.2f);
        var c = Ammasso.Solo("Modelli/Caronte/Caronte", radice, 2.0f, 0f, 1.5f); c.name = "Caronte"; modelli.Add(c); figure["acheronte"] = c.transform;
        mezzi.Add(new Mezzo { t = c.transform, da = via.segni["caronte-da"], a = via.segni["caronte-a"], sotto = 0.38f });
        LuciFisse.Aggiungi(Voragine.Polare(31.5f, 97.5f, -8.6f), new Color(1f, 0.62f, 0.30f), 6f, 0.75f);
    }

    // un drappo su un'asta, davanti alla corsa
    void InGiroInsegna(Transform padre, float ang, float r, float y)
    {
        var p = Voragine.Polare(ang, r, y); var tg = new Vector3(-Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)); var v = new List<Vector3>(); var nn = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
        System.Action<Vector3, Vector3, Vector3, Vector3, Color> q = (a, b, d, e, k) => { int i = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); var no = Vector3.Cross(b - a, e - a).normalized; for (int j = 0; j < 4; j++) { nn.Add(no); c.Add(k); } t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); };
        var su = Vector3.up; var la = tg * 0.03f; q(p - la, p + la, p + la + su * 2.6f, p - la + su * 2.6f, new Color(0.35f, 0.26f, 0.17f)); var w = new Vector3(p.x, 0, p.z).normalized * 0.03f; q(p - w, p + w, p + w + su * 2.6f, p - w + su * 2.6f, new Color(0.35f, 0.26f, 0.17f));
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f, b = (i + 1) / 8f; System.Func<float, Vector3> f = x => p - tg * 1.5f * x + w * 33f * 0.16f * Mathf.Sin(x * 7f) * x; float h0 = 1.55f + 0.18f * a, h1 = 1.55f + 0.18f * b;
            q(f(a) + su * h0, f(b) + su * h1, f(b) + su * (2.55f - 0.12f * b), f(a) + su * (2.55f - 0.12f * a), new Color(0.80f, 0.76f, 0.68f) * (0.85f + 0.15f * Mathf.Cos(b * 7f)));
        }
        var m = new Mesh { name = "Insegna" }; m.SetVertices(v); m.SetNormals(nn); m.SetColors(c); m.SetTriangles(t, 0); var l0 = new List<Vector4>(); var l1 = new List<Vector4>(); for (int i = 0; i < v.Count; i++) { l0.Add(Vector4.zero); l1.Add(new Vector4(p.x, p.y, p.z, 0)); }
        m.SetUVs(0, l0); m.SetUVs(1, l1); m.RecalculateBounds(); var go = new GameObject("Drappo"); go.transform.SetParent(padre, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Statue.Materiale(1f); Statue.Pulito(mr);
    }

    void Limbo()
    {
        // «un foco ch'emisperio di tenebre vincia», il nobile castello, il prato di fresca verdura
        float ac = 50.2f, rc = 91.4f; var p = Voragine.ATerra(ac, rc, -0.25f); var c = Ammasso.Solo("Modelli/Castello/Castello", radice, 3.6f, 0f, 0.95f); c.name = "Nobile castello"; modelli.Add(c);
        var b = Ammasso.Limiti(c); float k = 7.4f / Mathf.Max(b.size.x, b.size.z); c.transform.localScale = Vector3.one * k; c.transform.rotation = Quaternion.Euler(0f, b.size.x >= b.size.z ? Dentro(ac) : LungoIl(ac), 0f); c.transform.position = p; figure["nobile-castello"] = c.transform;
        ingombri.Add(new Vector4(p.x, p.y + 1f, p.z, 2.6f));
        var oro = new Color(1f, 0.80f, 0.50f); foreach (float d in new[] { -3.4f, 0f, 3.4f }) LuciFisse.Aggiungi(Voragine.ATerra(ac + d, rc - 1.6f, 3.0f), oro, 11f, 0.62f);
        fuochi.Alone(p + Vector3.up * 1.6f, 15f, 9f, oro, 0.26f); fuochi.Alone(p + Vector3.up * 1.2f, 7f, 5f, oro, 0.24f);
        // sette cerchie basse attorno, il bel fiumicello
        var pietra = new Color(0.36f, 0.35f, 0.33f); foreach (var z in new[] { new Vector2(ac - 4.9f, ac - 0.62f), new Vector2(ac + 0.62f, ac + 4.9f) })
        {   // la cerchia merlata, aperta davanti alla porta
            mura.Cinta(rc - 2.70f, rc - 2.95f, p.y - 0.5f, p.y + 0.72f, z.x, z.y, 0.5f, 2, pietra, NUDO); for (float a = z.x + 0.18f; a < z.y - 0.05f; a += 0.36f) mura.Scatola(Voragine.Polare(a, rc - 2.82f, p.y + 0.72f), new Vector3(0.30f, 0.24f, 0.25f), Quaternion.Euler(0, Fuori(a), 0), pietra, NUDO);
            foreach (float a in new[] { z.x, z.y }) mura.Tornio(Voragine.Polare(a, rc - 2.82f, p.y - 0.5f), new[] { new Vector2(0.42f, 0f), new Vector2(0.36f, 0.4f), new Vector2(0.35f, 1.75f), new Vector2(0.44f, 1.86f), new Vector2(0.44f, 2.08f), new Vector2(0.34f, 2.08f), new Vector2(0f, 1.95f) }, 10, pietra, NUDO);
        }
        var s = Nuova("Limbo", 0, 0, 0, 1f); foreach (float a in new[] { 46.2f, 46.9f, 45.4f, 55.0f, 55.8f, 57.1f, 44.6f, 58.2f }) Anima(s, "Savio", a, Tra(89.4f, 91.0f), Dentro(a) + Tra(-70f, 70f), new Color(0.92f, 0.90f, 0.86f), 0.12f, 0.98f);
        int n = N(120); for (int i = 0; i < n; i++) { float a = Tra(0f, 360f); if (Mathf.Abs(Mathf.DeltaAngle(a, ac)) < 5f) continue; Anima(s, Uno("Cammina", "Siede", "Savio", "Rannicchiato", "Cammina", "Savio"), a, Tra(87.9f, 92.3f), Tra(0f, 360f), PELLE, 0.35f); }
        // il bosco rado del prato
        var al = Nuova("Alberi del Limbo", 0, 0, 0, 0.35f); n = N(64); for (int i = 0; i < n; i++) { float a = Tra(0f, 360f); if (Mathf.Abs(Mathf.DeltaAngle(a, ac)) < 5.5f) continue; Anima(al, Uno("AlberoA", "AlberoB", "AlberoC"), a, Tra(89.8f, 92.6f), Tra(0f, 360f), new Color(0.75f, 0.95f, 0.85f), 0.12f, Tra(1.9f, 3.2f), -0.05f, 1.6f); }
        Nebbia(88f, 92f, -16.6f, new Color(0.22f, 0.28f, 0.38f), 0.26f, 26, 9f, 1.8f);
    }

    void Lussuriosi()
    {
        // «la bufera infernal, che mai non resta»
        var s = Nuova("Bufera", 0.085f, 0, 0, 1.1f); int n = N(120); for (int i = 0; i < n; i++) Vola(s, Tra(0f, 360f), Tra(79f, 85.2f), Tra(-25.4f, -18.8f), 0.38f);
        var s2 = Nuova("Bufera interna", 0.055f, 0, 0, 1.1f); n = N(80); for (int i = 0; i < n; i++) Vola(s2, Tra(0f, 360f), Tra(68f, 78f), Tra(-27f, -20f), 0.5f);
        // Paolo e Francesca «paion sì al vento esser leggieri»
        var pf = Voragine.ATerra(69.6f, 84.4f, 2.5f); Solo("cerchio-2", "Coppia", pf, LungoIl(70f) + 150f, 1.15f, CHIARO, -0.16f); LuciFisse.Aggiungi(pf + Vector3.up * 0.8f, new Color(0.85f, 0.65f, 1f), 5.5f, 0.55f); fuochi.Alone(pf + Vector3.up * 0.3f, 5f, 4f, new Color(0.72f, 0.52f, 0.95f), 0.20f);
        // Minosse e chi aspetta il suo giudizio
        var pm = Voragine.ATerra(63.0f, 85.6f + 0.5f); pm = Voragine.ATerra(73.6f, 84.6f); Solo("minosse", "Minosse", pm, Dentro(73.6f) + 18f, 2.7f, new Color(0.92f, 0.80f, 0.78f), 0.12f); ingombri.Add(new Vector4(pm.x, pm.y + 1.2f, pm.z, 1.2f)); LuciFisse.Aggiungi(pm + new Vector3(0, 3.2f, 0), new Color(1f, 0.45f, 0.35f), 6.5f, 0.6f);
        var g = Nuova("Davanti a Minosse"); for (int i = 0; i < 9; i++) { float a = Tra(74.4f, 78.5f); Anima(g, Uno("Prostrato", "Dispera", "Invoca", "Rannicchiato"), a, Tra(82.6f, 84.6f), LungoIl(a) + 180f + Tra(-25f, 25f), PELLE, 0.5f); }
    }
    void Vola(Schiera s, float a, float r, float y, float amp)
    { var q = Quaternion.Euler(0f, LungoIl(a), 0f) * Quaternion.Euler(Tra(-32f, 24f), Tra(-20f, 20f), Tra(-55f, 55f)); s.Metti(Uno("VolaA", "VolaB", "VolaA", "VolaB") + "_L", Voragine.Polare(a, r, y), q, 0.95f * Tra(0.9f, 1.1f), Vario(new Color(0.88f, 0.80f, 0.88f)), -amp, U); }

    void Golosi()
    {
        var s = Nuova("Golosi"); int n = N(120); for (int i = 0; i < n; i++) { float a = Tra(0f, 360f); Anima(s, Uno("Supino", "Prostrato", "Rannicchiato", "Supino", "Prostrato"), a, Tra(75.7f, 79.6f), Tra(0f, 360f), FANGO, 0f, 0.88f, -0.07f, 0.9f); }
        for (int i = 0; i < 12; i++) { float a = Tra(81f, 92f); Anima(s, Uno("Supino", "Prostrato", "Rannicchiato"), a, Tra(76.4f, 79.2f), Tra(0f, 360f), FANGO, 0f, 0.88f, -0.07f, 0.9f); }
        var c = Ammasso.Solo("Modelli/Cerbero/Cerbero", radice, 2.5f, 0f, 1.6f); c.name = "Cerbero"; modelli.Add(c); float ac = 86.4f; c.transform.position = Voragine.ATerra(ac, 79.2f, -0.05f); c.transform.rotation = Quaternion.Euler(0f, Dentro(ac) + 12f, 0f); figure["cerchio-3"] = c.transform;
        ingombri.Add(new Vector4(c.transform.position.x, c.transform.position.y + 1f, c.transform.position.z, 1.5f)); LuciFisse.Aggiungi(Voragine.ATerra(ac, 77.6f, 2.8f), new Color(0.95f, 0.85f, 0.62f), 7f, 0.55f);
        // pozze nel fango
        Nebbia(76f, 80f, -35.4f, new Color(0.20f, 0.22f, 0.19f), 0.30f, 26, 8f, 1.6f);
    }

    void Avari()
    {
        // due schiere spingono massi e si scontrano in due punti del cerchio
        for (int k = 0; k < 2; k++)
        {
            float centro = 114.5f, a0 = k == 0 ? centro + 6f : centro + 186f, a1 = k == 0 ? centro + 174f : centro + 352.5f; var f = new Fronte { segno = 1f - 2f * k }; fronti[k] = f;
            for (int v = 0; v < 2; v++)
            {
                var tr = new GameObject("Schiera " + (k == 0 ? "degli avari" : "dei prodighi") + (v == 0 ? "" : " (ritorno)")).transform; tr.SetParent(radice, false); if (v == 0) f.avanti = tr; else f.indietro = tr;
                var s = Nuova(tr.name); padri[s] = tr; var m = new Ammasso("Modelli/Massi/Massi", true, 1.25f, 0f, 8); massiFronti.Add(new KeyValuePair<Ammasso, Transform>(m, tr)); var rr = new System.Random(55 + k);
                float verso = (v == 0 ? 1f : -1f) * f.segno, passo = leggero ? 7f : 4.4f;
                for (float a = a0; a < a1; a += passo) for (int q = 0; q < 2; q++)
                {
                    float aa = a + (float)rr.NextDouble() * 2.2f, r = 71.75f + q * 1.05f + (float)rr.NextDouble() * 0.3f; var p = Voragine.Polare(aa, r, Voragine.QuotaLiscia(r)); float yaw = verso > 0f ? LungoIl(aa) : LungoIl(aa) + 180f; float lato = 0.85f + 0.45f * (float)rr.NextDouble();
                    s.Metti(Lod("Spinge", p, 16f), p, Quaternion.Euler(0, yaw, 0), 0.92f, Vario(PELLE), 0f, U);
                    var pm = Voragine.Polare(aa + verso * (0.50f + lato * 0.40f), r, p.y); m.Metti(rr, pm, Quaternion.Euler(0f, 360f * (float)rr.NextDouble(), 0f), lato, 0.06f);
                }
            }
        }
        var pp = Voragine.ATerra(107.5f, 72.9f); Solo("cerchio-4", "Pluto", pp, Dentro(107.5f) + 20f, 3.3f, new Color(0.95f, 0.78f, 0.60f), 0.10f); ingombri.Add(new Vector4(pp.x, pp.y + 0.8f, pp.z, 1.2f)); LuciFisse.Aggiungi(pp + new Vector3(0, 3f, 0) - new Vector3(pp.x, 0, pp.z).normalized * 1.5f, new Color(1f, 0.72f, 0.32f), 7f, 0.7f);
        LuciAnello(72.6f, -42.0f, 15f, new Color(1f, 0.66f, 0.28f), 7f, 0.30f);
    }
    readonly Dictionary<Schiera, Transform> padri = new Dictionary<Schiera, Transform>(); readonly List<KeyValuePair<Ammasso, Transform>> massiFronti = new List<KeyValuePair<Ammasso, Transform>>();

    void Stige()
    {
        const float Y = -52.27f; Fluido("Stige", 68.4f, 63.9f, Y, new Color(0.022f, 0.032f, 0.026f), new Color(0.13f, 0.17f, 0.13f), Color.black, 0f, 0.05f, 0.14f, 1.0f, 0.55f, new Color(0.17f, 0.18f, 0.12f), 6);
        var s = Nuova("Iracondi"); int n = N(120); for (int i = 0; i < n; i++) { float a = i < N(26) ? Tra(124f, 139f) : Tra(0f, 360f); string f = Uno("Invoca", "Dispera", "Testa", "Dispera", "TestaSu", "Spinge"); float giu = f == "Testa" || f == "TestaSu" ? 0.02f : Tra(0.32f, 0.55f); Anima(s, f, a, Tra(64.7f, 67.4f), Tra(0f, 360f), FANGO, 0.5f, 0.9f, 0f, 1.0f, Y - giu); }
        // chi si percuote «con mano, con la testa e col petto e coi piedi»
        for (int i = 0; i < N(18); i++) { float a = Tra(0f, 360f), r = Tra(65f, 67f); Anima(s, "Spinge", a, r, LungoIl(a), FANGO, 0.6f, 0.9f, 0f, 1f, Y - 0.32f); Anima(s, "Dispera", a + 0.75f, r, LungoIl(a) + 180f, FANGO, 0.8f, 0.9f, 0f, 1f, Y - 0.32f); }
        Nebbia(64.5f, 67.6f, -51.6f, new Color(0.17f, 0.23f, 0.20f), 0.55f, 46, 7.5f, 1.9f);
        var b = Solo("cerchio-5", "Barca", Vector3.zero, 0f, 2.1f, new Color(0.9f, 0.86f, 0.8f), 0f); b.name = "Flegiàs"; mezzi.Add(new Mezzo { t = b, da = via.segni["flegias-da"], a = via.segni["flegias-a"], sotto = 0.30f });
    }

    void Dite()
    {
        // «le mura mi parean che ferro fosse», le torri come meschite «vermiglie come se di foco uscite fossero»
        var ferro = new Color(0.30f, 0.17f, 0.13f); float re = 62.95f, ri = 61.75f, y0 = -56f, ya = -48.7f, porta = 141.05f;
        mura.Cinta(re, ri, y0, ya, porta + 1.0f, porta + 359f, 1.5f, 5, ferro, new Vector4(0, 0.42f, 0, 0));
        mura.Cinta(re, ri, -50.6f, ya, porta - 1.0f, porta + 1.0f, 0.5f, 2, ferro, new Vector4(0, 0.42f, 0, 0));        // l'architrave sopra la porta
        for (float a = 0f; a < 359.5f; a += leggero ? 3f : 1.5f) mura.Scatola(Voragine.Polare(porta + a, re - 0.16f, ya), new Vector3(0.75f, 0.55f, 0.28f), Quaternion.Euler(0, Fuori(porta + a), 0), ferro, new Vector4(0, 0.2f, 0, 0));
        var torri = new List<float> { porta - 1.95f, porta + 1.95f }; for (float a = 15f; a < 350f; a += 15f) torri.Add(porta + a);
        int i0 = 0; foreach (float a in torri)
        {
            bool grande = i0 < 2, cupola = i0 % 3 == 2; float r = grande ? 1.05f : 0.95f, h = grande ? 10.6f : 8.9f + 1.3f * U; var p = Voragine.Polare(a, 62.35f, y0); var st = new Vector4(0, 0.5f, 0, 0); int lati = leggero ? 8 : 12;
            if (cupola) mura.Tornio(p, new[] { new Vector2(r * 1.12f, 0f), new Vector2(r, 2f), new Vector2(r * 0.94f, h * 0.55f), new Vector2(r * 0.92f, h), new Vector2(r * 1.16f, h + 0.05f), new Vector2(r * 1.16f, h + 0.3f), new Vector2(r * 1.05f, h + 0.32f), new Vector2(r * 1.10f, h + 0.75f), new Vector2(r * 0.82f, h + 1.35f), new Vector2(r * 0.35f, h + 1.75f), new Vector2(0.05f, h + 2.35f) }, lati, ferro, st);
            else
            {
                mura.Tornio(p, new[] { new Vector2(r * 1.12f, 0f), new Vector2(r, 2f), new Vector2(r * 0.94f, h * 0.55f), new Vector2(r * 0.92f, h), new Vector2(r * 1.2f, h + 0.35f), new Vector2(r * 1.2f, h + 0.7f), new Vector2(r * 0.95f, h + 0.7f), new Vector2(r * 0.95f, h + 0.35f), new Vector2(0f, h + 0.35f) }, lati, ferro, st);
                for (int k = 0; k < 6; k++) { float g = k * 60f; mura.Scatola(p + Quaternion.Euler(0, g, 0) * new Vector3(0, h + 0.68f, r * 1.07f), new Vector3(0.45f, 0.42f, 0.24f), Quaternion.Euler(0, g, 0), ferro, NUDO); }
                fuochi.Rogo(p + Vector3.up * (h + 0.5f), 1.0f, grande ? 1.9f : 1.5f, Fuochi.FUOCO, 0f, 2);
            }
            LuciFisse.Aggiungi(p + Vector3.up * (h + 2f), Fuochi.FUOCO, 10f, 0.55f); LuciFisse.Aggiungi(Voragine.Polare(a, 61.0f, -54f), new Color(1f, 0.32f, 0.08f), 6f, 0.7f); LuciFisse.Aggiungi(Voragine.Polare(a, 63.9f, -51.2f), new Color(1f, 0.32f, 0.08f), 5f, 0.5f);
            // feritoie accese
            for (int k = 0; k < 2; k++) foreach (float w in new[] { Fuori(a), Dentro(a) }) fuochi.Alone(p + Quaternion.Euler(0, w, 0) * new Vector3(0, h * (0.62f + 0.2f * k), r * 1.0f), 0.55f, 0.9f, new Color(1f, 0.50f, 0.16f), 1f);
            i0++;
        }
        // «più di mille in su le porte»: diavoli sugli spalti, e le tre Furie sulla torre rovente
        var d = Nuova("Diavoli di Dite"); foreach (float a in new[] { -8.5f, -6.6f, -4.9f, -3.6f, -0.55f, 0.6f, 3.7f, 5.1f, 6.7f, 8.8f }) d.Metti(Uno("DiavoloUncino", "DiavoloFrusta"), Voragine.Polare(porta + a, 62.4f, ya), Quaternion.Euler(0, Fuori(porta + a) + Tra(-25f, 25f), 0), Tra(0.95f, 1.15f), Vario(new Color(0.55f, 0.36f, 0.32f)), 0.5f, U);
        for (int i = 0; i < 3; i++) { var p = Voragine.Polare(porta + 1.95f, 62.35f, y0 + 11f) + Quaternion.Euler(0, i * 120f, 0) * Vector3.forward * 0.55f; d.Metti("Invoca", p, Quaternion.Euler(0, Fuori(porta) + (i - 1) * 40f, 0), 1.0f, new Color(0.75f, 0.30f, 0.26f), 0.9f, U); }
        fuochi.Alone(Voragine.Polare(porta, 61.4f, -53.4f), 5f, 5f, Fuochi.FUOCO, 0.35f); LuciFisse.Aggiungi(Voragine.Polare(porta, 60.8f, -52.4f), Fuochi.FUOCO, 7f, 1.1f); LuciFisse.Aggiungi(Voragine.Polare(porta, 63.9f, -50.6f), Fuochi.FUOCO, 6.5f, 0.8f);

        // gli eretici: tombe scoperchiate, «fiamme erano sparte per le quali eran sì del tutto accesi»
        var e = Nuova("Eretici"); var sasso = new Color(0.40f, 0.33f, 0.29f); float passo = leggero ? 12f : 6.6f; int j = 0;
        foreach (float r in new[] { 60.7f, 58.75f }) for (float a = r > 60f ? 0f : 3.3f; a < 359f; a += passo, j++)
        {
            float aa = a + Tra(-0.9f, 0.9f); var p = Voragine.ATerra(aa, r + Tra(-0.2f, 0.2f)); if (via.Vicino(p, 1.5f)) continue; var q = Quaternion.Euler(0, LungoIl(aa) + Tra(-16f, 16f), 0); p.y -= 0.08f; float L = 2.0f, W = 0.95f, H = 0.72f, T = 0.13f; var st = new Vector4(0, 0.35f, 0, 0);
            mura.Scatola(p + q * new Vector3(W / 2 - T / 2, 0, 0), new Vector3(T, H, L), q, sasso, st, 0.5f); mura.Scatola(p - q * new Vector3(W / 2 - T / 2, 0, 0), new Vector3(T, H, L), q, sasso, st, 0.5f); mura.Scatola(p + q * new Vector3(0, 0, L / 2 - T / 2), new Vector3(W, H, T), q, sasso, st, 0.5f); mura.Scatola(p - q * new Vector3(0, 0, L / 2 - T / 2), new Vector3(W, H, T), q, sasso, st, 0.5f);
            float lato = U < 0.5f ? 1f : -1f; mura.Scatola(p + q * new Vector3(lato * (W / 2 + 0.33f), -0.02f, Tra(-0.25f, 0.25f)), new Vector3(0.13f, 1.05f, L * 0.98f), q * Quaternion.Euler(0, 0, lato * 34f), sasso * 0.92f, NUDO, 0.6f);
            for (int k = 0; k < 3; k++) fuochi.Fiamma(p + q * new Vector3(0, 0.30f, (k - 1) * 0.58f), 0.75f, Tra(0.8f, 1.35f), Fuochi.FUOCO, 0.9f); fuochi.Alone(p + Vector3.up * 0.8f, 3.2f, 2.8f, Fuochi.FUOCO, 0.26f); LuciFisse.Aggiungi(p + Vector3.up * 1.2f, Fuochi.FUOCO, 4.8f, 0.85f);
            if (j % 5 == 2) e.Metti(Lod(Uno("Invoca", "Dispera"), p), p + Vector3.up * 0.18f, q * Quaternion.Euler(0, 90f * lato, 0), 0.9f, Vario(ROSSO), 0.5f, U);
        }
        // Farinata «s'ergea col petto e con la fronte»
        var pf = Voragine.ATerra(146.6f, 61.0f); Solo("cerchio-6", "Farinata", pf + Vector3.up * 0.10f, Dentro(146.6f) + 10f, 1.15f, new Color(0.95f, 0.78f, 0.66f), 0.1f); mura.Scatola(pf + Quaternion.Euler(0, LungoIl(146.6f), 0) * new Vector3(0.5f, -0.1f, 0), new Vector3(0.13f, 0.78f, 2.1f), Quaternion.Euler(0, LungoIl(146.6f), 0), sasso, new Vector4(0, 0.4f, 0, 0), 0.5f);
        mura.Scatola(pf + Quaternion.Euler(0, LungoIl(146.6f), 0) * new Vector3(-0.5f, -0.1f, 0), new Vector3(0.13f, 0.78f, 2.1f), Quaternion.Euler(0, LungoIl(146.6f), 0), sasso, new Vector4(0, 0.4f, 0, 0), 0.5f); foreach (float z in new[] { -1f, 1f }) { mura.Scatola(pf + Quaternion.Euler(0, LungoIl(146.6f), 0) * new Vector3(0, -0.1f, z), new Vector3(1.1f, 0.78f, 0.13f), Quaternion.Euler(0, LungoIl(146.6f), 0), sasso, new Vector4(0, 0.4f, 0, 0), 0.5f); fuochi.Fiamma(pf + Quaternion.Euler(0, LungoIl(146.6f), 0) * new Vector3(0, 0.3f, z * 0.6f), 0.7f, 1.1f, Fuochi.FUOCO, 0.9f); }
        LuciFisse.Aggiungi(pf + Vector3.up * 1.6f - new Vector3(pf.x, 0, pf.z).normalized * 0.8f, Fuochi.FUOCO, 5.5f, 0.9f);
    }

    void Violenti()
    {
        // Flegetonte, «la riviera del sangue»; i centauri lungo la riva
        var sangue = new Color(1f, 0.16f, 0.05f); const float Y = -64.26f; Fluido("Flegetonte", 55.4f, 52.6f, Y, new Color(0.10f, 0.006f, 0.004f), new Color(0.42f, 0.05f, 0.03f), sangue, 0.55f, 0.13f, 0.17f, 1.1f, 0.7f, new Color(0.30f, 0.10f, 0.07f)); LuciAnello(54f, -63.2f, 5f, sangue, 5.5f, 0.62f);
        var s = Nuova("Tiranni e omicidi"); int n = N(100); for (int i = 0; i < n; i++) { float a = i < N(20) ? Tra(160f, 178f) : Tra(0f, 360f); string f = Uno("Testa", "Invoca", "Dispera", "TestaSu", "Dispera"); float giu = f.StartsWith("Testa") ? 0.02f : Tra(0.30f, 0.62f); Anima(s, f, a, Tra(53.4f, 54.7f), Tra(0f, 360f), ROSSO, 0.45f, 0.9f, 0f, 0.95f, Y - giu); }
        var c = Nuova("Centauri"); float[] ac = { 172.4f, 163.2f, 160.6f, 210f, 236f, 262f, 292f, 318f, 345f, 10f, 40f, 66f, 95f, 122f, 146f }; for (int i = 0; i < ac.Length; i++) { float r = i == 0 ? 52.2f : 55.9f; Anima(c, "Centauro", ac[i], r, LungoIl(ac[i]) + (i % 3 == 0 ? 180f : 0f) + Tra(-14f, 14f), new Color(0.86f, 0.70f, 0.58f), 0.12f, 1.35f, 0f, i == 0 ? 0f : 0.9f); }
        // la selva dei suicidi: «non rami schietti, ma nodosi e 'nvolti»
        var p = Nuova("Pruni", 0, 0, 0, 0.5f); n = N(150); for (int i = 0; i < n; i++) { float a = i < N(22) ? Tra(168f, 184f) : Tra(0f, 360f); Anima(p, Uno("PrunoA", "PrunoB", "PrunoC"), a, Tra(47.7f, 50.6f), Tra(0f, 360f), new Color(0.74f, 0.66f, 0.60f), 0.05f, Tra(1.7f, 2.6f), -0.06f, 1.15f); }
        var h = Nuova("Arpie"); n = N(26); for (int i = 0; i < n; i++) { float a = i < 5 ? 173f + i * 2.3f : Tra(0f, 360f), r = Tra(47.9f, 50.5f); Anima(h, "Arpia", a, r, Tra(0f, 360f), new Color(0.72f, 0.60f, 0.54f), 0.3f, Tra(0.85f, 1.05f), Tra(1.25f, 1.9f), 1.0f); }
        for (int i = 0; i < 4; i++) { float a = 179f + i * 1.5f; Anima(s, "Corre", a, 48.4f + 0.3f * i, LungoIl(a) + 180f, PELLE, 0.7f); }
        // il sabbione: «piovean di foco dilatate falde»
        var b = Nuova("Sabbione"); n = N(96); for (int i = 0; i < n; i++) { float a = i < N(22) ? Tra(178f, 206f) : Tra(0f, 360f); int g = rnd.Next(5); if (g == 0) Anima(b, "Supino", a, Tra(44.6f, 46.2f), Tra(0f, 360f), ROSSO, 0.2f); else if (g == 1) Anima(b, Uno("Siede", "Rannicchiato"), a, Tra(43.5f, 43.9f), Dentro(a) + Tra(-20f, 20f), ROSSO, 0.4f, 0.85f, 0, 0.5f); else Anima(b, Uno("Corre", "Cammina", "Dispera"), a, Tra(44.2f, 46.1f), LungoIl(a) + Tra(-15f, 15f), ROSSO, 0.8f); }
        n = N(110); for (int i = 0; i < n; i++) { float a = Tra(0f, 360f), r = Tra(43.7f, 46.3f); var q = Voragine.ATerra(a, r); if (via.Vicino(q, 0.6f)) continue; float k = Tra(0.22f, 0.55f); fuochi.Fiamma(q, k, k * 1.6f, Fuochi.FUOCO, 0.8f); if (i % 3 == 0) { LuciFisse.Aggiungi(q + Vector3.up * 0.5f, Fuochi.FUOCO, 3.4f, 0.6f); fuochi.Alone(q + Vector3.up * 0.3f, 1.8f, 1.5f, Fuochi.FUOCO, 0.25f); } }
        // Capaneo, «quel grande che non par che curi lo 'ncendio»
        Solo("girone-7-3", "Supino", Voragine.ATerra(188.6f, 45.2f), Tra(0, 360), 1.55f, new Color(0.9f, 0.66f, 0.55f), 0f);
        // il ruscello rosso che attraversa il sabbione e cade nel burrato
        Cascata(198.5f, sangue); var pg = via.A(via.InizioVolo); Solo("burrato", "Gerione", pg, 0f, 1.42f, new Color(1f, 0.92f, 0.82f), 0f); mezzi.Add(new Mezzo { t = figure["burrato"], da = via.segni["gerione-da"], a = via.segni["gerione-a"], sotto = 0.62f, inclina = 1f });
    }

    void Cascata(float ang, Color sangue)
    {
        var pt = new List<Vector3>(); for (float r = 52.4f; r > 43.05f; r -= 0.14f) pt.Add(Voragine.ATerra(ang, r, 0.07f)); var c0 = pt[pt.Count - 1]; var dir = -new Vector3(c0.x, 0, c0.z).normalized; float yf = Voragine.QuotaArgine(41.5f) + 0.1f;
        for (int i = 1; i <= 26; i++) { float t = i / 26f, y = Mathf.Lerp(c0.y, yf, t); pt.Add(c0 + dir * (1.25f * Mathf.Sqrt(t)) + Vector3.up * (y - c0.y)); }
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color32>(); var tr = new List<int>(); var lato = new Vector3(-dir.z, 0, dir.x); float d = 0f;
        for (int i = 0; i < pt.Count; i++)
        {
            if (i > 0) d += Vector3.Distance(pt[i], pt[i - 1]); var tg = (pt[Mathf.Min(i + 1, pt.Count - 1)] - pt[Mathf.Max(i - 1, 0)]).normalized; var no = Vector3.Cross(lato, tg).normalized; if (no.y < -0.01f || (Mathf.Abs(no.y) < 0.02f && Vector3.Dot(no, dir) < 0f)) no = -no;
            for (int k = 0; k <= 4; k++) { float g = k / 4f - 0.5f; v.Add(pt[i] + lato * g * (0.95f + 0.25f * Mathf.Sin(i * 0.7f)) + (i > pt.Count - 27 ? dir * (0.18f - g * g * 0.7f) : Vector3.zero)); n.Add(no); u.Add(new Vector2(d, g * 1.1f)); c.Add(new Color32(255, 255, 255, (byte)(255f * (1f - Mathf.Abs(g) * 2f)))); }
            if (i > 0) for (int k = 0; k < 4; k++) { int q = (i - 1) * 5 + k; tr.AddRange(new[] { q, q + 1, q + 5, q + 1, q + 6, q + 5 }); }
        }
        var m = new Mesh { name = "Cascata" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateBounds();
        var go = new GameObject("Cascata del Flegetonte"); go.transform.SetParent(radice, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = MatFluido(new Color(0.13f, 0.01f, 0.006f), new Color(0.50f, 0.10f, 0.06f), sangue, 0.6f, 0.55f, 0.22f, 1f, 0f, new Color(0.45f, 0.20f, 0.14f)); Statue.Pulito(mr);
        for (int i = 0; i < 6; i++) LuciFisse.Aggiungi(Vector3.Lerp(c0, new Vector3(c0.x, yf, c0.z) + dir * 1.25f, i / 5f) + dir * 1.4f, sangue, 6.5f, 0.65f);
        for (int i = 0; i < 5; i++) fuochi.Alone(new Vector3(c0.x, yf + 0.5f, c0.z) + dir * 1.4f + new Vector3(Tra(-1f, 1f), Tra(0f, 0.8f), Tra(-1f, 1f)), 3.6f, 2.6f, new Color(0.42f, 0.14f, 0.10f), 0.5f, 1);
    }

    // ---------- Malebolge ----------

    void Malebolge()
    {
        var ferro = new Color(0.31f, 0.30f, 0.31f);
        // gli scogli: ponti in fila, di fossa in fossa; sulla sesta sono tutti crollati, tranne dove passano i poeti
        for (int k = 1; k <= Voragine.BOLGE; k++)
        {
            float ap = Cammino.AngoloPonte(k); mura.Ponte(k, ap, 0.55f, ferro, NUDO, false);
            for (int i = 0; i < 6; i++) { float a = 28f + i * 60f; if (Mathf.Abs(Mathf.DeltaAngle(a, ap)) < 6f) continue; mura.Ponte(k, a, 0.50f, ferro, NUDO, k == 6); }
        }
        for (int k = 1; k <= Voragine.BOLGE; k++) Bolgia(k);
        for (int i = 0; i < N(60); i++) { float a = Tra(0f, 360f), r = Tra(41.45f, 42.1f); var p = Voragine.ATerra(a, r); if (!via.Vicino(p, 1.2f)) massi.Metti(rnd, p, Quaternion.Euler(0, Tra(0, 360), 0), Tra(0.4f, 1.3f), 0.1f); }
    }

    void Bolgia(int k)
    {
        float rc = Voragine.RaggioBolgia(k), yf = Voragine.QuotaFossa(k), ya = Voragine.QuotaArgine(rc + 1.1f), yb = Voragine.QuotaArgine(rc - 1.1f), ap = Cammino.AngoloPonte(k), giro = 2f * Mathf.PI * rc; string id = "bolgia-" + k;
        System.Func<float, int> conta = passo => N(Mathf.RoundToInt(giro / passo)); int n; var caldo = new Color(1f, 0.52f, 0.20f);
        LuciFisse.Aggiungi(Voragine.Polare(ap + 2f, rc, ya + 1.2f), new Color(1f, 0.68f, 0.42f), 5.5f, 0.55f); if (k != 8 && k != 3 && k != 5) LuciAnello(rc, yf + 1.2f, 360f / (giro / 9f), new Color(1f, 0.62f, 0.34f), 4.5f, 0.30f);
        switch (k)
        {
            case 1:   // ruffiani e seduttori: due file in senso opposto, frustate dai diavoli
                var a1 = Nuova("Bolgia 1a", 0.014f); n = conta(3.4f); for (int i = 0; i < n; i++) { float a = Tra(0, 360); InGiro(a1, Uno("Corre", "Cammina", "Dispera"), a, rc + Tra(0.08f, 0.40f), yf, LungoIl(a), PELLE, 0.7f); }
                var a2 = Nuova("Bolgia 1b", -0.014f); for (int i = 0; i < n; i++) { float a = Tra(0, 360); InGiro(a2, Uno("Corre", "Cammina", "Dispera"), a, rc - Tra(0.08f, 0.40f), yf, LungoIl(a) + 180f, PELLE, 0.7f); }
                Diavoli("DiavoloFrusta", ap, rc + 1.12f, ya, 16, true); break;
            case 2:   // adulatori nello sterco
                Fluido("Bolgia 2", rc + 0.66f, rc - 0.66f, yf + 0.26f, new Color(0.075f, 0.050f, 0.020f), new Color(0.23f, 0.17f, 0.08f), Color.black, 0f, 0.02f, 0.30f, 0.7f, 0.5f, new Color(0.26f, 0.20f, 0.10f), 4);
                Immersi(k, conta(2.4f), rc, yf + 0.26f, FANGO, 0.30f, 0.48f); break;
            case 3:   // simoniaci: gambe fuori dai fori, piante accese
                var s3 = Nuova("Bolgia 3"); n = conta(2.6f); for (int i = 0; i < n; i++)
                { float a = i < 9 ? ap + (i - 4) * 1.75f : i * 360f / n + Tra(-0.6f, 0.6f), r = rc + Tra(-0.36f, 0.36f); var p = Voragine.Polare(a, Voragine.Vero(a, r), yf); p.y = Voragine.Quota(p); s3.Metti(Lod("Gambe", p), p, Quaternion.Euler(0, Tra(0, 360), 0), 0.98f, Vario(PELLE), 0.9f, U); var o = new Vector3(Tra(-0.05f, 0.05f), 0, 0);
                  fuochi.Fiamma(p + o + Vector3.up * 0.54f, 0.34f, 0.46f, Fuochi.FUOCO, 1f); fuochi.Alone(p + Vector3.up * 0.72f, 1.7f, 1.4f, Fuochi.FUOCO, 0.30f); if (i % 2 == 0 || i < 9) LuciFisse.Aggiungi(p + Vector3.up * 0.9f, Fuochi.FUOCO, 2.9f, 0.75f); mura.Tornio(p - Vector3.up * 0.05f, new[] { new Vector2(0.36f, 0f), new Vector2(0.33f, 0.13f), new Vector2(0.22f, 0.13f), new Vector2(0.18f, 0f) }, 8, new Color(0.42f, 0.38f, 0.36f), new Vector4(0, 0.4f, 0, 0)); }
                break;
            case 4:   // indovini col viso alle reni
                var s4 = Nuova("Bolgia 4", 0.0045f); n = conta(2.1f); for (int i = 0; i < n; i++) { float a = Tra(0, 360); InGiro(s4, "Indovino", a, rc + Tra(-0.36f, 0.36f), yf, LungoIl(a) + Tra(-14f, 14f), LIVIDO, 0.4f); } break;
            case 5:   // barattieri nella pece, i Malebranche
                Fluido("Pece", rc + 0.70f, rc - 0.70f, yf + 0.40f, new Color(0.006f, 0.005f, 0.005f), new Color(0.060f, 0.045f, 0.035f), new Color(1f, 0.34f, 0.08f), 0.10f, 0.03f, 0.32f, 1.6f, 1f, new Color(0.10f, 0.07f, 0.05f), 4); LuciAnello(rc, yf + 0.9f, 7f, caldo, 3.2f, 0.40f);
                Immersi(k, conta(4.2f), rc, yf + 0.40f, new Color(0.30f, 0.25f, 0.22f), 0.30f, 0.60f); Diavoli("DiavoloUncino", ap, rc + 1.12f, ya, 11, true); Diavoli("DiavoloUncino", ap + 12f, rc - 1.12f, yb, 9, false); break;
            case 6:   // ipocriti sotto le cappe di piombo dorate
                var s6 = Nuova("Bolgia 6", 0.003f, 0, 0, 1.1f); n = conta(1.7f); for (int i = 0; i < n; i++) { float a = i * 360f / n + Tra(-0.7f, 0.7f); InGiro(s6, "Ipocrita", a, rc + (i % 2 == 0 ? 0.20f : -0.20f) + Tra(-0.08f, 0.08f), yf, LungoIl(a), new Color(1.02f, 0.92f, 0.72f), 0.25f, 0.92f); }
                var ca = Voragine.Polare(ap + 5.5f, rc, yf + 0.05f); schiere[schiere.Count - 1].mat.SetFloat("_Contro", 1.2f); break;
            case 7:   // ladri e serpenti
                var s7 = Nuova("Bolgia 7"); n = conta(2.6f); for (int i = 0; i < n; i++) { float a = i < 10 ? ap + (i - 5) * 1.6f : Tra(0, 360); Anima(s7, Uno("Ladro", "Ladro", "Corre", "Dispera"), a, rc + Tra(-0.34f, 0.34f), Tra(0, 360), LIVIDO, 0.6f, 0.86f, 0, 0f); }
                n = conta(1.9f); for (int i = 0; i < n; i++) { float a = Tra(0, 360); Anima(s7, "Serpente", a, rc + Tra(-0.42f, 0.42f), Tra(0, 360), new Color(0.72f, 0.86f, 0.55f), 0.1f, Tra(0.75f, 1.2f), 0, 0f); } break;
            case 8:   // consiglieri fraudolenti: «di tante fiamme tutta risplendea l'ottava bolgia»
                fiammeOtto = new Fuochi(1); n = conta(1.75f); for (int i = 0; i < n; i++) { float a = i * 360f / n + Tra(-1f, 1f); var p = Voragine.Polare(a, rc + Tra(-0.34f, 0.34f), yf + 0.02f); fiammeOtto.Fiamma(p, 0.62f, Tra(1.0f, 1.45f), Fuochi.FUOCO, 1.15f); fiammeOtto.Fiamma(p, 0.34f, 0.8f, new Color(1f, 0.7f, 0.3f), 0.9f); }
                for (float a = 0; a < 360f; a += 9f) fuochi.Alone(Voragine.Polare(a, rc, yf + 0.7f), 4.2f, 2.6f, Fuochi.FUOCO, 0.24f); LuciAnello(rc, yf + 0.9f, 6f, Fuochi.FUOCO, 3.8f, 0.95f);
                var ul = Voragine.Polare(ap + 2.2f, rc, yf); fuochi.Fiamma(ul + Vector3.up * 0.02f, 0.95f, 2.1f, Fuochi.FUOCO, 1.2f); fuochi.Fiamma(ul + new Vector3(0.16f, 0.02f, 0.1f), 0.6f, 1.55f, new Color(1f, 0.6f, 0.2f), 1.1f); fuochi.Alone(ul + Vector3.up, 4f, 4f, Fuochi.FUOCO, 0.35f); break;
            case 9:   // seminatori di discordia, tagliati dalla spada
                var s9 = Nuova("Bolgia 9", 0.005f, 0, 0); n = conta(1.9f); for (int i = 0; i < n; i++) { float a = Tra(0, 360); InGiro(s9, Uno("Cammina", "Dispera", "Cammina", "Invoca"), a, rc + Tra(-0.36f, 0.36f), yf, LungoIl(a) + Tra(-14f, 14f), new Color(0.92f, 0.46f, 0.40f), 0.5f); }
                Diavoli("DiavoloUncino", ap + 2.4f, rc + 1.12f, ya, 5, true); var bb = Voragine.Polare(ap - 2.5f, rc, yf); Solo(null, "Cammina", bb, Fuori(ap), 0.95f, new Color(0.85f, 0.42f, 0.36f), 0.2f); break;
            default:  // falsari: malati a mucchi
                var s10 = Nuova("Bolgia 10"); n = conta(1.05f); for (int i = 0; i < n; i++) { float a = i < 16 ? ap + Tra(-9f, 9f) : Tra(0, 360); Anima(s10, Uno("Supino", "Prostrato", "Rannicchiato", "Siede", "Supino"), a, rc + Tra(-0.36f, 0.36f), Tra(0, 360), new Color(0.74f, 0.74f, 0.58f), 0.15f, 0.85f, 0, 0f); } break;
        }
    }
    void Immersi(int k, int n, float rc, float y, Color c, float giu0, float giu1)
    {
        var s = Nuova("Bolgia " + k); float ap = Cammino.AngoloPonte(k);
        for (int i = 0; i < n; i++) { float a = i < 8 ? ap + (i - 4) * 1.7f + 0.8f : Tra(0, 360); string f = Uno("Dispera", "Invoca", "Testa", "TestaSu", "Dispera", "Testa"); float giu = f.StartsWith("Testa") ? 0.03f : Tra(giu0, giu1); Anima(s, f, a, rc + Tra(-0.36f, 0.36f), Tra(0, 360), c, 0.4f, 0.88f, 0, 0f, y - giu); }
    }
    void Diavoli(string f, float ap, float r, float y, int quanti, bool dentro)
    {
        var s = Nuova("Diavoli " + ap); quanti = N(quanti);
        for (int i = 0; i < quanti; i++) { float a = i < 3 ? ap + (i == 0 ? 3.2f : i == 1 ? -3.4f : 7.5f) : ap + i * 360f / quanti + Tra(-5f, 5f); Anima(s, f, a, r, (dentro ? Dentro(a) : Fuori(a)) + Tra(-25f, 25f), new Color(0.50f, 0.36f, 0.33f), 0.6f, 1.02f, 0f, 0.7f); }
    }

    // ---------- il pozzo e Cocito ----------

    void Pozzo()
    {
        // «torreggiavan di mezza la persona li orribili giganti»: Nembrot col corno, Fialte incatenato, Anteo che si china
        var g = new[] { new KeyValuePair<string, float>("GiganteCorno", 194f), new KeyValuePair<string, float>("GiganteCatene", 224f), new KeyValuePair<string, float>("GiganteChino", 254f), new KeyValuePair<string, float>("GiganteCatene", 342f), new KeyValuePair<string, float>("GiganteCorno", 22f), new KeyValuePair<string, float>("GiganteCatene", 66f), new KeyValuePair<string, float>("GiganteCorno", 110f), new KeyValuePair<string, float>("GiganteCatene", 152f) };
        foreach (var k in g)
        {
            var p = Voragine.Polare(k.Value, 15.9f, -107.6f); bool chino = k.Key == "GiganteChino"; var t = Solo(chino ? "pozzo-giganti" : null, k.Key, p, chino ? LungoIl(k.Value) + 8f : k.Value < 230f && k.Value > 190f ? Fuori(k.Value) - 30f : Dentro(k.Value), chino ? 19.5f : 18.5f, chino ? new Color(0.66f, 0.63f, 0.62f) : new Color(0.50f, 0.50f, 0.52f), 0.02f); if (chino) { LuciFisse.Aggiungi(Voragine.Polare(k.Value + 38f, 18.5f, -93.5f), new Color(1f, 0.80f, 0.58f), 13f, 1.5f); LuciFisse.Aggiungi(Voragine.Polare(k.Value + 30f, 21f, -89f), new Color(1f, 0.74f, 0.50f), 11f, 0.8f); }
            Spuntone(Voragine.Polare(k.Value, 16.2f, -111.2f), 2.9f, 3.75f, new Color(0.30f, 0.33f, 0.38f), new Vector4(0, 0, 0.2f, 0.25f));      // «sotto i piè del gigante assai più bassi»
            for (float h = 1f; h < 17f; h += 3.5f) ingombri.Add(new Vector4(p.x, p.y + h, p.z, 2.7f)); LuciFisse.Aggiungi(Voragine.Polare(k.Value, 11.0f, -91f), new Color(0.62f, 0.68f, 0.80f), 13f, 0.55f); LuciFisse.Aggiungi(Voragine.Polare(k.Value + 14f, 21.5f, -91.5f), new Color(1f, 0.66f, 0.38f), 12f, 0.62f);
        }
    }

    // uno sperone di roccia col dorso piatto, che esce dalla parete del pozzo
    void Spuntone(Vector3 p, float raggio, float alto, Color col, Vector4 st)
    {
        int na = leggero ? 14 : 24, nh = 10; var q = new Vector3[(nh + 1) * na]; const float FIANCO = 0.7f;
        for (int j = 0; j <= nh; j++) for (int i = 0; i < na; i++)
        {
            float t = j / (float)nh, g = i * Mathf.PI * 2f / na, su = Mathf.Min(1f, t / FIANCO), r = (t < FIANCO ? raggio * (1.55f - 0.55f * su) : raggio * (1f - (t - FIANCO) / (1f - FIANCO))) * (1f + 0.42f * Rumore.N(p.x + Mathf.Cos(g) * 1.3f, p.z * 0.7f, Mathf.Sin(g) * 1.3f)); var d = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)); var c = p + d * r + Vector3.up * alto * su;
            c += d * (Rumore.Creste(c.x * 0.24f, c.y * 0.20f, c.z * 0.24f, 4) - 0.55f) * 1.9f * (t < FIANCO ? 1f : r / raggio) + Vector3.up * Rumore.N(c.x * 0.6f, 3f, c.z * 0.6f) * 0.22f * su; q[j * na + i] = c;
        }
        ingombri.Add(new Vector4(p.x, p.y + 1.2f, p.z, raggio * 1.15f)); int b = -1; for (int j = 0; j <= nh; j++) for (int i = 0; i < na; i++)
        {
            var n = Vector3.Cross(q[Mathf.Min(j + 1, nh) * na + i] - q[Mathf.Max(j - 1, 0) * na + i], q[j * na + (i + 1) % na] - q[j * na + (i + na - 1) % na]); n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up; int k = mura.V(q[j * na + i], n, col, 0.55f + 0.45f * j / nh, st); if (b < 0) b = k;
            if (j < nh) { int a0 = b + j * na + i, a1 = b + j * na + (i + 1) % na; mura.Tri(a0, a1, a0 + na); mura.Tri(a1, a1 + na, a0 + na); }
        }
    }

    void Cocito()
    {
        // Caina e Antenora: teste chine o levate fuori dal ghiaccio; Tolomea: volti riversi; Giudecca: corpi interi «come festuca in vetro»
        var s = Nuova("Traditori", 0, 0, 0, 1.0f); System.Action<int, float, float, string[]> teste = (n, r0, r1, f) => { for (int i = 0; i < N(n); i++) { float a = Tra(0, 360); Anima(s, Uno(f), a, Tra(r0, r1), Tra(0, 360), GELO, 0f, 0.98f, -0.04f, 0.55f); } };
        teste(70, 14.6f, 16.3f, new[] { "Testa" }); teste(64, 11.4f, 14.3f, new[] { "Testa", "Testa", "TestaSu" }); teste(40, 8.9f, 11.1f, new[] { "TestaSu" });
        // il conte Ugolino e l'arcivescovo Ruggieri, «due ghiacciati in una buca»
        var pu = Voragine.ATerra(289.6f, 13.9f); s.Metti("Testa", pu, Quaternion.Euler(0, 40f, 0), 1.15f, GELO, 0f, 0.1f); s.Metti("Testa", pu + new Vector3(0.18f, 0.24f, -0.20f), Quaternion.Euler(34f, 40f, 0), 1.2f, new Color(0.78f, 0.74f, 0.76f), 0f, 0.6f);
        var g = Nuova("Giudecca", 0, 0, 0, 0.2f); g.mat.SetFloat("_Gelo", 0.62f); g.mat.SetFloat("_Scarto", -2f); for (int i = 0; i < N(46); i++) { float a = Tra(0, 360); var p = Voragine.ATerra(a, Tra(5.6f, 9.2f), 0.02f); g.Metti(Uno("Supino", "Invoca", "Dispera", "Prostrato") + "_L", p, Quaternion.Euler(Tra(-90f, -60f), Tra(0, 360), 0), 1.0f, new Color(0.55f, 0.70f, 0.85f), 0f, U, 0.05f); }
        // Lucifero, «lo 'mperador del doloroso regno»
        var l = Ammasso.Solo("Modelli/Lucifero/Lucifero", radice, 18.5f, 0f, 1.45f, 0.35f); l.name = "Lucifero"; modelli.Add(l); l.transform.position = new Vector3(0, -114.6f, 0); l.transform.rotation = Quaternion.Euler(0, Fuori(318f), 0); figure["lucifero"] = figure["cerchio-9"] = l.transform; var pd = new GameObject("Porta di Dite").transform; pd.SetParent(radice, false); pd.position = Voragine.Polare(141.05f, 62.6f, -49.4f); figure["citta-di-dite"] = pd;
        for (float h = 0.5f; h < 14f; h += 2.4f) ingombri.Add(new Vector4(0, -111f + h, 0, 4.4f - h * 0.10f)); var gelo = new Color(0.45f, 0.72f, 1f); foreach (float a in new[] { 318f, 48f, 138f, 228f }) LuciFisse.Aggiungi(Voragine.Polare(a, 8.5f, -104.5f), gelo, 13f, 0.55f); fuochi.Alone(new Vector3(0, -104f, 0), 22f, 18f, gelo, 0.10f);
        LuciFisse.Aggiungi(Voragine.Polare(318f, 6.5f, -109.6f), new Color(0.6f, 0.85f, 1f), 7f, 0.6f);
        for (int i = 0; i < N(26); i++) { float a = Tra(0, 360), r = i % 3 == 0 ? Tra(4.6f, 5.6f) : Tra(15.6f, 16.8f); if (Mathf.Abs(Mathf.DeltaAngle(a, 318f)) < (i % 3 == 0 ? 50f : 34f)) continue; var p = Voragine.ATerra(a, r, -0.3f); if (!via.Vicino(p, 1.6f)) ghiaccio.Metti(rnd, p, Quaternion.Euler(Tra(-14f, 14f), Tra(0, 360), Tra(-14f, 14f)), Tra(1.2f, 3.2f)); }
        Nebbia(6f, 16f, -110f, new Color(0.24f, 0.33f, 0.42f), 0.36f, 22, 8f, 1.8f);
    }

    // ---------- mesh ----------

    public IEnumerator<string> Costruisci()
    {
        int i = 0; foreach (var s in schiere) { padri.TryGetValue(s, out var p); s.Costruisci(p ?? radice, spicchi, p != null); if (++i % 6 == 0) yield return "Chiamo le anime…"; }
        mura.Costruisci(radice, "Mura e ponti", roccia, spicchi); yield return "Accendo i fuochi…";
        fuochi.Costruisci(radice, "Fuochi"); if (fiammeOtto != null) fiammeOtto.Costruisci(radice, "Ottava bolgia", -0.012f);
        massi.Costruisci(radice, "Massi", spicchi); foreach (var k in massiFronti) k.Key.Costruisci(k.Value, "Massi", 3); ghiaccio.Costruisci(radice, "Ghiaccio", 3);
        foreach (var go in modelli) Ammasso.IlluminaSolo(go);
        foreach (var go in soli)
        {   // la luce dei fuochi anche sulle figure singole
            var b = go.GetComponent<Renderer>(); if (b == null) continue; var l = LuciFisse.Luce(b.bounds.center, Vector3.zero); bool alto = b.bounds.size.y > 6f;
            foreach (var f in go.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable) continue; var u = new List<Vector4>(); f.sharedMesh.GetUVs(0, u); var v = f.sharedMesh.vertices; var nn = f.sharedMesh.normals; if (u.Count != v.Length) continue;
                for (int k = 0; k < u.Count; k++) { var q = alto ? LuciFisse.Luce(go.transform.TransformPoint(v[k]), go.transform.TransformDirection(nn[k]).normalized) : l; u[k] = new Vector4(q.x, q.y, q.z, u[k].w); } f.sharedMesh.SetUVs(0, u);
            }
        }
        yield return "Accendo i fuochi…";
    }

    // ---------- ogni fotogramma ----------

    public void Aggiorna(float dist)
    {
        float t = Time.time;
        foreach (var g in girano) g.Key.rotation = Quaternion.Euler(0f, -g.Value * t * Mathf.Rad2Deg, 0f);
        // avari e prodighi: sei gradi avanti e sei indietro, voltandosi quando si urtano
        float fase = Mathf.Repeat(t / 26f, 1f); bool va = fase < 0.5f; float x = va ? fase * 2f : 2f - fase * 2f; x = Mathf.SmoothStep(0f, 1f, x) * 12f - 6f;
        foreach (var f in fronti)
        {
            if (f == null || f.avanti == null) continue; f.avanti.rotation = f.indietro.rotation = Quaternion.Euler(0f, -x * f.segno, 0f);
            if (f.avanti.gameObject.activeSelf != va) f.avanti.gameObject.SetActive(va); if (f.indietro.gameObject.activeSelf == va) f.indietro.gameObject.SetActive(!va);
        }
        foreach (var m in mezzi)
        {
            float d = Mathf.Clamp(dist, m.da, m.a); var p = via.A(d); var dir = via.Direzione(Mathf.Clamp(d, m.da + 0.7f, m.a - 0.7f)); if (m.inclina == 0f) dir.y = 0f; else dir.y *= 0.6f;
            m.t.position = p + Vector3.up * (0.05f * Mathf.Sin(t * 1.3f + m.da) - m.sotto); var q = Quaternion.LookRotation(dir); if (m.inclina > 0f) q *= Quaternion.Euler(3f * Mathf.Sin(t * 0.9f), 0f, -14f * Mathf.Clamp01(Mathf.Min(d - m.da, m.a - d) / 12f));
            else q *= Quaternion.Euler(1.2f * Mathf.Sin(t * 1.1f), 0f, 1.8f * Mathf.Sin(t * 0.9f + 1f));
            m.t.rotation = Quaternion.Slerp(m.t.rotation, q, 1f - Mathf.Exp(-4f * Time.deltaTime));
        }
    }
}
