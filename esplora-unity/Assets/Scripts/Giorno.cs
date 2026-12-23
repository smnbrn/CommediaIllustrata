using UnityEngine;

// Le ore del Purgatorio. Il viaggio dura tre giorni e tre notti: ogni luogo ha la sua ora, e il cielo gira mentre si sale.
// Il sole sorge davanti alla spiaggia, passa a settentrione (Purg. IV 55-84) e tramonta dietro il monte. Scrive i valori letti dagli shader Esplora/Purgatorio/*.
[DefaultExecutionOrder(100)]
public class Giorno : MonoBehaviour
{
    struct Ora { public float h; public Color alto, basso, vampa, sole, amb, rimb; public float largo, aria, notte, nubi; }
    static Color C(float r, float g, float b) { return new Color(r, g, b); }
    static Ora O(float h, Color alto, Color basso, Color vampa, float largo, Color sole, Color amb, Color rimb, float aria, float notte, float nubi)
    { return new Ora { h = h, alto = alto, basso = basso, vampa = vampa, largo = largo, sole = sole, amb = amb, rimb = rimb, aria = aria, notte = notte, nubi = nubi }; }
    static readonly Ora[] ORE =
    {
        /* notte    */ O( 0f, C(.012f,.022f,.060f), C(.050f,.078f,.135f), C(.05f,.07f,.10f), 5f, C(.40f,.50f,.72f), C(.150f,.195f,.320f), C(.060f,.075f,.110f), .00085f, 1f, .35f),
        /* fine     */ O( 4f, C(.018f,.034f,.090f), C(.075f,.105f,.180f), C(.06f,.08f,.12f), 5f, C(.38f,.46f,.68f), C(.165f,.210f,.340f), C(.065f,.080f,.120f), .00090f, 1f, .35f),
        /* zaffiro  */ O( 5.4f, C(.060f,.135f,.330f), C(.560f,.470f,.500f), C(.70f,.36f,.20f), 7f, C(.62f,.36f,.26f), C(.300f,.340f,.480f), C(.150f,.130f,.150f), .00100f, .45f, .60f),
        /* alba     */ O( 6.3f, C(.120f,.250f,.500f), C(.800f,.600f,.480f), C(.90f,.42f,.16f), 9f, C(1.35f,.78f,.44f), C(.360f,.390f,.500f), C(.230f,.180f,.160f), .00100f, .04f, .75f),
        /* mattina  */ O( 9f, C(.130f,.330f,.660f), C(.640f,.760f,.850f), C(.42f,.32f,.18f), 14f, C(1.28f,1.10f,.86f), C(.380f,.460f,.590f), C(.260f,.250f,.230f), .00080f, 0f, .85f),
        /* mezzodì  */ O(12f, C(.110f,.310f,.690f), C(.560f,.730f,.880f), C(.26f,.24f,.18f), 18f, C(1.30f,1.22f,1.05f), C(.390f,.480f,.620f), C(.300f,.300f,.290f), .00070f, 0f, .80f),
        /* pomerigg.*/ O(15.5f, C(.130f,.300f,.600f), C(.740f,.740f,.720f), C(.46f,.32f,.16f), 13f, C(1.34f,1.06f,.74f), C(.370f,.430f,.540f), C(.290f,.260f,.220f), .00080f, 0f, .85f),
        /* tramonto */ O(18f, C(.150f,.180f,.400f), C(.900f,.520f,.300f), C(1.00f,.40f,.12f), 8f, C(1.38f,.66f,.32f), C(.340f,.310f,.430f), C(.250f,.160f,.130f), .00105f, .05f, .90f),
        /* crepusc. */ O(19.2f, C(.050f,.075f,.210f), C(.420f,.260f,.310f), C(.55f,.22f,.14f), 6f, C(.46f,.34f,.42f), C(.230f,.235f,.370f), C(.110f,.090f,.120f), .00100f, .55f, .65f),
        /* notte    */ O(20.8f, C(.014f,.026f,.070f), C(.060f,.085f,.150f), C(.05f,.07f,.11f), 5f, C(.40f,.50f,.72f), C(.155f,.200f,.325f), C(.060f,.075f,.110f), .00085f, 1f, .35f),
        /* notte    */ O(24f, C(.012f,.022f,.060f), C(.050f,.078f,.135f), C(.05f,.07f,.10f), 5f, C(.40f,.50f,.72f), C(.150f,.195f,.320f), C(.060f,.075f,.110f), .00085f, 1f, .35f)
    };
    // ora di ogni luogo, in ore dall'inizio del primo giorno (canti I-II alba; IV 137 mezzodì; VII-VIII sera; IX 44 mattina; XII 81 mezzodì; XV 141 vespro; XVIII notte; XX-XXI giorno; XXV pomeriggio; XXVII tramonto e poi alba)
    public static readonly float[] LUOGHI = { 5.75f, 8.6f, 12f, 15.6f, 18.45f, 32.6f, 34.6f, 37.2f, 41.4f, 48f, 55.2f, 60.6f, 65.9f, 78.7f };
    public const float ALBA = 250f;      // da che parte sorge il sole: davanti alla spiaggia

