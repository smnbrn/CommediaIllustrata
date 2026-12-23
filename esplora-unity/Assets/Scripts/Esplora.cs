#if UNITY_WEBGL && !UNITY_EDITOR
#define UI_HTML   // nel browser barra, pannello ed etichette sono HTML (esplora/index.html), nello stile del sito; nell'editor resta l'IMGUI
#endif
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// L'Inferno in 3D: mette insieme la voragine (Voragine.cs), le scene dei cerchi (Gironi.cs), la superficie (Superficie.cs), l'aria e la luce
// (Atmosfera.cs, Meteore.cs, PostEffetti.cs) e gestisce viaggio, inquadrature, suono e interfaccia.
// I testi non stanno nel codice: luoghi, scene e tavole si leggono da data/luoghi.json e data/inferno/canto-NN.json.
public class Esplora : MonoBehaviour
{
    const int NUM_CANTI = 34;
    const int MAX_TEXTURE = 8;
    const string SITO = "https://smnbrn.github.io/CommediaIllustrata/";

    class Segnaposto { public Luogo luogo; public Vector3 terra, pos; public Material mat; public GameObject go; public Color colore; public float dist, visto; public bool coperto; public Rect etichetta; }

    // un'inquadratura: yaw rispetto allo sguardo verso la parete (0 = la camera sta dalla parte del vuoto; -90 = guarda avanti lungo il cammino), quanto verso la figura del luogo
    struct Scatto { public float yaw, pitch, dist, alto, figura; }
    static Scatto Sc(float yaw, float pitch, float dist, float alto = 1.1f, float figura = 0f) { return new Scatto { yaw = yaw, pitch = pitch, dist = dist, alto = alto, figura = figura }; }
    static readonly Dictionary<string, Scatto> SCATTI = new Dictionary<string, Scatto>
    {
        { "selva-oscura", Sc(-60f, 9f, 9f, 1.8f) }, { "colle", Sc(0f, 7f, 14f, 4f) }, { "porta-inferno", Sc(-24f, 5f, 13f, 3.4f) },
        { "vestibolo", Sc(-76f, 13f, 9f, 1.0f) }, { "acheronte", Sc(40f, 14f, 10f, 1.0f) }, { "cerchio-1", Sc(-58f, 17f, 12f, 1.5f) }, { "nobile-castello", Sc(-8f, 17f, 12.5f, 1.4f, 0.75f) },
        { "cerchio-2", Sc(-48f, 9f, 9f, 1.9f, 0.45f) }, { "cerchio-3", Sc(-20f, 15f, 8.5f, 1.0f, 0.6f) }, { "cerchio-4", Sc(-4f, 13f, 8.2f, 1.2f, 0.3f) }, { "cerchio-5", Sc(-62f, 15f, 9.5f, 1.3f) },
        { "citta-di-dite", Sc(126f, 13f, 9f, 1.8f, 0.45f) }, { "cerchio-6", Sc(-26f, 17f, 7.2f, 0.9f, 0.5f) }, { "cerchio-7", Sc(58f, 27f, 10f, 0.8f) }, { "girone-7-1", Sc(-58f, 19f, 9f, 0.7f) },
        { "girone-7-2", Sc(-46f, 17f, 7.5f, 1.2f) }, { "girone-7-3", Sc(-52f, 20f, 9.5f, 0.9f) }, { "burrato", Sc(-97f, 18f, 9.5f, 0.6f, 0.4f) }, { "cerchio-8", Sc(26f, 13f, 10.5f, 1.7f) },
        { "bolgia-10", Sc(-104f, 24f, 7.4f, 0.8f) }, { "pozzo-giganti", Sc(98f, 1f, 13f, 5.0f, 0.30f) }, { "cerchio-9", Sc(55f, 9f, 9.5f, 1.9f) }, { "caina", Sc(-20f, 15f, 7.2f, 0.7f) }, { "antenora", Sc(-62f, 19f, 6.5f, 0.5f) }, { "tolomea", Sc(-70f, 24f, 6.5f, 0.3f) },
        { "giudecca", Sc(-95f, 30f, 6.5f, 0.2f) }, { "lucifero", Sc(180f, -7f, 13f, 2.0f, 0.62f) }, { "natural-burella", Sc(156f, 5f, 8.6f, 3.0f, 0.15f) }
    };
    static readonly Scatto DI_BOLGIA = Sc(-52f, 31f, 6.6f, 0.1f), DI_CASO = Sc(-40f, 17f, 9.5f);

    CameraOrbita cam; Camera occhio; Atmosfera aria; PostEffetti effetti;
    readonly Cammino via = new Cammino(); Gironi gironi; Superficie superficie; Meteore meteore; Material matSentiero;
    readonly List<Segnaposto> segnaposti = new List<Segnaposto>(); List<Segnaposto> perOrdine = new List<Segnaposto>();
    readonly Dictionary<string, List<RiferimentoScena>> scenePerLuogo = new Dictionary<string, List<RiferimentoScena>>();
    Segnaposto selezionato, precedente; string stato = "Carico i dati…"; bool pronto, leggero;

    // i due poeti
    Transform dante, virgilio; float distPercorsa; Segnaposto lume;
    // la porta e il coperchio
    float iscrizioneFino; bool coperchioAperto, eraAperto, eraOltre; float coperchioT; int idxPorta = -1;
    bool vistaIntera = true, giraPiano = true;
    // viaggio
    bool inViaggio; int prossimo = 1; float sosta, tempoSosta;
    const float VELOCITA = 5.4f, SECONDI_PER_SCENA = 4.5f;
    // suono d'ambiente (StreamingAssets/Audio, due voci per la dissolvenza incrociata): parte al primo tocco, il tasto lo spegne
    AudioSource[] voci; AudioClip[] tracce; bool[] tracceInCaricamento; bool suonoAvviato, suonoAcceso = true; int vocePrincipale, tracciaCorrente = -1;
    static readonly string[] NOMI_TRACCE = { "The_Surreal_Truth", "Infestation_in_the_Control_Room", "Final_Captains_Log", "Cage_of_the_Cryptid", "The_Depths_of_Hell" };
    static readonly int[] TRACCIA_PER_CERCHIO = { 0, 0, 1, 1, 2, 2, 3, 3, 3, 4 };
    // tavole
    readonly Dictionary<string, Texture2D> texture = new Dictionary<string, Texture2D>();
    readonly Queue<string> ordineTexture = new Queue<string>();
    readonly HashSet<string> inCaricamento = new HashSet<string>();
    readonly HashSet<string> fallite = new HashSet<string>();
    int idxScena; float tCiclo;
    bool pannelloAperto; Segnaposto selezionatoPannello;

    // ---------- indirizzi ----------

    string RadiceSito()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return new Uri(new Uri(Application.absoluteURL), "../").ToString();
#else
        return "file:///" + Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..")).Replace('\\', '/') + "/";
#endif
    }

    string UrlLettura(string indirizzo)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return new Uri(new Uri(Application.absoluteURL), "../index.html#" + indirizzo).ToString();
#else
        return SITO + "index.html#" + indirizzo;
