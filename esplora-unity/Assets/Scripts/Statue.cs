using System.Collections.Generic;
using UnityEngine;

// I mattoni delle scene dell'Inferno. Tutto finisce in poche mesh unite, divise per spicchi così ciò che sta fuori vista non si disegna:
// - Statue: le figure di Modelli/Anime/Anime.fbx (anime, diavoli, giganti, alberi), generate con strumenti/figure_inferno.py
// - Schiera: molte figure in una mesh sola (ferme, nel vento o in giro attorno alla voragine)
// - Ammasso: copie di un modello con texture (massi, sarcofagi, ghiaccio)
// - Fuochi: fiamme e bagliori
// - Muratura: mura, torri e ponti con la stessa roccia della voragine

public static class Statue
{
    /// <summary>Cartella degli shader: ogni regno ha i suoi, con lo stesso nome e la sua luce.</summary>
    public static string regno = "Inferno";
    public static Shader Ombra(string nome) { return Resources.Load<Shader>(regno + "/" + nome); }
    public class Forma { public Vector3[] v, n; public Color32[] c; public int[] t; public Bounds b; }
    static Dictionary<string, Forma> forme; static string formeDi;

    public static Forma Prendi(string nome)
    {
        if (forme == null || formeDi != regno)
        {
            forme = new Dictionary<string, Forma>(); formeDi = regno;
            var modelli = regno == "Inferno" ? new[] { Resources.Load<GameObject>("Modelli/Anime/Anime") } : Resources.LoadAll<GameObject>(regno + "/Figure");
            foreach (var pf in modelli) if (pf != null) foreach (var mf in pf.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; var mx = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix; var v = m.vertices; var n = m.normals; var c = m.colors32;
                for (int i = 0; i < v.Length; i++) { v[i] = mx.MultiplyPoint3x4(v[i]); n[i] = mx.MultiplyVector(n[i]).normalized; v[i] = new Vector3(-v[i].x, v[i].y, -v[i].z); n[i] = new Vector3(-n[i].x, n[i].y, -n[i].z); }      // il viso guarda in avanti (+z)
                if (c.Length != v.Length) { c = new Color32[v.Length]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(200, 190, 180, 255); }
                var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p);
                forme[mf.name] = new Forma { v = v, n = n, c = c, t = m.triangles, b = b };
            }
        }
        return forme.TryGetValue(nome, out var f) ? f : null;
    }
    public static bool Esiste(string nome) { return Prendi(nome) != null; }
    // la stessa figura con meno facce: «_L» a media distanza, «_M» da lontano
    public static Forma Versione(string nome, int livello)
    {
        string b = nome.EndsWith("_L") || nome.EndsWith("_M") ? nome.Substring(0, nome.Length - 2) : nome; Forma f = null;
        if (livello == 2) f = Prendi(b + "_M"); if (f == null && livello >= 1) f = Prendi(b + "_L"); return f ?? Prendi(nome);
    }

    public static Material Materiale(float contro = 0.8f)
    {
        var m = new Material(Statue.Ombra("Anima")); m.SetFloat("_Contro", contro); return m;
    }

    // una figura sola, con il suo oggetto (per quelle che si muovono)
    public static GameObject Sola(string nome, Transform padre, float scala, Color tinta, float ondeggia = 0f, float contro = 0.9f)
    {
        var go = new GameObject(nome); go.transform.SetParent(padre, false); if (Prendi(nome) == null) return go; var mat = Materiale(contro); var r = new Renderer[3]; Forma prima = null;
        for (int liv = 0; liv < 3; liv++)
        {
            var f = Versione(nome, liv); if (f == prima) { r[liv] = r[liv - 1]; continue; } prima = f; var o = go; if (liv > 0) { o = new GameObject(nome + " " + liv); o.transform.SetParent(go.transform, false); }
            var l0 = new List<Vector4>(); var l1 = new List<Vector4>(); var v = new Vector3[f.v.Length]; var c = new Color32[f.v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = f.v[i] * scala; Color k = f.c[i]; k *= tinta; k.a = 1f; c[i] = k; l0.Add(new Vector4(0, 0, 0, 0.3f)); l1.Add(new Vector4(0, 0, 0, ondeggia));
            }
            var m = new Mesh { name = nome, vertices = v, normals = f.n, colors32 = c, triangles = f.t }; m.SetUVs(0, l0); m.SetUVs(1, l1); m.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh = m; var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; Pulito(mr); r[liv] = mr;
        }
        Livelli.PerAltezza(r, Prendi(nome).b.size.y * scala, true, 13f);
        return go;
    }
    public static void Pulito(MeshRenderer r) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
    public static float Verso(Vector3 d) { return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
    public static int Spicchio(Vector3 p, int quanti) { float a = Mathf.Atan2(p.z, p.x) / (Mathf.PI * 2f); if (a < 0f) a += 1f; return Mathf.Min((int)(a * quanti), quanti - 1); }
}