    public float ora = 5.75f; float meta = 5.75f; Material cielo; Transform occhio; public Vector3 dirSole { get; private set; } public float notte { get; private set; }
    static readonly Vector4[] lp = new Vector4[4], lc = new Vector4[4];
    public static void Lampada(int i, Vector3 p, float raggio, Color c, float forza) { lp[i] = new Vector4(p.x, p.y, p.z, raggio); lc[i] = new Vector4(c.r, c.g, c.b, 0f) * forza; }

    public static Giorno Crea(GameObject dove, Camera cam)
    {
        var g = dove.AddComponent<Giorno>(); g.occhio = cam.transform; cam.clearFlags = CameraClearFlags.SolidColor; cam.farClipPlane = 2600f;
        Shader.SetGlobalTexture("_InfRumore", Resources.Load<Texture2D>("Modelli/Terra/Rumore"));
        for (int i = 0; i < 4; i++) { lp[i] = new Vector4(0, 9999f, 0, 1f); lc[i] = Vector4.zero; }
        g.cielo = new Material(Resources.Load<Shader>("Purgatorio/Cielo"));
        var st = new Vector4[8]; float[] az = { 283f, 291f, 287f, 287.5f, 236f, 244f, 252f, 262f }, al = { 27f, 26f, 33f, 20f, 38f, 44f, 37f, 48f };        // le quattro stelle a croce, poi altre chiare
        for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, 0, 0) * (Montagna.Fuori(az[i]) * Mathf.Cos(al[i] * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(al[i] * Mathf.Deg2Rad)); st[i] = new Vector4(d.x, d.y, d.z, i < 4 ? 1f : 0.35f); }
        g.cielo.SetVectorArray("_Stelle", st);
        var o = new GameObject("Cielo"); o.transform.SetParent(dove.transform, false); o.AddComponent<MeshFilter>().sharedMesh = Cupola(32, 16);
        var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = g.cielo; Statue.Pulito(r); g.Scrivi(); return g;
    }

    // una sfera vista da dentro, senza passare dalle forme di Unity (che nella build vorrebbero anche il collisore)
    static Mesh Cupola(int nx, int ny)
    {
        var v = new Vector3[(nx + 1) * (ny + 1)]; var t = new int[nx * ny * 6]; int q = 0;
        for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) { float a = x * Mathf.PI * 2f / nx, b = (y / (float)ny - 0.5f) * Mathf.PI; v[y * (nx + 1) + x] = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)); }
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int k = y * (nx + 1) + x; t[q++] = k; t[q++] = k + nx + 1; t[q++] = k + 1; t[q++] = k + 1; t[q++] = k + nx + 1; t[q++] = k + nx + 2; }
        return new Mesh { name = "Cielo", vertices = v, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 9000f) };
    }

    // fra luoghi lontani il viaggio dura giorni: con un salto il cielo prende la via più corta, senza sfogliare tutte le notti in mezzo
    public void Verso(float o) { if (Mathf.Abs(o - ora) > 16f) { float d = Mathf.Repeat(o - ora, 24f); ora = o - (d > 16f ? d - 24f : d); } meta = o; }
    public void Subito(float o) { ora = meta = o; Scrivi(); }
    void LateUpdate()
    {   // il cielo gira più in fretta se la strada è lunga, ma senza scatti
        ora = Mathf.MoveTowards(ora, meta, Time.deltaTime * Mathf.Clamp(Mathf.Abs(meta - ora) * 0.9f, 0.05f, 9f)); Scrivi();
    }

    void Scrivi()
    {
        float h = Mathf.Repeat(ora, 24f); int i = 1; while (i < ORE.Length - 1 && h > ORE[i].h) i++;
        var a = ORE[i - 1]; var b = ORE[i]; float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a.h, b.h, h));
        // sole di giorno, luna di notte: si danno il cambio quando la luce è quasi spenta
        bool luna = h < 5.1f || h > 19.6f; float g = luna ? Mathf.Repeat(h - 19.6f, 24f) / 9.5f : (h - 5.6f) / 12.8f, al = luna ? 34f + 16f * Mathf.Sin(g * Mathf.PI) : Mathf.Max(1.5f, 4f + 54f * Mathf.Sin(Mathf.Clamp01(g) * Mathf.PI));
        float az = luna ? ALBA + 70f - 120f * g : ALBA + 178f * Mathf.Clamp01(g);
        float ar = al * Mathf.Deg2Rad; var d = Montagna.Fuori(az) * Mathf.Cos(ar); d.y = Mathf.Sin(ar); dirSole = d; notte = Mathf.Lerp(a.notte, b.notte, t);
        float cambio = Mathf.Clamp01(Mathf.Min(Mathf.Abs(h - 5.1f), Mathf.Abs(h - 19.6f)) / 0.45f);
        Shader.SetGlobalVector("_PurSole", d); Shader.SetGlobalVector("_PurSoleC", (Vector4)(Color.Lerp(a.sole, b.sole, t) * cambio));
        Shader.SetGlobalVector("_PurAlto", (Vector4)Color.Lerp(a.alto, b.alto, t)); var basso = Color.Lerp(a.basso, b.basso, t); Shader.SetGlobalVector("_PurBasso", (Vector4)basso);
        Vector4 v = Color.Lerp(a.vampa, b.vampa, t) * (luna ? cambio : 1f); v.w = Mathf.Lerp(a.largo, b.largo, t); Shader.SetGlobalVector("_PurVampa", v);
        Shader.SetGlobalVector("_PurAmb", (Vector4)Color.Lerp(a.amb, b.amb, t)); Shader.SetGlobalVector("_PurRimb", (Vector4)Color.Lerp(a.rimb, b.rimb, t));
        Shader.SetGlobalVector("_InfParam", new Vector4(Mathf.Lerp(a.aria, b.aria, t), notte, Montagna.H, Time.time)); Shader.SetGlobalVectorArray("_InfLuceP", lp); Shader.SetGlobalVectorArray("_InfLuceC", lc);
        cielo.SetVector("_Disco", luna ? new Vector4(0.99985f, 1.5f * cambio, Mathf.Lerp(a.nubi, b.nubi, t), 0) : new Vector4(0.99965f, 2.2f, Mathf.Lerp(a.nubi, b.nubi, t), 0));
        if (occhio != null) occhio.GetComponent<Camera>().backgroundColor = basso;
    }
    // fumo della cornice degli iracondi: denso solo quando ci si è dentro o vicino
    public static void Fumo(float quota, float spessore, float densita) { Shader.SetGlobalVector("_PurFumo", new Vector4(quota, spessore, densita, 0)); }
}