#endif
    }

    string UrlTavola(Tavola t)
    {
        string u = string.IsNullOrEmpty(t.miniatura) ? t.url : t.miniatura;
        bool stretto = Screen.width / ScalaGui() < 560f || Screen.height > Screen.width;
        if (stretto)
        {
            u = u.Replace("/960px-", "/500px-").Replace("-960.jpg", "-500.jpg");
        }
        return u.StartsWith("http") ? u : RadiceSito() + u;
    }

    // ---------- avvio ----------

    void Awake()
    {
        leggero = Application.isMobilePlatform;
        occhio = Camera.main;
        if (occhio == null) { var g = new GameObject("Main Camera") { tag = "MainCamera" }; occhio = g.AddComponent<Camera>(); }
        occhio.clearFlags = CameraClearFlags.SolidColor; occhio.backgroundColor = new Color(0.035f, 0.040f, 0.065f);
        occhio.nearClipPlane = 0.12f; occhio.farClipPlane = 1700f; occhio.fieldOfView = 52f; occhio.allowHDR = true; occhio.allowMSAA = true;
        QualitySettings.shadows = ShadowQuality.Disable; RenderSettings.fog = false;
        if (occhio.GetComponent<AudioListener>() == null) occhio.gameObject.AddComponent<AudioListener>();
        cam = occhio.GetComponent<CameraOrbita>(); if (cam == null) cam = occhio.gameObject.AddComponent<CameraOrbita>();
        cam.distMin = 2.2f; cam.distMax = 340f; cam.raggioMax = 165f; cam.yMin = -111f; cam.yMax = 40f; cam.altoMin = -35f; cam.morbidezza = 1.5f;
        VistaIntera(); cam.yaw = cam.yawTarget; cam.Subito();
        effetti = occhio.GetComponent<PostEffetti>(); if (effetti == null) effetti = occhio.gameObject.AddComponent<PostEffetti>(); Gradino(leggero ? 2 : 0); attesa = 3f;
    }

    IEnumerator Start()
    {
        string baseUrl = RadiceSito() + "data/"; FileLuoghi fl = null;
        using (var rq = UnityWebRequest.Get(baseUrl + "luoghi.json"))
        {
            yield return rq.SendWebRequest();
            if (rq.result != UnityWebRequest.Result.Success) { stato = "Errore: luoghi.json non si carica (" + rq.error + ")"; yield break; }
            fl = JsonUtility.FromJson<FileLuoghi>(rq.downloadHandler.text);
        }
        yield return StartCoroutine(Costruisci(fl.luoghi));
        stato = "";

        // le scene dei canti: servono per sapere cosa accade in ogni luogo
        for (int n = 1; n <= NUM_CANTI; n++)
            using (var rq = UnityWebRequest.Get($"{baseUrl}inferno/canto-{n:00}.json"))
            {
                yield return rq.SendWebRequest();
                if (rq.result != UnityWebRequest.Result.Success) continue;
                var fc = JsonUtility.FromJson<FileCanto>(rq.downloadHandler.text); if (fc == null || fc.scene == null) continue;
                foreach (var s in fc.scene)
                {
                    if (string.IsNullOrEmpty(s.luogo_id)) continue;
                    if (!scenePerLuogo.TryGetValue(s.luogo_id, out var lista)) scenePerLuogo[s.luogo_id] = lista = new List<RiferimentoScena>();
                    lista.Add(new RiferimentoScena { canto = n, scena = s });
                }
            }
    }

    IEnumerator Costruisci(Luogo[] luoghi)
    {
        stato = "Scavo la voragine…"; yield return null;
        Voragine.Prepara(); LuciFisse.Svuota(); Livelli.Svuota(); Livelli.vista = leggero ? 0.65f : 1f; aria = Atmosfera.Crea(gameObject, occhio); var roccia = Voragine.MaterialeRoccia();
        via.Traccia(Superficie.SELVA, Superficie.COLLE, Superficie.PuntoPorta);
        gironi = new Gironi(transform, via, roccia, leggero); superficie = new Superficie(transform, roccia, leggero);
        superficie.Sguardi = () =>
        {   // dalla selva alla porta la camera resta sgombra di alberi
            var l = new List<KeyValuePair<Vector3, Vector3>>(); foreach (var id in new[] { "selva-oscura", "colle", "porta-inferno" })
            {
                var x = SCATTI[id]; float d = via.tappe[id]; var a = via.A(d); var h = id == "porta-inferno" ? superficie.CentroPorta - a : id == "colle" ? superficie.CentroColle - a : via.Direzione(d + 1f); h.y = 0f;
                l.Add(new KeyValuePair<Vector3, Vector3>(a, a - Quaternion.Euler(0f, Statue.Verso(h) + x.yaw, 0f) * Vector3.forward * (x.dist * 1.5f)));
            }
            return l;
        };
        gironi.Disponi(); superficie.Disponi(via); yield return null;
        foreach (var passi in new[] { superficie.Costruisci(), Voragine.Costruisci(transform, roccia, leggero), gironi.Costruisci() })
            while (passi.MoveNext()) { stato = passi.Current; yield return null; }
        aria.volta = transform.Find("Superficie/Volta"); meteore = new Meteore(transform, leggero); meteore.Braci(superficie.Bocca);

        // segnaposti e ordine di discesa
        var quadro = Quadretto(); var sh = Resources.Load<Shader>("Inferno/Segno");
        foreach (var l in luoghi)
        {
            if (!via.tappe.TryGetValue(l.id, out float d)) { Debug.LogWarning("[Esplora] Luogo senza posto nel cammino: " + l.id); continue; }
            var s = new Segnaposto { luogo = l, dist = d, terra = via.A(d), colore = ColoreMarcatore(l), mat = new Material(sh) };
            s.pos = s.terra + Vector3.up * (l.id.StartsWith("bolgia") ? 1.7f : l.ordine <= 3 ? 4f : 2.1f);
            s.mat.SetColor("_Colore", s.colore); s.mat.SetFloat("_Lato", l.tipo == "zona" ? 0.7f : 1f); s.go = Oggetto(l.id, quadro, s.mat); s.go.transform.position = s.pos; segnaposti.Add(s);
        }
        perOrdine = new List<Segnaposto>(segnaposti); perOrdine.Sort((a, b) => a.luogo.ordine.CompareTo(b.luogo.ordine));
        idxPorta = perOrdine.FindIndex(x => x.luogo.id == "porta-inferno");

        CreaSentiero();
        dante = Statue.Sola("Dante", transform, 1f, new Color(0.80f, 0.70f, 0.68f), 0f, 0.7f).transform; virgilio = Statue.Sola("Virgilio", transform, 1.04f, new Color(0.74f, 0.73f, 0.72f), 0f, 0.7f).transform;
        lume = new Segnaposto { mat = new Material(sh), colore = new Color(1f, 0.78f, 0.42f) }; lume.mat.SetColor("_Colore", lume.colore); lume.mat.SetFloat("_Scelto", 1f); lume.mat.SetFloat("_Lato", 0.8f); lume.go = Oggetto("Lume di Dante", quadro, lume.mat);

        cam.Ostacolo = p => p.y < 30f && (p.y < Voragine.Quota(p) + 0.45f || (superficie.Apertura < 0.5f && Mathf.Abs(p.y) < 0.9f && SuCoperchio(p)));
        cam.Tratto = Tratto;
        pronto = true; VistaIntera();
    }

    static Mesh Quadretto()
    {
        var m = new Mesh { name = "Quadro", vertices = new[] { Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 6f); return m;
    }
    GameObject Oggetto(string nome, Mesh m, Material mat)
    { var go = new GameObject(nome); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Statue.Pulito(r); return go; }

    static Color ColoreMarcatore(Luogo l)
    {
        switch (l.tipo)
        {
            case "cerchio": return new Color(1f, 0.80f, 0.38f);
            case "zona": return new Color(1f, 0.58f, 0.32f);
            case "soglia": return new Color(0.95f, 0.92f, 0.86f);
            case "fiume": return new Color(0.50f, 0.74f, 1f);
            default: return new Color(0.70f, 0.90f, 0.62f);
        }
    }

    // il filo di luce del cammino
    void CreaSentiero()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float passo = leggero ? 0.9f : 0.5f;
        for (float d = 0f; d < via.Lunghezza; d += passo)
        {
            var p = via.A(d); var dir = via.Direzione(d); var lato = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0, dir.z)).normalized; if (lato.sqrMagnitude < 0.1f) lato = Vector3.right; int k = v.Count;
            v.Add(p + Vector3.up * 0.05f); v.Add(p + Vector3.up * 0.05f); n.Add(lato); n.Add(lato); u.Add(new Vector2(d, -1f)); u.Add(new Vector2(d, 1f)); if (k > 0) if (Mathf.Abs(dir.y) < 0.72f) t.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k });
        }
        var m = new Mesh { name = "Sentiero" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds();
        matSentiero = new Material(Resources.Load<Shader>("Inferno/Sentiero")); Oggetto("Sentiero", m, matSentiero);
    }

    // ---------- camera ----------

    static bool SuCoperchio(Vector3 p) { return p.x * p.x + p.z * p.z < (Voragine.R + 2f) * (Voragine.R + 2f); }

    bool Solido(Vector3 p)
    {
        if (p.y > 32f) return false;
        if (superficie.Apertura < 0.5f && !coperchioAperto && Mathf.Abs(p.y) < 0.7f && SuCoperchio(p)) return true;      // mentre si apre non ferma più la camera
        float q = Voragine.Quota(p.x, p.z); if (p.y < q + 0.28f) return true;
        float r = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (r < Voragine.R - 1f && Voragine.QuotaLiscia(r + 1.5f) > p.y + 1.2f) return true;      // le rocce sporgono dalle pareti
        if (!inViaggio && p.y > -56f && p.y < -47.8f && r > 61.2f && r < 63.5f) return true;      // le mura di Dite (in viaggio si passa dalla porta)
        foreach (var g in gironi.ingombri) if ((p - (Vector3)g).sqrMagnitude < g.w * g.w) return true;
        if (p.y > -3f && superficie.Dentro(p)) return true;
        if (p.y > -3f) foreach (var g in superficie.ingombri) if ((p - (Vector3)g).sqrMagnitude < g.w * g.w) return true;
        return false;
    }

    // quanto è libera la visuale dal punto guardato verso la camera; se il punto stesso è accanto a una roccia, si parte da dove si libera
    float Tratto(Vector3 da, Vector3 a)
    {
        float l = Vector3.Distance(da, a), d = 0f; if (l < 0.01f) return l; var dir = (a - da) / l; bool libero = false;
        while (d < l)
        {
            bool s = Solido(da + dir * d); if (!s) libero = true; else if (libero || d > 5f) return Mathf.Max(1.0f, d - 0.45f);
            d += d < 30f ? 0.4f : d * 0.02f;
        }
        return l;
    }

    // schermi stretti (telefono in verticale): si guarda da più lontano
    float Allarga() { return Mathf.Clamp(1.25f / Mathf.Max(occhio.aspect, 0.3f), 1f, 1.7f); }

    void VistaIntera()
    {
        vistaIntera = true; giraPiano = true; cam.automatica = true; bool aperto = superficie != null && coperchioAperto;
        // chiuso: la porta nella rupe, con la selva attorno; aperto: tutta la voragine dall'alto
        // su un telefono in verticale si sale di più e si guarda più dall'alto, così l'orlo ci sta tutto
        float alto = Mathf.InverseLerp(1f, 0.46f, occhio.aspect); cam.distMax = Mathf.Lerp(340f, 480f, alto);
        cam.bersaglio = aperto ? new Vector3(0, -38f, 0) : Superficie.SuPorta; cam.distTarget = aperto ? 205f * Mathf.Clamp(1.25f / Mathf.Max(occhio.aspect, 0.3f), 1f, 2.3f) : 46f * Allarga(); cam.pitchTarget = aperto ? Mathf.Lerp(47f, 60f, alto) : 7f; cam.yawTarget = aperto ? cam.yaw : YawPorta(); if (cam.distTarget > cam.distMax) cam.distTarget = cam.distMax;
    }

    float tempoGiro; float YawPorta() { return Statue.Verso(-Superficie.PuntoPorta) - 14f + 24f * Mathf.Sin(tempoGiro * 0.16f); }

    Scatto ScattoDi(Segnaposto s) { return SCATTI.TryGetValue(s.luogo.id, out var x) ? x : s.luogo.id.StartsWith("bolgia") ? DI_BOLGIA : DI_CASO; }

    void Inquadra(Segnaposto s, float dondolo, bool prendi = true)
    {
        var x = ScattoDi(s); var p = s.terra + Vector3.up * x.alto;
        if (x.figura > 0f && gironi.figure.TryGetValue(s.luogo.id, out var f)) { var b = Ammasso.Limiti(f.gameObject); p = Vector3.Lerp(p, b.center, x.figura); }
        Vector3 fuori = s.luogo.ordine <= 3 ? DirezioneFuori(s) : new Vector3(s.terra.x, 0, s.terra.z);
        if (prendi) cam.automatica = true; vistaIntera = false; cam.bersaglio = p; cam.yawTarget = Statue.Verso(fuori) + x.yaw + dondolo; cam.pitchTarget = x.pitch; cam.distTarget = x.dist * Allarga();
    }
    // in superficie si guarda nella direzione del cammino
    Vector3 DirezioneFuori(Segnaposto s) { var d = s.luogo.id == "porta-inferno" ? superficie.CentroPorta - s.terra : s.luogo.id == "colle" ? superficie.CentroColle - s.terra : via.Direzione(s.dist + 1f); d.y = 0; return d; }

    // il soggetto sta al centro dello spazio libero dal pannello: la pagina dice quanto schermo copre (frazioni da destra e dal basso)
    Vector2 riquadro, riquadroOra;
    public void Riquadro(string s) { var p = s.Split(','); if (p.Length == 2) { float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out riquadro.x); float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out riquadro.y); } }
    void SpostaCentro()
    {
        riquadroOra = Vector2.Lerp(riquadroOra, riquadro, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime)); occhio.ResetProjectionMatrix();
        if (riquadroOra.sqrMagnitude < 0.00002f) return; var m = occhio.projectionMatrix; m[0, 2] = Mathf.Clamp(riquadroOra.x, 0f, 0.6f); m[1, 2] = -Mathf.Clamp(riquadroOra.y, 0f, 0.7f); occhio.projectionMatrix = m;
    }

    // ---------- logica ----------

    void Seleziona(Segnaposto s)
    {
        inViaggio = false; selezionato = s; giraPiano = false; if (s == null) return;
        distPercorsa = s.dist; if (s.luogo.ordine > 3) coperchioAperto = true; else coperchioAperto = coperchioAperto && s.luogo.ordine == 3;
        tempoSosta = 0f; durataApri = 1.5f; Inquadra(s, 0f); cam.Volo();
    }
    float durataApri = 2.6f; bool saltato;

    bool Visibile(Vector3 p)
    {
        var da = cam.transform.position; bool chiuso = superficie.Apertura < 0.5f; if (chiuso && (p.y < -0.5f && SuCoperchio(p)) != (da.y < 0f && SuCoperchio(da))) return false;
        return !Voragine.Coperto(da, p);
    }

    // vero se il tocco cade sul modello della caverna (il suo ingombro, visto dalla camera)
    bool ClicSuPorta(Vector2 schermo)
    {
        if (superficie.Caverna == null) return false; var b = Ammasso.Limiti(superficie.Caverna.gameObject); b.Expand(-2f);
        return b.IntersectRay(occhio.ScreenPointToRay(schermo)) && Visibile(superficie.Bocca + Vector3.up * 3f);
    }

    Segnaposto PiuVicinoAlTocco(Vector2 schermo, float soglia)
    {
        Segnaposto best = null; float bd = soglia;
        foreach (var s in segnaposti)
        {
            if (s.visto < 0.3f) continue; if (s.etichetta.width > 1f && s.etichetta.Contains(schermo)) return s;
            Vector3 sp = occhio.WorldToScreenPoint(s.pos); if (sp.z <= 0) continue; float d = ((Vector2)sp - schermo).magnitude; if (d < bd) { bd = d; best = s; }
        }
        return best;
    }

    // ---------- viaggio cinematografico ----------

    void AvviaViaggio()
    {
        if (!pronto) return; float fine = perOrdine[perOrdine.Count - 1].dist; if (distPercorsa >= fine - 0.1f) distPercorsa = 0f;
        prossimo = 1; while (prossimo < perOrdine.Count && perOrdine[prossimo].dist <= distPercorsa + 0.01f) prossimo++;
        coperchioAperto = distPercorsa >= perOrdine[idxPorta].dist - 0.01f; inViaggio = true; giraPiano = false; cam.automatica = true; cam.yawTarget = cam.yaw;
        if (selezionato == null) selezionato = perOrdine[Mathf.Max(prossimo - 1, 0)];
        sosta = Mathf.Abs(perOrdine[prossimo - 1].dist - distPercorsa) < 0.05f ? DurataSosta(perOrdine[prossimo - 1]) * 0.6f : 0f; tempoSosta = 0f; if (sosta > 0f && (cam.transform.position - selezionato.pos).magnitude > 24f) { sosta += 2f; Inquadra(selezionato, 0f); cam.Volo(); }
    }

    void SaltaAvanti()
    {
        if (!inViaggio) return; if (sosta > 0f) { sosta = 0f; return; }          // durante una sosta: riparte subito
        if (prossimo < perOrdine.Count) { distPercorsa = perOrdine[prossimo].dist - 0.001f; saltato = true; }     // in cammino: arriva subito al prossimo luogo
    }

    float DurataSosta(Segnaposto s)
    { int n = scenePerLuogo.TryGetValue(s.luogo.id, out var l) ? l.Count : 0; return n == 0 ? 4.5f : Mathf.Clamp(n * SECONDI_PER_SCENA, 6f, 18f); }

    void AvanzaViaggio()
    {
        // se si trascina la vista il viaggio continua e la camera segue i poeti da dove la si è messa, fino alla tappa successiva
        if (sosta > 0f) { sosta -= Time.deltaTime; tempoSosta += Time.deltaTime; if (selezionato != null) Inquadra(selezionato, 16f * Mathf.Sin(tempoSosta * 0.22f), false); return; }
        if (prossimo >= perOrdine.Count) { inViaggio = false; selezionato = null; VistaIntera(); return; }

        float restante = perOrdine[prossimo].dist - distPercorsa, fatta = distPercorsa - perOrdine[prossimo - 1].dist; float fattore = 0.30f + 0.70f * Mathf.Clamp01(Mathf.Min(restante, fatta + 0.8f) / 4f);     // parte e arriva piano
        distPercorsa += VELOCITA * via.Passo(distPercorsa) * fattore * Time.deltaTime;
        if (distPercorsa >= perOrdine[prossimo].dist) { distPercorsa = perOrdine[prossimo].dist; selezionato = perOrdine[prossimo]; sosta = DurataSosta(selezionato); tempoSosta = 0f; prossimo++; cam.automatica = true; if (saltato) { saltato = false; Inquadra(selezionato, 0f); cam.Volo(); } return; }

        // in cammino: dietro i poeti, dalla parte del vuoto; in volo su Gerione più lontano e più in alto
        var p = via.A(distPercorsa); var dir = via.Direzione(distPercorsa); var h = new Vector3(dir.x, 0, dir.z).normalized; var fuori = new Vector3(p.x, 0, p.z).normalized; bool dentro = distPercorsa > via.InizioVoragine, volo = distPercorsa > via.InizioVolo && distPercorsa < via.FineVolo;
        var mira = dentro ? (volo ? h * 0.9f + fuori * 0.35f : h * 0.72f + fuori * 0.45f) : h; cam.bersaglio = p + Vector3.up * (dentro ? 1.0f : 1.6f) + h * 0.8f; cam.yawTarget = Statue.Verso(mira);
        cam.pitchTarget = volo ? 21f : dentro ? 17f + Mathf.Clamp(-dir.y, 0f, 0.7f) * 16f : 11f; cam.distTarget = (volo ? 12f : dentro ? 7.6f : 11f) * Allarga();
        // due passaggi stretti: la porta di Dite si guarda dall'alto, oltre le mura; Anteo che posa i poeti, dal mezzo del ghiaccio
        float g = Tratto("citta-di-dite", 6.5f), an = Tratto("pozzo-giganti", via.tappe["cerchio-9"] - via.tappe["pozzo-giganti"]);
        if (g > 0f) { cam.yawTarget = Statue.Verso(Vector3.Slerp(mira.normalized, fuori, g)); cam.pitchTarget = Mathf.Lerp(cam.pitchTarget, 50f, g); cam.distTarget = Mathf.Lerp(cam.distTarget, 11.5f * Allarga(), g); }
        if (an > 0f) { cam.yawTarget = Statue.Verso(fuori) + 30f; cam.pitchTarget = 7f; cam.distTarget = 10f; cam.bersaglio = p + Vector3.up * 2.4f; }
    }

    // 0..1..0 lungo il tratto di cammino che comincia a una tappa
    float Tratto(string id, float lungo) { float t = (distPercorsa - via.tappe[id]) / lungo; return t <= 0f || t >= 1f ? 0f : Mathf.Clamp01(Mathf.Min(t * 5f, (1f - t) * 2.5f)); }

    void MettiPoeti()
    {
        float t = Time.time, d = distPercorsa; bool cammina = inViaggio && sosta <= 0f && !SuUnMezzo(d);
        Posa(dante, d - 0.15f, -0.16f, cammina ? Mathf.Abs(Mathf.Sin(d * 3.6f)) * 0.035f : 0f, cammina ? Mathf.Sin(d * 3.6f) * 2.2f : Mathf.Sin(t * 0.8f) * 0.5f);
        Posa(virgilio, d + 0.72f, 0.18f, cammina ? Mathf.Abs(Mathf.Sin(d * 3.6f + 1f)) * 0.035f : 0f, cammina ? Mathf.Sin(d * 3.6f + 1f) * 2.2f : Mathf.Sin(t * 0.7f + 2f) * 0.5f);
        var p = dante.position; Atmosfera.Lampada(0, p + Vector3.up * 1.5f + dante.forward * 0.5f, 8.5f, new Color(1f, 0.74f, 0.42f), 0.80f + 0.05f * Mathf.Sin(t * 7f));
        lume.go.transform.position = p + Vector3.up * 1.3f; float lont = Vector3.Distance(cam.transform.position, p); lume.mat.SetFloat("_Visto", pronto && (selezionato != null || inViaggio) ? Mathf.Clamp01((lont - 24f) / 20f) : 0f);
    }
    bool SuUnMezzo(float d) { foreach (var m in gironi.mezzi) if (d > m.da && d < m.a) return true; return false; }
    void Posa(Transform x, float d, float lato, float su, float rolla)
    {
        d = Mathf.Clamp(d, 0f, via.Lunghezza); var dir = via.Direzione(d); dir.y = 0; if (dir.sqrMagnitude < 0.001f) dir = x.forward; dir.Normalize(); x.position = via.A(d) + Vector3.Cross(Vector3.up, dir) * lato + Vector3.up * su;
        x.rotation = Quaternion.Slerp(x.rotation, Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, rolla), 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    void Update()
    {
        InviaUi(); if (!pronto) return;
        if (!cam.automatica) giraPiano = false; if (cam.Mosso) { inViaggio = false; vistaIntera = false; }   // ci si sposta con la tastiera: il viaggio va in pausa
        if (inViaggio) AvanzaViaggio();
        else if (vistaIntera && giraPiano) { if (coperchioAperto) cam.yawTarget += Time.deltaTime * 2.2f; else { tempoGiro += Time.deltaTime; cam.yawTarget = YawPorta(); } }
        else if (selezionato != null && cam.automatica) { tempoSosta += Time.deltaTime; Inquadra(selezionato, 14f * Mathf.Sin(tempoSosta * 0.2f)); }

        effetti.saturazione = Mathf.Lerp(0.88f, 0.70f, Mathf.InverseLerp(15f, 90f, cam.transform.position.y));      // dall'alto i cerchi non devono sembrare un arcobaleno
        MettiPoeti(); gironi.Aggiorna(distPercorsa); meteore.Aggiorna(cam.transform.position); matSentiero.SetFloat("_Fatto", distPercorsa); AggiornaSuono(); AggiornaCoperchio(); Adatta();

        if (cam.ClicEseguito && !SuGui(cam.PosizioneClic))
        {
            var s = PiuVicinoAlTocco(cam.PosizioneClic, 34f * ScalaGui());
            if (vistaIntera && !coperchioAperto && (s != null ? s.luogo.id == "porta-inferno" : ClicSuPorta(cam.PosizioneClic))) ApriChiudi();      // l'invito dell'inizio: si apre l'abisso, visto dall'alto
            else if (s != null) { Seleziona(s); if (s.luogo.id == "porta-inferno") { ApriChiudi(); } }
            else if (ClicSuPorta(cam.PosizioneClic)) ApriChiudi();
        }

        // cambio di luogo: si riparte dalla prima scena; in viaggio le scene scorrono da sole
        if (selezionato != precedente) { precedente = selezionato; idxScena = 0; tCiclo = 0f; }
        if (inViaggio && selezionato != null && scenePerLuogo.TryGetValue(selezionato.luogo.id, out var sc) && sc.Count > 1)
        { tCiclo += Time.deltaTime; if (tCiclo > SECONDI_PER_SCENA) { tCiclo = 0f; idxScena = (idxScena + 1) % sc.Count; } }
    }

    void LateUpdate() { if (!pronto) return; Livelli.Aggiorna(cam.transform.position); SpostaCentro(); AggiornaSegni(); InviaEtichette(); }

    // la caverna apre e chiude l'abisso e mostra l'iscrizione della porta
    // a porta chiusa l'Inferno sotto la terra non si disegna
    List<GameObject> sotto; bool nascosto;
    void Nascondi(bool si)
    {
        if (sotto == null) { sotto = new List<GameObject> { gironi.Tutto }; foreach (Transform t in transform.Find("Voragine")) if (t.name.StartsWith("Dite") || t.name.StartsWith("Malebolge") || t.name.StartsWith("Cocito")) sotto.Add(t.gameObject); }
        if (si == nascosto) return; nascosto = si; foreach (var g in sotto) g.SetActive(!si);
    }
    void ApriChiudi() { bool intera = vistaIntera || selezionato == null; inViaggio = false; coperchioAperto = !coperchioAperto; iscrizioneFino = Time.unscaledTime + 3.2f; durataApri = coperchioAperto ? 4.2f : 2.2f; if (intera && cam.automatica) { VistaIntera(); cam.Volo(coperchioAperto ? 1.1f : 0f, coperchioAperto ? 0f : 10f); } }

    void AggiornaCoperchio()
    {
        bool oltre = distPercorsa >= perOrdine[idxPorta].dist - 0.01f; if (inViaggio && oltre != eraOltre) { durataApri = 2.6f; coperchioAperto = oltre; if (oltre) iscrizioneFino = Time.unscaledTime + 4.5f; } eraOltre = oltre;
        if (coperchioAperto && !eraAperto) { meteore.Eruzione(); cam.scossa = 0.8f; } eraAperto = coperchioAperto;
        coperchioT = Mathf.MoveTowards(coperchioT, coperchioAperto ? 1f : 0f, Time.deltaTime / durataApri); superficie.Apri(coperchioT); Nascondi(coperchioT <= 0.001f);
    }

    // segnaposti: si spengono dietro la roccia e quando si è molto vicini
    int giroSegni;
    void AggiornaSegni()
    {
        for (int i = 0; i < 6 && segnaposti.Count > 0; i++) { giroSegni = (giroSegni + 1) % segnaposti.Count; var s = segnaposti[giroSegni]; s.coperto = !Visibile(s.pos); }
        var o = cam.transform.position;
        foreach (var s in segnaposti)
        {
            bool sel = s == selezionato; float d = Vector3.Distance(o, s.pos); float v = s.coperto ? 0f : Mathf.Clamp01((d - 5f) / 6f); if (d > 30f && s.luogo.tipo == "zona" && !sel) v *= Mathf.Clamp01((70f - d) / 25f); if (inViaggio) v *= sel ? 0f : 0.45f; else if (sel && cam.automatica && !vistaIntera) v = 0f;     // il luogo inquadrato non ha bisogno del segno
            s.visto = Mathf.MoveTowards(s.visto, v, Time.unscaledDeltaTime * 4f); s.mat.SetFloat("_Visto", s.visto); s.mat.SetFloat("_Scelto", sel ? 1f : 0f); bool a = s.visto > 0.01f; if (s.go.activeSelf != a) s.go.SetActive(a);
        }
    }

    // se il dispositivo fatica si toglie qualcosa, un gradino per volta: antialias (4x, 2x, niente), bagliori larghi, punti da disegnare.
    // Se due gradini di fila non servono a niente si rimettono: il limite è altrove (per esempio il risparmio energetico del browser)
    static readonly float[] SOGLIA = { 50f, 46f, 38f, 38f, 28f };
    float tempoFps, fpsPrima = -1f, fpsMinimi = 60f, attesa = 3f; int fotogrammi, gradino, inutili;
    void Gradino(int g)
    {
        gradino = g; QualitySettings.antiAliasing = g >= 2 ? 0 : g == 1 ? 2 : 4; effetti.livelli = g >= 3 ? 3 : leggero ? 4 : 6; attesa = 1.5f;
#if UI_HTML
        EsploraRisoluzione(g >= 5 ? 0.65f : g == 4 ? 0.8f : 1f);
#endif
    }
    void Adatta()
    {
        if (attesa > 0f) { attesa -= Time.unscaledDeltaTime; tempoFps = 0f; fotogrammi = 0; return; }
        tempoFps += Time.unscaledDeltaTime; fotogrammi++; if (tempoFps < 2.5f) return; float fps = fotogrammi / tempoFps; tempoFps = 0f; fotogrammi = 0; if (!Application.isFocused) { fpsPrima = -1f; return; }
        // da pochissimi a tanti fotogrammi in un attimo: era il browser a frenare (finestra coperta), non il dispositivo. Si torna alla qualità piena
        if (fpsMinimi < 8f && fps > 45f) { fpsMinimi = 60f; fpsPrima = -1f; inutili = 0; if (gradino > (leggero ? 2 : 0)) Gradino(leggero ? 2 : 0); return; }
        fpsMinimi = Mathf.Min(fps, fpsMinimi * 2.5f);
        if (fpsPrima > 0f) { inutili = fps > fpsPrima * 1.05f ? 0 : inutili + 1; fpsPrima = -1f; if (inutili >= 2) { inutili = 0; Gradino(Mathf.Max(leggero ? 2 : 0, gradino - 2)); attesa = 45f; return; } }
        if (gradino >= SOGLIA.Length || fps > SOGLIA[gradino]) return; fpsPrima = fps; Gradino(gradino + 1);
    }

    // ---------- suono ----------

    void AggiornaSuono()
    {
        if (tracce == null)
        {
            tracce = new AudioClip[NOMI_TRACCE.Length]; tracceInCaricamento = new bool[NOMI_TRACCE.Length];
            voci = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Voce " + i); go.transform.SetParent(transform, false);
                voci[i] = go.AddComponent<AudioSource>();
                voci[i].loop = true; voci[i].playOnAwake = false; voci[i].spatialBlend = 0f; voci[i].volume = 0f;
            }
        }
        if (!suonoAvviato)
        {   // i browser vogliono un gesto dell'utente: il primo tocco o clic fa partire il suono
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0 || Input.anyKeyDown) suonoAvviato = true; else return;
        }
        // quale traccia: fuori dalla voragine la prima; dentro, quella del cerchio dove si trova l'attenzione
        int tr = 0;
        if (coperchioAperto && !vistaIntera) tr = TRACCIA_PER_CERCHIO[Mathf.Max(0, Voragine.Cerchio(cam.bersaglio.y))];
        if (tr != tracciaCorrente && tracce[tr] == null && !tracceInCaricamento[tr]) StartCoroutine(CaricaTraccia(tr));   // si scarica solo quando serve
        if (tr != tracciaCorrente && tracce[tr] != null)
        {
            vocePrincipale = 1 - vocePrincipale;
            voci[vocePrincipale].clip = tracce[tr];
            voci[vocePrincipale].Play();
            tracciaCorrente = tr;
        }
        for (int i = 0; i < 2; i++)
        {
            float obiettivo = (i == vocePrincipale && suonoAcceso) ? 0.55f : 0f;
            voci[i].volume = Mathf.MoveTowards(voci[i].volume, obiettivo, Time.deltaTime * 0.3f);   // dissolvenza di circa 2 secondi
            if (voci[i].isPlaying && voci[i].volume <= 0.001f && i != vocePrincipale) voci[i].Stop();
        }
    }

    // le tracce stanno in StreamingAssets/Audio (mp3 leggeri) e si scaricano la prima volta che servono: non pesano sul primo caricamento
    IEnumerator CaricaTraccia(int i)
    {
        tracceInCaricamento[i] = true;
        string radice = Application.streamingAssetsPath;
        if (!radice.Contains("://")) radice = "file://" + radice;
        using (var rq = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(radice + "/Audio/" + NOMI_TRACCE[i] + ".mp3", AudioType.MPEG))
        {
            yield return rq.SendWebRequest();
            if (rq.result == UnityEngine.Networking.UnityWebRequest.Result.Success) tracce[i] = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(rq);
            else Debug.LogWarning("[Esplora] Traccia audio non caricata: " + NOMI_TRACCE[i] + " (" + rq.error + ")");
        }
        tracceInCaricamento[i] = false;
    }

    // ---------- tavole ----------

    Texture2D TexturaDi(RiferimentoScena rif)
    {
        if (rif.scena.tavole == null || rif.scena.tavole.Length == 0) return null;
        string url = UrlTavola(rif.scena.tavole[0]);
        if (texture.TryGetValue(url, out var t)) return t;
        if (!inCaricamento.Contains(url) && !fallite.Contains(url)) StartCoroutine(CaricaTexture(url));
        return null;
    }

    IEnumerator CaricaTexture(string url)
    {
        inCaricamento.Add(url);
        using (var rq = UnityWebRequestTexture.GetTexture(url, true))
        {
            yield return rq.SendWebRequest();
            if (rq.result == UnityWebRequest.Result.Success)
            {
                var t = DownloadHandlerTexture.GetContent(rq);
                texture[url] = t; ordineTexture.Enqueue(url);
                while (ordineTexture.Count > MAX_TEXTURE)
                {
                    string vecchia = ordineTexture.Dequeue();
                    if (texture.TryGetValue(vecchia, out var tv)) { Destroy(tv); texture.Remove(vecchia); }
                }
            }
            else fallite.Add(url);
        }
        inCaricamento.Remove(url);
    }

    // ---------- ponte con l'interfaccia HTML (solo nel browser) ----------

    [Serializable]
    class StatoUi
    {
        public string stato = "", nome = "", descrizione = "", titolo = "", sintesi = "", url = "", didascalia = "", indirizzo = "";
        public bool haPercorso, viaggio, suono, haLuogo, haScene, ia, chiuso;
        public int tappa, totale, scena, numScene, canto;
    }
    string ultimoStatoUi = ""; float tempoUi;