public class Schiera
{
    struct Copia { public Statue.Forma f; public string nome; public Vector3 luce; public Vector3 p; public Quaternion q; public float s, amp, fase, piatto; public Color c; }
    readonly List<Copia> copie = new List<Copia>();
    public Material mat; readonly string nome; readonly float giro;
    public int Quante { get { return copie.Count; } }

    // giro: radianti al secondo attorno all'asse; vuoto: angolo (gradi) e mezza larghezza dove la schiera si dirada
    public Schiera(string nome, float giro = 0f, float vuotoAngolo = 0f, float vuotoLargo = 0f, float contro = 0.8f)
    {
        this.nome = nome; this.giro = giro; mat = Statue.Materiale(contro);
        if (giro != 0f) { mat.SetFloat("_Giro", giro); mat.SetVector("_Vuoto", new Vector4(vuotoAngolo * Mathf.Deg2Rad, vuotoLargo * Mathf.Deg2Rad, 0, 0)); }
    }

    public void Metti(string figura, Vector3 piede, Quaternion rot, float scala, Color tinta, float ampiezza, float fase, float piatto = 1f)
    {
        var f = Statue.Prendi(figura); if (f == null) return;
        copie.Add(new Copia { f = f, nome = figura, p = piede, q = rot, s = scala, amp = ampiezza, fase = fase, c = tinta, piatto = piatto });
    }

    // luce: se le figure girano, è la media di tutto l'anello
    public Transform Costruisci(Transform padre, int spicchi, bool mobile = false)
    {
        var radice = new GameObject(nome).transform; radice.SetParent(padre, false); if (copie.Count == 0) return radice;
        if (giro != 0f) spicchi = 1; float alta = 0f;
        for (int i = 0; i < copie.Count; i++)
        {
            var k = copie[i]; var centro = k.p + k.q * (Vector3.up * 0.5f * k.s); alta += k.f.b.size.y * k.s / copie.Count;
            if (giro != 0f) { k.luce = Vector3.zero; float r = new Vector2(centro.x, centro.z).magnitude; for (int j = 0; j < 24; j++) k.luce += LuciFisse.Luce(Voragine.Polare(j * 15f, r, centro.y), Vector3.zero) / 24f; }
            else k.luce = LuciFisse.Luce(centro, Vector3.zero);
            copie[i] = k;
        }
        for (int q = 0; q < spicchi; q++)
        {
            var qui = new List<Copia>(); foreach (var k in copie) if (spicchi == 1 || Statue.Spicchio(k.p, spicchi) == q) qui.Add(k); if (qui.Count == 0) continue;
            var livelli = new Renderer[3]; int prima = -1; Bounds ingombro = default(Bounds);
            for (int liv = 0; liv < 3; liv++)
            {
                int nt = 0; for (int i = 0; i < qui.Count; i++) { var k = qui[i]; k.f = Statue.Versione(k.nome, liv); qui[i] = k; nt += k.f.t.Length; }
                if (liv > 0 && nt > prima * 0.8f) { livelli[liv] = livelli[liv - 1]; continue; } prima = nt;
                livelli[liv] = Maglia(radice, nome + " " + q + (liv == 0 ? "" : " livello " + liv), qui, ref ingombro, liv == 0);
            }
            Livelli.PerAltezza(livelli, alta, mobile);
        }
        return radice;
    }

