using UnityEngine;

// L'aria dell'Inferno: a ogni quota un colore di foschia e una luce. Scrive i valori che gli shader Esplora/Inferno/* leggono.
[DefaultExecutionOrder(100)]
public class Atmosfera : MonoBehaviour
{
    struct Strato { public float y; public Color aria, luce; public float denso; }
    static Strato S(float y, float ar, float ag, float ab, float lr, float lg, float lb, float denso = 1f)
    { return new Strato { y = y, aria = new Color(ar, ag, ab), luce = new Color(lr, lg, lb), denso = denso }; }

    static readonly Strato[] STRATI =
    {
        /* bocca    */ S(   0f, 0.085f, 0.090f, 0.115f, 0.46f, 0.47f, 0.52f, 0.8f),
        /* ignavi   */ S(  -7f, 0.110f, 0.105f, 0.098f, 0.45f, 0.43f, 0.40f),
        /* limbo    */ S( -16f, 0.095f, 0.112f, 0.140f, 0.41f, 0.44f, 0.50f, 0.85f),
        /* lussuria */ S( -26f, 0.115f, 0.095f, 0.140f, 0.42f, 0.38f, 0.47f, 1.05f),
        /* gola     */ S( -35f, 0.092f, 0.100f, 0.092f, 0.36f, 0.38f, 0.35f, 1.25f),
        /* avarizia */ S( -43f, 0.150f, 0.118f, 0.078f, 0.48f, 0.42f, 0.32f),
        /* stige    */ S( -51f, 0.080f, 0.108f, 0.100f, 0.34f, 0.40f, 0.38f, 1.30f),
        /* eretici  */ S( -55f, 0.190f, 0.090f, 0.050f, 0.42f, 0.30f, 0.24f),
        /* violenti */ S( -65f, 0.170f, 0.068f, 0.048f, 0.42f, 0.29f, 0.25f),
        /* burrato  */ S( -79f, 0.090f, 0.060f, 0.054f, 0.28f, 0.24f, 0.235f),
        /* bolge    */ S( -94f, 0.085f, 0.076f, 0.068f, 0.25f, 0.245f, 0.245f),
        /* pozzo    */ S(-102f, 0.085f, 0.105f, 0.130f, 0.30f, 0.34f, 0.40f),
        /* cocito   */ S(-111f, 0.095f, 0.145f, 0.200f, 0.30f, 0.38f, 0.48f, 1.15f),
        /* fondo    */ S(-112f, 0.095f, 0.145f, 0.200f, 0.30f, 0.38f, 0.48f, 1.15f)
    };

    static readonly Vector4[] lp = new Vector4[4], lc = new Vector4[4];
    static int idParam, idP, idC;
    public float Dentro { get; private set; }     // 0 = fuori, 1 = ben dentro la voragine
    public Transform volta;
    Transform occhio;

    public static readonly Vector3 LUNA = new Vector3(-0.62f, 0.46f, 0.36f).normalized;

    static Strato Leggi(float y)
    {
        for (int i = 1; i < STRATI.Length; i++)
            if (y >= STRATI[i].y)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(STRATI[i - 1].y, STRATI[i].y, y)); var a = STRATI[i - 1]; var b = STRATI[i];
                return new Strato { y = y, aria = Color.Lerp(a.aria, b.aria, t), luce = Color.Lerp(a.luce, b.luce, t), denso = Mathf.Lerp(a.denso, b.denso, t) };
            }
        return STRATI[STRATI.Length - 1];
    }
    public static Color Aria(float y) { return Leggi(y).aria; }

    public static Atmosfera Crea(GameObject dove, Camera cam)
    {
        var a = dove.GetComponent<Atmosfera>(); if (a == null) a = dove.AddComponent<Atmosfera>();
        a.occhio = cam.transform;
        var t = new Texture2D(128, 2, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Atmosfera" };
        for (int x = 0; x < 128; x++)
        {
            var s = Leggi(-Voragine.FONDO * (x + 0.5f) / 128f);
            t.SetPixel(x, 0, s.aria); t.SetPixel(x, 1, s.luce);
        }
        t.Apply(false, true);
        Shader.SetGlobalTexture("_InfAtmo", t);
        Shader.SetGlobalTexture("_InfRumore", Resources.Load<Texture2D>("Modelli/Terra/Rumore"));
        Shader.SetGlobalVector("_InfLuna", LUNA); Shader.SetGlobalVector("_InfLunaC", new Vector4(0.74f, 0.86f, 1.14f, 1f));
        Shader.SetGlobalVector("_InfNotte", new Vector4(0.080f, 0.098f, 0.155f, 1f));
        Shader.SetGlobalVector("_InfAlba", Superficie.LUCE_ALBA.normalized);
        idParam = Shader.PropertyToID("_InfParam"); idP = Shader.PropertyToID("_InfLuceP"); idC = Shader.PropertyToID("_InfLuceC");
        for (int i = 0; i < 4; i++) { lp[i] = new Vector4(0, 9999f, 0, 1f); lc[i] = Vector4.zero; }
        a.Scrivi();
        return a;
    }

    // luci che si muovono: 0 = la lanterna dei poeti, 1..3 libere
    public static void Lampada(int i, Vector3 p, float raggio, Color c, float forza) { lp[i] = new Vector4(p.x, p.y, p.z, raggio); lc[i] = new Vector4(c.r, c.g, c.b, 0f) * forza; }

    void LateUpdate() { Scrivi(); }

    void Scrivi()
    {
        if (occhio == null) return;
        var p = occhio.position; float r = new Vector2(p.x, p.z).magnitude;
        Dentro = r < Voragine.R + 2f ? Mathf.Clamp01((-p.y - 1f) / 9f) : 0f;
        // da fuori la foschia è rada (si vede fino al fondo); da dentro cresce e cambia col cerchio
        float fuori = Mathf.Lerp(0.0021f, 0.0052f, Mathf.Clamp01(1f - p.y / 60f));
        float d = Mathf.Lerp(fuori, 0.0125f * Leggi(p.y).denso, Mathf.SmoothStep(0f, 1f, Dentro));
        Shader.SetGlobalVector(idParam, new Vector4(d, Dentro, Voragine.FONDO, Time.time));
        Shader.SetGlobalVectorArray(idP, lp); Shader.SetGlobalVectorArray(idC, lc);
        if (volta != null) volta.position = p;
    }

    // la cupola del cielo: una sfera attorno alla camera
    public static Transform CreaVolta(Transform padre, Vector3 alba)
    {
        var go = new GameObject("Volta"); go.transform.SetParent(padre, false); go.transform.localScale = Vector3.one * 900f;
        const int A = 48, B = 24; var v = new Vector3[(A + 1) * (B + 1)]; var t = new int[A * B * 6]; int q = 0;
        for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++)
        {
            float a = i / (float)A * Mathf.PI * 2f, b = (j / (float)B - 0.5f) * Mathf.PI;
            v[j * (A + 1) + i] = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
            if (i < A && j < B) { int k = j * (A + 1) + i; t[q++] = k; t[q++] = k + 1; t[q++] = k + A + 1; t[q++] = k + 1; t[q++] = k + A + 2; t[q++] = k + A + 1; }
        }
        var m = new Mesh { name = "Volta", vertices = v, triangles = t }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = new Material(Resources.Load<Shader>("Inferno/Volta")); mr.sharedMaterial.SetVector("_Alba", alba);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }
}