#if UI_HTML
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void EsploraUiAggiorna(string json);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void EsploraEtichette(string json);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void EsploraRisoluzione(float quanto);
#endif

    // manda a esplora/index.html lo stato da mostrare (barra, luogo, scena); solo quando cambia
    void InviaUi()
    {
#if UI_HTML
        if (Time.unscaledTime - tempoUi < 0.1f) return;
        tempoUi = Time.unscaledTime;
        var u = new StatoUi { stato = stato, haPercorso = pronto, viaggio = inViaggio, suono = suonoAcceso, chiuso = !coperchioAperto, totale = perOrdine.Count };
        if (inViaggio && prossimo <= perOrdine.Count) u.tappa = Mathf.Min(prossimo, perOrdine.Count);
        if (selezionato != null)
        {
            u.haLuogo = true; u.nome = selezionato.luogo.nome ?? ""; u.descrizione = selezionato.luogo.descrizione ?? "";
            if (scenePerLuogo.TryGetValue(selezionato.luogo.id, out var lista) && lista.Count > 0)
            {
                idxScena = Mathf.Clamp(idxScena, 0, lista.Count - 1);
                var rif = lista[idxScena];
                u.haScene = true; u.scena = idxScena + 1; u.numScene = lista.Count; u.canto = rif.canto;
                u.titolo = rif.scena.titolo_scena ?? ""; u.sintesi = rif.scena.sintesi ?? ""; u.indirizzo = rif.Indirizzo;
                if (rif.scena.tavole != null && rif.scena.tavole.Length > 0)
                {
                    var tv = rif.scena.tavole[0];
                    u.url = UrlTavola(tv); u.ia = tv.autore_id == "ia";
                    u.didascalia = u.ia ? "Immagine generata con IA, nello stile di Doré. Non è un'opera di Doré." : tv.autore + " · " + tv.titolo;
                }
            }
        }
        string json = JsonUtility.ToJson(u);
        if (json == ultimoStatoUi) return;
        ultimoStatoUi = json;
        EsploraUiAggiorna(json);
#endif
    }

    // comandi dai pulsanti HTML: unityInstance.SendMessage("Esplora", "Comando", "viaggio")
    public void Comando(string c)
    {
        if (c == "integrata") { if (gradino < 1) Gradino(1); return; }      // lo dice la pagina: scheda grafica integrata, si parte con meno antialias
        suonoAvviato = true;   // il clic sull'HTML è il gesto che il browser chiede per far partire il suono
        if (!pronto) return;
        if (c.StartsWith("vai:")) { var s = segnaposti.Find(x => x.luogo.id == c.Substring(4)); if (s != null) Seleziona(s); tempoUi = -1f; return; }
        switch (c)
        {
            case "viaggio": if (inViaggio) inViaggio = false; else AvviaViaggio(); break;
            case "avanti": SaltaAvanti(); break;
            case "intera": inViaggio = false; selezionato = null; VistaIntera(); cam.Volo(); break;
            case "porta": ApriChiudi(); break;
            case "suono": suonoAcceso = !suonoAcceso; break;
            case "chiudi": selezionato = null; break;
            case "prec": case "succ":
                if (selezionato != null && scenePerLuogo.TryGetValue(selezionato.luogo.id, out var l) && l.Count > 1) { idxScena = (idxScena + (c == "succ" ? 1 : l.Count - 1)) % l.Count; tCiclo = 0f; }
                break;
        }
        tempoUi = -1f;   // aggiorna subito l'HTML
    }

    // ---------- etichette ----------

    // quali nomi mostrare: il luogo scelto, i cerchi e, da vicino, le zone; senza sovrapporsi
    readonly List<Segnaposto> nomi = new List<Segnaposto>(); readonly StringBuilder sb = new StringBuilder(); string ultimeEtichette = "";
    void ScegliNomi(float scala)
    {
        nomi.Clear(); var o = cam.transform.position;
        for (int giro = 0; giro < 3; giro++) foreach (var s in segnaposti)
        {
            bool scelto = s == selezionato, grande = s.luogo.tipo == "cerchio" || s.luogo.id == "porta-inferno" || s.luogo.id == "lucifero"; if (giro != (scelto ? 0 : grande ? 1 : 2)) continue; s.etichetta = new Rect();
            if (s.visto < 0.35f || (giro == 2 && Vector3.Distance(o, s.pos) > 45f) || (inViaggio && !scelto && giro == 2)) continue;
            var p = occhio.WorldToScreenPoint(s.pos); if (p.z <= 0f || p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height) continue;
            var r = new Rect(p.x + 9f * scala, p.y - 11f * scala, (s.luogo.nome.Length * 7.6f + 8f) * scala, 22f * scala); bool libero = r.xMax < Screen.width * (1f - riquadro.x) + 60f * scala;
            foreach (var q in nomi) if (q.etichetta.Overlaps(r)) { libero = false; break; } if (!libero) continue; s.etichetta = r; nomi.Add(s);
        }
    }

    static string Num(float x) { return x.ToString("0.0", CultureInfo.InvariantCulture); }
    // coordinate in frazione dello schermo: la pagina le trasforma in punti, qualunque sia la risoluzione del disegno
    void InviaEtichette()
    {
        ScegliNomi(ScalaGui());
#if UI_HTML
        sb.Length = 0; sb.Append("{\"e\":["); bool primo = true;
        foreach (var s in nomi)
        { var p = occhio.WorldToScreenPoint(s.pos); if (!primo) sb.Append(','); primo = false; sb.Append("{\"i\":\"").Append(s.luogo.id).Append("\",\"x\":").Append(Num(p.x / Screen.width * 1000f)).Append(",\"y\":").Append(Num((1f - p.y / Screen.height) * 1000f)).Append(",\"v\":").Append(Num(s.visto)).Append(",\"s\":").Append(s == selezionato ? 1 : 0).Append('}'); }
        sb.Append("],\"p\":").Append(Time.unscaledTime < iscrizioneFino ? 1 : 0).Append('}'); string j = sb.ToString(); if (j != ultimeEtichette) { ultimeEtichette = j; EsploraEtichette(j); }
#endif
    }

    // ---------- interfaccia (IMGUI, semplice e leggera) ----------

    Rect rBarra, rPannello;
    GUIStyle stTitolo, stTesto, stBottone, stEtichetta, stOmbra, stPiccolo;
    Vector2 scorri;

    // su telefono (touch) l'interfaccia è proporzionata a uno schermo di ~400 px; sul computer a ~600 px
    float ScalaGui() { return Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) / (Input.touchSupported ? 400f : 600f), 1f, 2.6f); }

    bool SuGui(Vector2 posSchermo)
    {
#if UI_HTML
        return false;   // i clic sull'HTML non arrivano al canvas
#endif
        float s = ScalaGui();
        Vector2 p = new Vector2(posSchermo.x / s, (Screen.height - posSchermo.y) / s);
        return rBarra.Contains(p) || (selezionato != null && rPannello.Contains(p));
    }

    void Stili()
    {
        if (stTitolo != null) return;
        stTitolo = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };
        stTesto = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        stPiccolo = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, fontStyle = FontStyle.Italic };
        stPiccolo.normal.textColor = new Color(0.8f, 0.78f, 0.7f);
        stBottone = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        stEtichetta = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = true };
        stOmbra = new GUIStyle(stEtichetta);
        stEtichetta.normal.textColor = Color.white; stOmbra.normal.textColor = new Color(0, 0, 0, 0.85f);
    }

    // Il font integrato nel WebGL non ha trattini lunghi, apostrofi tipografici, ecc.: li sostituiamo.
    static string Pulisci(string t)
    {
        if (string.IsNullOrEmpty(t)) return t;
        return t.Replace('–', '-').Replace('—', '-').Replace('’', '\'').Replace('‘', '\'')
                .Replace('“', '"').Replace('”', '"').Replace("…", "...");
    }

    void OnGUI()
    {
        Stili();
        float s = ScalaGui();
        var m = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float W = Screen.width / s, Hh = Screen.height / s;

#if !UI_HTML
        // etichette
        foreach (var sp in nomi)
        {
            var r = new Rect(sp.etichetta.x / s, (Screen.height - sp.etichetta.yMax) / s, sp.etichetta.width / s + 30f, 20f); string nome = Pulisci(sp.luogo.nome);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), nome, stOmbra); GUI.Label(r, nome, stEtichetta);
        }

        // barra in alto
        bool largo = W >= 560f;
        rBarra = new Rect(8, 8, largo ? 590f : W - 16f, 44);
        GUI.Box(rBarra, GUIContent.none);
        float xTitolo = 0f;
        if (largo) { GUI.Label(new Rect(16, 12, 150, 36), "Inferno · 3D", stTitolo); xTitolo = 164f; }
        float bw = (rBarra.width - xTitolo - 8f - 12f - 3f * 4f) / 4f;       // quattro pulsanti uguali
        float x0 = rBarra.x + xTitolo + 8f;
        if (pronto && GUI.Button(new Rect(x0, 14, bw, 32), inViaggio ? "Pausa" : "Viaggio"))
        {
            Comando("viaggio");
        }
        GUI.enabled = inViaggio;
        if (GUI.Button(new Rect(x0 + bw + 4f, 14, bw, 32), "Avanti")) SaltaAvanti();
        GUI.enabled = true;
        if (GUI.Button(new Rect(x0 + 2f * (bw + 4f), 14, bw, 32), "Vista intera"))
            Comando("intera");
        if (GUI.Button(new Rect(x0 + 3f * (bw + 4f), 14, bw, 32), suonoAcceso ? "Suono" : "Muto")) { suonoAcceso = !suonoAcceso; suonoAvviato = true; }
        if (inViaggio && prossimo <= perOrdine.Count)
            GUI.Label(new Rect(rBarra.x + 8f, rBarra.yMax + 2f, 260, 20), $"Tappa {Mathf.Min(prossimo, perOrdine.Count)} di {perOrdine.Count}", stPiccolo);

        if (stato != "") GUI.Label(new Rect(16, 62, W - 32, 40), stato, stTesto);

        // pannello del luogo, con la tavola della scena
        if (selezionato != null)
        {
            bool stretto = W < 560f || Screen.height > Screen.width;   // telefono in verticale: il pannello sta in basso
            if (selezionato != selezionatoPannello) { selezionatoPannello = selezionato; pannelloAperto = false; }
            bool collassato = stretto && inViaggio && !pannelloAperto;   // in viaggio, su telefono, il pannello si riduce a una barra
            if (collassato)
            {
                string titoloBarra = Pulisci(selezionato.luogo.nome);
                if (scenePerLuogo.TryGetValue(selezionato.luogo.id, out var ls0) && ls0.Count > 0)
                    titoloBarra = $"Canto {ls0[Mathf.Clamp(idxScena, 0, ls0.Count - 1)].canto} · " + titoloBarra;
                rPannello = new Rect(8, Hh - 46, W - 16, 38);
                if (GUI.Button(rPannello, titoloBarra + "  (tocca per leggere)", stBottone)) pannelloAperto = true;
            }
            else
            {
            float pw = stretto ? W - 16 : 360f;
            float ph = stretto ? Mathf.Min(Hh * 0.58f, 420f) : Hh - 70f;
            rPannello = stretto ? new Rect(8, Hh - ph - 8, pw, ph) : new Rect(W - pw - 8, 60, pw, ph);
            GUI.Box(rPannello, GUIContent.none);
            GUILayout.BeginArea(new Rect(rPannello.x + 10, rPannello.y + 8, rPannello.width - 20, rPannello.height - 16));
            scorri = GUILayout.BeginScrollView(scorri);
            float w = rPannello.width - 44;

            if (stretto && inViaggio && GUILayout.Button("Riduci", stBottone)) pannelloAperto = false;
            GUILayout.Label(Pulisci(selezionato.luogo.nome), stTitolo);
            GUILayout.Label(Pulisci(selezionato.luogo.descrizione), stTesto);

            if (scenePerLuogo.TryGetValue(selezionato.luogo.id, out var lista) && lista.Count > 0)
            {
                idxScena = Mathf.Clamp(idxScena, 0, lista.Count - 1);
                var rif = lista[idxScena];
                GUILayout.Space(6);

                float ih = stretto ? 130f : Mathf.Min(w * 1.15f, Hh * 0.42f);
                var rImm = GUILayoutUtility.GetRect(w, ih);
                GUI.DrawTexture(rImm, Texture2D.blackTexture);
                var tex = TexturaDi(rif);
                if (tex != null) GUI.DrawTexture(rImm, tex, ScaleMode.ScaleToFit);
                else GUI.Label(rImm, "Carico la tavola…", stPiccolo);

                if (rif.scena.tavole != null && rif.scena.tavole.Length > 0)
                {
                    var tv = rif.scena.tavole[0];
                    string didascalia = tv.autore_id == "ia"
                        ? "Immagine generata con IA, nello stile di Doré. Non è un'opera di Doré."
                        : Pulisci(tv.autore + " · " + tv.titolo);
                    GUILayout.Label(didascalia, stPiccolo);
                }

                GUILayout.BeginHorizontal();
                GUI.enabled = lista.Count > 1;
                if (GUILayout.Button("<", stBottone, GUILayout.Width(40))) { idxScena = (idxScena + lista.Count - 1) % lista.Count; tCiclo = 0; }
                GUILayout.Label($"Scena {idxScena + 1} di {lista.Count}", stTesto);
                if (GUILayout.Button(">", stBottone, GUILayout.Width(40))) { idxScena = (idxScena + 1) % lista.Count; tCiclo = 0; }
                GUI.enabled = true;
                GUILayout.EndHorizontal();

                GUILayout.Label($"Canto {rif.canto} · {Pulisci(rif.scena.titolo_scena)}", stEtichetta);
                GUILayout.Label(Pulisci(rif.scena.sintesi), stTesto);
                if (GUILayout.Button("Leggi la scena nel testo", stBottone))
                    Application.OpenURL(UrlLettura(rif.Indirizzo));
            }
            else if (scenePerLuogo.Count > 0) GUILayout.Label("Nessuna scena in questo luogo.", stTesto);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            }
        }
#endif
        GUI.matrix = m;
    }
}