    MeshRenderer Maglia(Transform radice, string titolo, List<Copia> qui, ref Bounds ingombro, bool primo)
    {
        int nv = 0, nt = 0, iv = 0, it = 0; foreach (var k in qui) { nv += k.f.v.Length; nt += k.f.t.Length; } float rmax = 0f, ymin = 1e9f, ymax = -1e9f;
        var v = new Vector3[nv]; var n = new Vector3[nv]; var c = new Color32[nv]; var l0 = new Vector4[nv]; var l1 = new Vector4[nv]; var t = new int[nt];
        foreach (var k in qui)
        {
            int b = iv;
            for (int i = 0; i < k.f.v.Length; i++, iv++)
            {
                var d = k.q * (k.f.v[i] * k.s); d.y *= k.piatto; v[iv] = k.p + d; n[iv] = k.q * k.f.n[i];
                Color h = k.f.c[i]; h *= k.c; h.a = 1f; c[iv] = h;
                l0[iv] = new Vector4(k.luce.x, k.luce.y, k.luce.z, k.fase); l1[iv] = new Vector4(k.p.x, k.p.y, k.p.z, k.amp);
                ymin = Mathf.Min(ymin, v[iv].y); ymax = Mathf.Max(ymax, v[iv].y);
            }
            rmax = Mathf.Max(rmax, new Vector2(k.p.x, k.p.z).magnitude + k.s * 1.5f);
            for (int i = 0; i < k.f.t.Length; i++) t[it++] = b + k.f.t[i];
        }
        var m = new Mesh { name = nome, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.vertices = v; m.normals = n; m.colors32 = c; m.SetUVs(0, l0); m.SetUVs(1, l1); m.triangles = t;
        if (primo)
        {
            if (giro != 0f) ingombro = new Bounds(new Vector3(0, (ymin + ymax) * 0.5f, 0), new Vector3(rmax * 2f, ymax - ymin + 6f, rmax * 2f));
            else { m.RecalculateBounds(); ingombro = m.bounds; ingombro.Expand(3f); }
        }
        m.bounds = ingombro; m.UploadMeshData(true);
        var go = new GameObject(titolo); go.transform.SetParent(radice, false); go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; Statue.Pulito(mr); return mr;
    }
}

public class Ammasso
{
    class Parte { public Vector3[] v, n; public Vector2[] u; public int[] t; public Material m; public int im; public Bounds b; }
    struct Copia { public int parte; public Matrix4x4 m; }
    readonly List<Parte> parti = new List<Parte>(); readonly List<Copia> copie = new List<Copia>(); readonly bool varianti; Bounds tutto;
    static readonly Dictionary<Material, Material> convertiti = new Dictionary<Material, Material>();
    public readonly List<Bounds> ingombri = new List<Bounds>();
    public bool Pronto { get { return parti.Count > 0; } }
    public Vector3 Misura { get { return tutto.size; } }

    // lo stesso materiale del modello, con la luce della voragine
    public static Material Converti(Material o, float forza = 1.3f, float brina = 0f)
    {
        if (convertiti.TryGetValue(o, out var m) && m != null) return m;
        m = new Material(Statue.Ombra("Modello")); m.SetTexture("_MainTex", o.mainTexture); m.SetFloat("_Forza", forza); m.SetFloat("_Brina", brina);
        convertiti[o] = m; return m;
    }

    // varianti: ogni mesh del modello è un oggetto a sé (massi); altrimenti tutte insieme sono un oggetto solo
    public Ammasso(string risorsa, bool varianti, float forza = 1.3f, float brina = 0f, int celle = 0)
    {
        this.varianti = varianti; var origini = new List<Material>(); var pf = Resources.Load<GameObject>(risorsa); if (pf == null) return;
        foreach (var mf in pf.GetComponentsInChildren<MeshFilter>())
        {
            var mr = mf.GetComponent<MeshRenderer>(); if (mr == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var mx = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix; var s = mf.sharedMesh;
            for (int k = 0; k < s.subMeshCount; k++)
            {
                var v = s.vertices; var n = s.normals; if (n.Length != v.Length) { n = new Vector3[v.Length]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up; }
                for (int i = 0; i < v.Length; i++) { v[i] = mx.MultiplyPoint3x4(v[i]); n[i] = mx.MultiplyVector(n[i]).normalized; }
                var u = s.uv; if (u.Length != v.Length) u = new Vector2[v.Length];
                var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p);
                var mo = mr.sharedMaterials[Mathf.Min(k, mr.sharedMaterials.Length - 1)]; if (mo == null) continue;
                int im = origini.IndexOf(mo); Material mt = im >= 0 ? parti.Find(x => x.im == im).m : null;
                if (mt == null) { im = origini.Count; origini.Add(mo); mt = new Material(Converti(mo, forza, brina)); mt.SetFloat("_UsaColore", 1f); }
                var pa = new Parte { v = v, n = n, u = u, t = s.GetTriangles(k), m = mt, im = im, b = b }; if (celle > 0) Alleggerisci(pa, celle); parti.Add(pa);
                if (parti.Count == 1) tutto = b; else tutto.Encapsulate(b);
            }
        }
    }

    // unisce i vertici che cadono nella stessa cella di una griglia: meno facce, stesse coordinate della texture
    static void Alleggerisci(Parte p, int celle)
    {
        float lato = Mathf.Max(p.b.size.x, p.b.size.y, p.b.size.z) / celle; var pos = new Dictionary<int, Vector4>(); var chi = new Dictionary<long, int>(); int nv = p.v.Length; var cella = new int[nv]; var nuovo = new int[nv];
        for (int i = 0; i < nv; i++) { var q = (p.v[i] - p.b.min) / lato; cella[i] = Mathf.FloorToInt(q.x) + 64 * Mathf.FloorToInt(q.y) + 4096 * Mathf.FloorToInt(q.z); pos.TryGetValue(cella[i], out var w); pos[cella[i]] = w + new Vector4(p.v[i].x, p.v[i].y, p.v[i].z, 1f); }
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>();
        for (int i = 0; i < nv; i++)
        {
            long k = cella[i] * 1024L + (Mathf.FloorToInt(p.u[i].x * 8f) & 31) * 32 + (Mathf.FloorToInt(p.u[i].y * 8f) & 31);
            if (!chi.TryGetValue(k, out int j)) { j = v.Count; chi[k] = j; var w = pos[cella[i]]; v.Add(new Vector3(w.x, w.y, w.z) / w.w); n.Add(p.n[i]); u.Add(p.u[i]); } else n[j] += p.n[i]; nuovo[i] = j;
        }
        var t = new List<int>(); for (int i = 0; i < p.t.Length; i += 3) { int a = p.t[i], b = p.t[i + 1], c = p.t[i + 2]; if (cella[a] == cella[b] || cella[b] == cella[c] || cella[a] == cella[c]) continue; t.Add(nuovo[a]); t.Add(nuovo[b]); t.Add(nuovo[c]); }
        for (int i = 0; i < n.Count; i++) n[i] = n[i].normalized; p.v = v.ToArray(); p.n = n.ToArray(); p.u = u.ToArray(); p.t = t.ToArray();
    }

    public void Tinta(Color c) { foreach (var p in parti) p.m.SetColor("_Tint", c); }

    // lato: misura dell'oggetto lungo il suo asse più lungo in orizzontale
    public void Metti(System.Random rnd, Vector3 piede, Quaternion rot, float lato, float affondo = 0f, Vector3? schiaccia = null)
    {
        if (parti.Count == 0) return; int i0 = varianti ? rnd.Next(parti.Count) : 0, i1 = varianti ? i0 + 1 : parti.Count; var b = varianti ? parti[i0].b : tutto;
        float k = lato / Mathf.Max(b.size.x, b.size.z, 0.0001f); var s = schiaccia ?? Vector3.one;
        var m = Matrix4x4.TRS(piede - Vector3.up * affondo, rot, s * k) * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, -b.center.z));
        for (int i = i0; i < i1; i++) copie.Add(new Copia { parte = i, m = m });
        ingombri.Add(new Bounds(m.MultiplyPoint3x4(b.center), Vector3.one * lato * 0.8f));
    }

    public Transform Costruisci(Transform padre, string nome, int spicchi)
    {
        var radice = new GameObject(nome).transform; radice.SetParent(padre, false);
        var gruppi = new Dictionary<long, List<Copia>>();
        foreach (var c in copie)
        {
            long k = parti[c.parte].im * 64L + Statue.Spicchio(c.m.MultiplyPoint3x4(parti[c.parte].b.center), spicchi);
            if (!gruppi.TryGetValue(k, out var l)) gruppi[k] = l = new List<Copia>(); l.Add(c);
        }
        foreach (var l in gruppi.Values)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var h = new List<Color32>(); var t = new List<int>();
            foreach (var c in l)
            {
                var p = parti[c.parte]; int b = v.Count;
                for (int i = 0; i < p.v.Length; i++)
                {
                    var q = c.m.MultiplyPoint3x4(p.v[i]); var nn = c.m.inverse.transpose.MultiplyVector(p.n[i]).normalized; v.Add(q); n.Add(nn); u.Add(p.u[i]);
                    var f = LuciFisse.Luce(q + nn * 0.15f, nn) * 0.25f; h.Add(new Color(Mathf.Clamp01(f.x), Mathf.Clamp01(f.y), Mathf.Clamp01(f.z), 1f));
                }
                foreach (int i in p.t) t.Add(b + i);
            }
            var m = new Mesh { name = nome, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetColors(h); m.SetTriangles(t, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject(nome); go.transform.SetParent(radice, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = parti[l[0].parte].m; Statue.Pulito(mr);
        }
        return radice;
    }

    // un modello intero come oggetto a sé, con la base nell'origine e l'altezza data
    public static GameObject Solo(string risorsa, Transform padre, float altezza, float yaw, float forza = 1.4f, float brina = 0f)
    {
        var pf = Resources.Load<GameObject>(risorsa); var go = new GameObject(System.IO.Path.GetFileName(risorsa)); go.transform.SetParent(padre, false); if (pf == null) return go;
        var o = Object.Instantiate(pf, go.transform).transform; o.localPosition = Vector3.zero; o.localRotation = Quaternion.Euler(0, yaw, 0) * pf.transform.localRotation;
        var rs = o.GetComponentsInChildren<Renderer>();
        foreach (var r in rs) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] != null) { ms[i] = new Material(Converti(ms[i], forza, brina)); } r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var b = Limiti(go); float k = altezza / Mathf.Max(b.size.y, 0.0001f); o.localScale *= k; b = Limiti(go); var c = go.transform.position;
        o.position += new Vector3(c.x - b.center.x, c.y - b.min.y, c.z - b.center.z);
        return go;
    }
    public static Bounds Limiti(GameObject go) { var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
    // dopo averlo messo al suo posto: la luce dei fuochi vicini
    public static void IlluminaSolo(GameObject go, float forza = 1f)
    {
        var b = Limiti(go); var l = LuciFisse.Luce(b.center, Vector3.zero) * 0.25f * forza;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_LuceLocale")) m.SetColor("_LuceLocale", new Color(l.x, l.y, l.z, 1f));
    }
}

public class Fuochi
{
    class Lotto { public List<Vector3> v = new List<Vector3>(); public List<Vector2> u = new List<Vector2>(); public List<Vector4> d = new List<Vector4>(); public List<Color32> c = new List<Color32>(); public List<int> t = new List<int>(); }
    readonly Dictionary<int, Lotto> fiamme = new Dictionary<int, Lotto>(), aloni = new Dictionary<int, Lotto>(); readonly int spicchi; readonly System.Random rnd = new System.Random(77);
    public static readonly Color FUOCO = new Color(1f, 0.42f, 0.10f);
    public Fuochi(int spicchi) { this.spicchi = spicchi; }

    static void Quadro(Lotto l, Vector3 p, Vector4 d, Color c, float y0, float y1)
    {
        int k = l.v.Count; for (int i = 0; i < 4; i++) { l.v.Add(p); l.d.Add(d); l.c.Add(c); }
        l.u.Add(new Vector2(-0.5f, y0)); l.u.Add(new Vector2(0.5f, y0)); l.u.Add(new Vector2(0.5f, y1)); l.u.Add(new Vector2(-0.5f, y1));
        l.t.Add(k); l.t.Add(k + 1); l.t.Add(k + 2); l.t.Add(k); l.t.Add(k + 2); l.t.Add(k + 3);
    }
    Lotto Di(Dictionary<int, Lotto> x, Vector3 p) { int s = Statue.Spicchio(p, spicchi); if (!x.TryGetValue(s, out var l)) x[s] = l = new Lotto(); return l; }

    public void Fiamma(Vector3 piede, float larg, float alt, Color c, float forza = 1f)
    { Quadro(Di(fiamme, piede), piede, new Vector4(larg, alt, (float)rnd.NextDouble(), forza), c, 0f, 1f); }
    // genere 0 = bagliore, 1 = nebbia
    public void Alone(Vector3 centro, float larg, float alt, Color c, float forza, int genere = 0)
    { c.a = Mathf.Clamp01(forza); Quadro(Di(aloni, centro), centro, new Vector4(larg, alt, (float)rnd.NextDouble(), genere), c, -0.5f, 0.5f); }
    // fuoco completo: qualche lingua, il bagliore e la luce sulla roccia
    public void Rogo(Vector3 piede, float larg, float alt, Color c, float luce, int lingue = 3)
    {
        for (int i = 0; i < lingue; i++)
        {
            var o = new Vector3((float)rnd.NextDouble() - 0.5f, 0f, (float)rnd.NextDouble() - 0.5f) * larg * (i == 0 ? 0f : 0.7f); float k = i == 0 ? 1f : 0.55f + 0.35f * (float)rnd.NextDouble();
            Fiamma(piede + o, larg * (i == 0 ? 0.85f : 0.6f), alt * k, c, 1f);
        }
        Alone(piede + Vector3.up * alt * 0.45f, alt * 3.2f, alt * 3.2f, c, 0.30f);
        if (luce > 0f) LuciFisse.Aggiungi(piede + Vector3.up * alt * 0.8f, c, luce, 1.15f);
    }

    public Transform Costruisci(Transform padre, string nome, float giro = 0f)
    {
        var radice = new GameObject(nome).transform; radice.SetParent(padre, false);
        var mf = new Material(Statue.Ombra("Fiamma")); mf.SetFloat("_Giro", giro); var ma = new Material(Statue.Ombra("Alone"));
        foreach (var l in fiamme.Values) Fai(radice, nome + " fiamme", l, mf, giro != 0f);
        foreach (var l in aloni.Values) Fai(radice, nome + " aloni", l, ma, giro != 0f);
        return radice;
    }
    static void Fai(Transform padre, string nome, Lotto l, Material mat, bool gira)
    {
        var m = new Mesh { name = nome, indexFormat = l.v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(l.v); m.SetUVs(0, l.u); m.SetUVs(1, l.d); m.SetColors(l.c); m.SetTriangles(l.t, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(5f);
        if (gira) { float r = Mathf.Max(b.extents.x, b.extents.z) + 4f; b = new Bounds(new Vector3(0, b.center.y, 0), new Vector3(r * 2f, b.size.y, r * 2f)); }
        m.bounds = b; m.UploadMeshData(true);
        var go = new GameObject(nome); go.transform.SetParent(padre, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; Statue.Pulito(mr);
    }
}

public class Muratura
{
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<Vector4> s = new List<Vector4>(); readonly List<int> t = new List<int>();

    public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }
    public int V(Vector3 p, Vector3 nn, Color col, float ao, Vector4 st)
    {
        float m = 1f + 0.22f * Rumore.N(p.x * 0.7f, p.y * 0.7f, p.z * 0.7f); col *= m; col.a = ao; v.Add(p); n.Add(nn); c.Add(col); s.Add(st); return v.Count - 1;
    }
    public void Quadro(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 nn, Color col, Vector4 st, float aoGiu, float aoSu)
    {
        int i = V(a, nn, col, aoGiu, st); V(b, nn, col, aoGiu, st); V(d, nn, col, aoSu, st); V(e, nn, col, aoSu, st);
        t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
    }
    // scatola con la base in 'piede'
    public void Scatola(Vector3 piede, Vector3 dim, Quaternion q, Color col, Vector4 st, float aoGiu = 0.7f, float aoSu = 1f)
    {
        Vector3 x = q * Vector3.right * dim.x * 0.5f, y = q * Vector3.up * dim.y, z = q * Vector3.forward * dim.z * 0.5f;
        Vector3[] g = { piede - x - z, piede + x - z, piede + x + z, piede - x + z };
        for (int i = 0; i < 4; i++) { var a = g[i]; var b = g[(i + 1) % 4]; Quadro(a, b, b + y, a + y, Vector3.Cross(y, b - a).normalized, col, st, aoGiu, aoSu); }
        Quadro(g[0] + y, g[1] + y, g[2] + y, g[3] + y, q * Vector3.up, col, st, aoSu, aoSu);
        Quadro(g[3], g[2], g[1], g[0], q * Vector3.down, col, st, aoGiu * 0.6f, aoGiu * 0.6f);
    }
    // una figura di Anime.fbx fatta di roccia: il suo colore diventa l'ombra delle cavità
    public void Scolpita(string figura, Vector3 p, Quaternion q, Vector3 scala, Color col, Vector4 st, float bianco)
    {
        var f = Statue.Prendi(figura); if (f == null) return; int b = v.Count; var inv = new Vector3(1f / scala.x, 1f / scala.y, 1f / scala.z);
        for (int i = 0; i < f.v.Length; i++) V(p + q * Vector3.Scale(f.v[i], scala), (q * Vector3.Scale(f.n[i], inv)).normalized, col, Mathf.Clamp01(f.c[i].r / 255f / bianco), st);
        foreach (int i in f.t) t.Add(b + i);
    }
    // superficie di rivoluzione: coppie (raggio, quota) dal basso all'alto
    public void Tornio(Vector3 piede, Vector2[] prof, int lati, Color col, Vector4 st, float aoGiu = 0.6f)
    {
        float h = Mathf.Max(0.01f, prof[prof.Length - 1].y - prof[0].y);
        for (int k = 0; k < prof.Length - 1; k++)
        {
            Vector2 d = prof[k + 1] - prof[k]; if (d.sqrMagnitude < 1e-8f) continue; Vector2 nn = new Vector2(d.y, -d.x).normalized; int b = v.Count;
            for (int i = 0; i <= lati; i++)
            {
                float a = i / (float)lati * Mathf.PI * 2f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var no = u * nn.x + Vector3.up * nn.y;
                V(piede + u * prof[k].x + Vector3.up * prof[k].y, no, col, Mathf.Lerp(aoGiu, 1f, (prof[k].y - prof[0].y) / h), st);
                V(piede + u * prof[k + 1].x + Vector3.up * prof[k + 1].y, no, col, Mathf.Lerp(aoGiu, 1f, (prof[k + 1].y - prof[0].y) / h), st);
            }
            for (int i = 0; i < lati; i++) { int q = b + i * 2; t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3); t.Add(q + 2); }
        }
    }
    // muro curvo attorno all'asse, da a0 ad a1 gradi
    public void Cinta(float rEst, float rInt, float y0, float y1, float a0, float a1, float passo, int strati, Color col, Vector4 st)
    {
        int na = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / passo));
        for (int i = 0; i < na; i++)
        {
            float p = Mathf.Lerp(a0, a1, i / (float)na), q = Mathf.Lerp(a0, a1, (i + 1) / (float)na); var np = Voragine.Polare((p + q) * 0.5f, 1f, 0f);
            for (int k = 0; k < strati; k++)
            {
                float ya = Mathf.Lerp(y0, y1, k / (float)strati), yb = Mathf.Lerp(y0, y1, (k + 1) / (float)strati), oa = Mathf.Lerp(0.55f, 1f, k / (float)strati), ob = Mathf.Lerp(0.55f, 1f, (k + 1) / (float)strati);
                Quadro(Voragine.Polare(p, rEst, ya), Voragine.Polare(q, rEst, ya), Voragine.Polare(q, rEst, yb), Voragine.Polare(p, rEst, yb), np, col, st, oa, ob);
                Quadro(Voragine.Polare(q, rInt, ya), Voragine.Polare(p, rInt, ya), Voragine.Polare(p, rInt, yb), Voragine.Polare(q, rInt, yb), -np, col, st, oa, ob);
            }
            Quadro(Voragine.Polare(p, rEst, y1), Voragine.Polare(q, rEst, y1), Voragine.Polare(q, rInt, y1), Voragine.Polare(p, rInt, y1), Vector3.up, col, st, 1f, 1f);
        }
        foreach (float a in new[] { a0, a1 })
        {
            float se = a == a0 ? -1f : 1f; var tg = new Vector3(-Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad)) * se;
            Quadro(Voragine.Polare(a, rInt, y0), Voragine.Polare(a, rEst, y0), Voragine.Polare(a, rEst, y1), Voragine.Polare(a, rInt, y1), tg, col, st, 0.6f, 1f);
        }
    }
    // ponte ad arco sopra la bolgia k; meta: solo i monconi
    public void Ponte(int k, float ang, float mezza, Color col, Vector4 st, bool rotto)
    {
        const int N = 12; var tg = new Vector3(-Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)) * mezza; float rc = Voragine.RaggioBolgia(k); var ra = Voragine.Polare(ang, 1f, 0f);
        for (int i = 0; i < N; i++)
        {
            float t0 = i / (float)N, t1 = (i + 1) / (float)N; if (rotto && t0 > 0.24f && t1 < 0.80f) continue;
            float y0 = Cammino.AltezzaPonte(k, t0), y1 = Cammino.AltezzaPonte(k, t1); float s0 = 0.20f + 1.15f * Mathf.Pow(Mathf.Abs(t0 * 2f - 1f), 2.4f), s1 = 0.20f + 1.15f * Mathf.Pow(Mathf.Abs(t1 * 2f - 1f), 2.4f);
            Vector3 a = Voragine.Polare(ang, rc + 1.2f - 2.4f * t0, y0), b = Voragine.Polare(ang, rc + 1.2f - 2.4f * t1, y1), da = Vector3.up * s0, db = Vector3.up * s1;
            Quadro(a - tg, b - tg, b + tg, a + tg, Vector3.up, col, st, 1f, 1f);
            Quadro(a - tg - da, b - tg - db, b - tg, a - tg, -tg.normalized, col, st, 0.7f, 1f); Quadro(b + tg - db, a + tg - da, a + tg, b + tg, tg.normalized, col, st, 0.7f, 1f);
            Quadro(b - tg - db, a - tg - da, a + tg - da, b + tg - db, Vector3.down, col, st, 0.45f, 0.45f);
            // sponde basse
            foreach (float w in new[] { -1f, 1f })
            {
                var o = tg * w; var o2 = tg * w * 0.80f; var al = Vector3.up * 0.13f;
                Quadro(a + o2, b + o2, b + o2 + al, a + o2 + al, -tg.normalized * w, col, st, 0.8f, 1f); Quadro(a + o2 + al, b + o2 + al, b + o + al, a + o + al, Vector3.up, col * 1.1f, st, 1f, 1f);
                Quadro(a + o, b + o, b + o + al, a + o + al, tg.normalized * w, col, st, 1f, 1f);
            }
            if (rotto && (i == 2 || i == N - 3)) { var q = i == 2 ? b : a; var dq = i == 2 ? db : da; Quadro(q - tg - dq, q + tg - dq, q + tg, q - tg, i == 2 ? -ra : ra, col * 0.8f, st, 0.6f, 0.9f); }
        }
    }

    public Transform Costruisci(Transform padre, string nome, Material mat, int spicchi)
    {
        var radice = new GameObject(nome).transform; radice.SetParent(padre, false); var gr = new List<int>[spicchi]; for (int i = 0; i < spicchi; i++) gr[i] = new List<int>();
        for (int i = 0; i < t.Count; i += 3) { var g = gr[Statue.Spicchio(v[t[i]], spicchi)]; g.Add(t[i]); g.Add(t[i + 1]); g.Add(t[i + 2]); }
        foreach (var g in gr)
        {
            if (g.Count == 0) continue; var mappa = new Dictionary<int, int>(); var vv = new List<Vector3>(); var nn = new List<Vector3>(); var cc = new List<Color32>(); var l0 = new List<Vector4>(); var l1 = new List<Vector4>(); var tt = new List<int>(g.Count);
            foreach (int i in g)
            {
                if (!mappa.TryGetValue(i, out int k))
                {
                    k = vv.Count; mappa[i] = k; vv.Add(v[i]); nn.Add(n[i]); cc.Add(c[i]); l1.Add(s[i]);
                    var f = LuciFisse.Luce(v[i] + n[i] * 0.2f, n[i]); l0.Add(new Vector4(f.x, f.y, f.z, Mathf.Sin(v[i].x * 0.31f)));
                }
                tt.Add(k);
            }
            var m = new Mesh { name = nome, indexFormat = vv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(vv); m.SetNormals(nn); m.SetColors(cc); m.SetUVs(0, l0); m.SetUVs(1, l1); m.SetTriangles(tt, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject(nome); go.transform.SetParent(radice, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; Statue.Pulito(mr);
        }
        return radice;
    }
}
