#if UNITY_WEBGL && !UNITY_EDITOR
#define UI_HTML   // nel browser barra, pannello ed etichette sono HTML (esplora-purgatorio/index.html); nell'editor resta l'IMGUI
#endif
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Il Purgatorio in 3D: mette insieme il monte (Montagna.cs), il bosco (Selva.cs), le scene dei luoghi (Cornici.cs), le ore del viaggio (Giorno.cs)
// e gestisce viaggio, inquadrature, suono e interfaccia. Stessa struttura di Esplora.cs (l'Inferno).
// I testi non stanno nel codice: luoghi, scene e tavole si leggono da data/luoghi-purgatorio.json e data/purgatorio/canto-NN.json.
// Il GameObject si chiama "Esplora" perché la pagina gli manda i comandi con SendMessage("Esplora", "Comando", ...).
public class EsploraPurgatorio : MonoBehaviour
{
    const int NUM_CANTI = 33;
    const int MAX_TEXTURE = 8;
    const string SITO = "https://smnbrn.github.io/CommediaIllustrata/";

    class Segnaposto { public Luogo luogo; public int indice; public Vector3 terra, pos; public Material mat; public GameObject go; public Color colore; public float dist, visto; public bool coperto; public Rect etichetta; }

    // un'inquadratura: yaw rispetto allo sguardo verso la parete (0 = la camera sta dalla parte del vuoto; -90 = guarda avanti lungo il cammino; 180 = guarda il mare),
    // verso quale figura di Cornici.posti e quanto (0 = i poeti, 1 = la figura)
    struct Scatto { public float yaw, pitch, dist, alto, quanto; public string figura; }
    static Scatto Sc(float yaw, float pitch, float dist, float alto = 1.1f, string figura = null, float quanto = 0f) { return new Scatto { yaw = yaw, pitch = pitch, dist = dist, alto = alto, figura = figura, quanto = quanto }; }
    static readonly Dictionary<string, Scatto> SCATTI = new Dictionary<string, Scatto>
    {
        { "spiaggia", Sc(150f, 9f, 13f, 1.6f, "barca", 0.45f) }, { "antipurgatorio-scomunicati", Sc(-35f, 13f, 9f, 1.2f, "manfredi", 0.5f) }, { "antipurgatorio-pigri", Sc(-30f, 12f, 9f, 1.2f, "belacqua", 0.6f) },
        { "antipurgatorio-morti-violenti", Sc(-40f, 13f, 9f, 1.2f, "sordello", 0.4f) }, { "valletta-principi", Sc(-20f, 22f, 15f, 1.2f, "nino", 0.4f) }, { "porta-purgatorio", Sc(-25f, 8f, 13f, 3f, "porta", 0.6f) },
        { "cornice-1", Sc(-52f, 14f, 10.5f, 1.4f, "david", 0.6f) }, { "cornice-2", Sc(-35f, 14f, 8.5f, 1f, "sapia", 0.6f) }, { "cornice-3", Sc(-50f, 12f, 8f, 1.3f, "marco-lombardo", 0.6f) }, { "cornice-4", Sc(-45f, 15f, 9f, 1.1f, "abate-san-zeno", 0.5f) },
        { "cornice-5", Sc(-35f, 20f, 8.5f, 0.7f, "adriano-v", 0.5f) }, { "cornice-6", Sc(-40f, 13f, 9f, 1.5f, "albero-golosi", 0.5f) }, { "cornice-7", Sc(-50f, 12f, 9f, 1.4f, "guinizzelli", 0.5f) }, { "paradiso-terrestre", Sc(-20f, 16f, 16f, 2f, "carro", 0.6f) }
    };
    static readonly Scatto DI_CASO = Sc(-40f, 15f, 9.5f);

    CameraOrbita cam; Camera occhio; Giorno giorno; PostEffetti effetti; Cammino via; Cornici cornici; Material matSentiero;
    readonly List<Segnaposto> segnaposti = new List<Segnaposto>(); List<Segnaposto> perOrdine = new List<Segnaposto>();
    readonly Dictionary<string, List<RiferimentoScena>> scenePerLuogo = new Dictionary<string, List<RiferimentoScena>>();
    Segnaposto selezionato, precedente, lume; string stato = "Carico i dati…"; bool pronto, leggero;
    Transform dante, virgilio; float distPercorsa;
    bool vistaIntera = true, giraPiano = true;
    bool benvenuto = true; float versiFino;      // i primi versi della cantica e l'invito, finché non si tocca qualcosa
    // viaggio
    bool inViaggio, saltato; int prossimo = 1; float sosta, tempoSosta;
    const float VELOCITA = 5.4f, SECONDI_PER_TRATTO = 13f, SECONDI_PER_SCENA = 4.5f;
    // suono: tre atmosfere (mare, monte, giardino) generate dal codice, nessun file da scaricare
    AudioSource[] voci; AudioClip[] tracce; bool suonoAvviato, suonoAcceso = true; int vocePrincipale, tracciaCorrente = -1;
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
        occhio.clearFlags = CameraClearFlags.SolidColor; occhio.backgroundColor = new Color(0.10f, 0.13f, 0.22f);
        occhio.nearClipPlane = 0.2f; occhio.farClipPlane = 2600f; occhio.fieldOfView = 50f; occhio.allowHDR = true; occhio.allowMSAA = true;
        QualitySettings.shadows = ShadowQuality.Disable; RenderSettings.fog = false;
        if (occhio.GetComponent<AudioListener>() == null) occhio.gameObject.AddComponent<AudioListener>();
        cam = occhio.GetComponent<CameraOrbita>(); if (cam == null) cam = occhio.gameObject.AddComponent<CameraOrbita>();
        cam.distMin = 2.2f; cam.distMax = 520f; cam.raggioMax = 200f; cam.yMin = 0.5f; cam.yMax = 170f; cam.altoMin = -25f; cam.morbidezza = 1.5f;
        VistaIntera(); cam.yaw = cam.yawTarget; cam.Subito(); Statue.regno = "Purgatorio";
        effetti = occhio.GetComponent<PostEffetti>(); if (effetti == null) effetti = occhio.gameObject.AddComponent<PostEffetti>(); effetti.vignetta = 0.45f; effetti.esposizione = 2.1f; Gradino(leggero ? 2 : 0); attesa = 3f;
    }

    IEnumerator Start()
    {
        string baseUrl = RadiceSito() + "data/"; FileLuoghi fl = null;
        using (var rq = UnityWebRequest.Get(baseUrl + "luoghi-purgatorio.json"))
        {
            yield return rq.SendWebRequest();
            if (rq.result != UnityWebRequest.Result.Success) { stato = "Errore: luoghi-purgatorio.json non si carica (" + rq.error + ")"; yield break; }
            fl = JsonUtility.FromJson<FileLuoghi>(rq.downloadHandler.text);
        }
        yield return StartCoroutine(Costruisci(fl.luoghi));
        stato = "";

        // le scene dei canti: servono per sapere cosa accade in ogni luogo
        for (int n = 1; n <= NUM_CANTI; n++)
            using (var rq = UnityWebRequest.Get($"{baseUrl}purgatorio/canto-{n:00}.json"))
            {
                yield return rq.SendWebRequest();
                if (rq.result != UnityWebRequest.Result.Success) continue;
                var fc = JsonUtility.FromJson<FileCanto>(rq.downloadHandler.text); if (fc == null || fc.scene == null) continue;
                foreach (var s in fc.scene)
                {
                    if (string.IsNullOrEmpty(s.luogo_id)) continue;
                    if (!scenePerLuogo.TryGetValue(s.luogo_id, out var lista)) scenePerLuogo[s.luogo_id] = lista = new List<RiferimentoScena>();
                    lista.Add(new RiferimentoScena { canto = n, scena = s, cantica = "purgatorio" });
                }
            }
    }

    IEnumerator Costruisci(Luogo[] luoghi)
    {
        stato = "Alzo il monte dal mare…"; yield return null;
        var ordinati = new List<Luogo>(luoghi); ordinati.Sort((a, b) => a.ordine.CompareTo(b.ordine));
        Montagna.liv.Clear(); foreach (var l in ordinati) Montagna.Aggiungi(l.id, l.nome, l.coordinate.altezza, l.coordinate.raggio, l.coordinate.angolo);
        Montagna.Prepara(); LuciFisse.Svuota(); Livelli.Svuota(); Livelli.vista = leggero ? 0.65f : 1f; giorno = Giorno.Crea(gameObject, occhio); Giorno.Fumo(0f, 1f, 0f); giorno.Subito(5.6f); yield return null;
        var roccia = new Material(Resources.Load<Shader>("Purgatorio/Monte")); roccia.SetTexture("_Roccia", Resources.Load<Texture2D>("Modelli/Terra/Roccia"));
        via = Montagna.Via(1f); cornici = new Cornici(via, leggero); cornici.Disponi(); yield return null;
        var passi = Montagna.Costruisci(transform, roccia, leggero); while (passi.MoveNext()) yield return null;
        Oggetto("Mare", Montagna.Mare(), new Material(Resources.Load<Shader>("Purgatorio/Mare"))); Oggetto("Acque", Montagna.Acque(), new Material(Resources.Load<Shader>("Purgatorio/Acqua"))); yield return null;

        stato = "Pianto la foresta…"; yield return null;
        var fronda = Resources.Load<Shader>("Purgatorio/Fronda"); var piene = new Material(fronda); var foglie = new Material(fronda); foglie.EnableKeyword("FOGLIE"); var ciuffo = Selva.Ciuffo(); piene.SetTexture("_Foglie", ciuffo); foglie.SetTexture("_Foglie", ciuffo);
        var alberi = Selva.Costruisci(transform, piene, foglie, Montagna.Sentiero(1f, new List<int>()), leggero); while (alberi.MoveNext()) yield return null;
        stato = "Chiamo le anime sulle cornici…"; yield return null; cornici.Costruisci(transform, roccia); Vita.Costruisci(transform, cornici.posti["carro"], leggero); yield return null;

        // segnaposti e ordine di salita
        var quadro = Quadretto(); var sh = Resources.Load<Shader>("Purgatorio/Segno");
        for (int i = 0; i < ordinati.Count; i++)
        {
            var l = ordinati[i]; if (!via.tappe.TryGetValue(l.id, out float d)) { Debug.LogWarning("[Esplora] Luogo senza posto nel cammino: " + l.id); continue; }
            var s = new Segnaposto { luogo = l, indice = i, dist = d, terra = via.A(d), colore = ColoreMarcatore(l), mat = new Material(sh) }; s.pos = s.terra + Vector3.up * 3.2f;
            s.mat.SetColor("_Colore", s.colore); s.mat.SetFloat("_Lato", 1f); s.go = Oggetto(l.id, quadro, s.mat); s.go.transform.position = s.pos; segnaposti.Add(s);
        }
        perOrdine = new List<Segnaposto>(segnaposti); distPercorsa = perOrdine[0].dist;

        CreaSentiero();
        dante = Statue.Sola("Dante", transform, 1.75f, new Color(0.80f, 0.70f, 0.68f), 0f, 0.7f).transform; virgilio = Statue.Sola("Virgilio", transform, 1.82f, new Color(0.74f, 0.73f, 0.72f), 0f, 0.7f).transform;
        lume = new Segnaposto { mat = new Material(sh), colore = new Color(1f, 0.78f, 0.42f) }; lume.mat.SetColor("_Colore", lume.colore); lume.mat.SetFloat("_Scelto", 1f); lume.mat.SetFloat("_Lato", 0.8f); lume.go = Oggetto("Lume di Dante", quadro, lume.mat);

        cam.Ostacolo = p => Montagna.Solido(p, 0.45f); cam.Tratto = Tratto; pronto = true; Apertura();
    }

    // si arriva dal mare, bassi sull'acqua, mentre fa giorno
    void Apertura()
    {
        VistaIntera(); float gradi = Mathf.Atan2(-Mathf.Cos(cam.yawTarget * Mathf.Deg2Rad), -Mathf.Sin(cam.yawTarget * Mathf.Deg2Rad)) * Mathf.Rad2Deg - 16f;
        occhio.transform.position = Montagna.Fuori(gradi) * 640f + Vector3.up * 9f; occhio.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 58f, 0f) - occhio.transform.position);
        cam.Volo(0.5f, 0f); giorno.Verso(ORA_INTERA); versiFino = Time.unscaledTime + 9f;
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
        if (l.tipo == "cornice") return new Color(1f, 0.84f, 0.46f); if (l.tipo == "soglia") return new Color(0.96f, 0.93f, 0.88f);
        return l.id == "paradiso-terrestre" ? new Color(0.70f, 0.95f, 0.62f) : new Color(0.72f, 0.88f, 1f);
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
        matSentiero = new Material(Resources.Load<Shader>("Purgatorio/Sentiero")); Oggetto("Sentiero", m, matSentiero);
    }

    // ---------- camera ----------

    // quanto è libera la visuale dal punto guardato verso la camera; se il punto stesso è accanto alla roccia, si parte da dove si libera
    float Tratto(Vector3 da, Vector3 a)
    {
        float l = Vector3.Distance(da, a), d = 0f; if (l < 0.01f || vistaIntera || Montagna.Solido(da, -12f)) return l;      // si guarda il monte intero: il punto guardato sta nel cuore della roccia
        var dir = (a - da) / l; bool libero = false;
        while (d < l)
        {
            bool s = Montagna.Solido(da + dir * d, 0.28f); if (!s) libero = true; else if (libero || d > 5f) return Mathf.Max(1.0f, d - 0.45f);
            d += d < 30f ? 0.4f : d * 0.02f;
        }
        return l;
    }

    // schermi stretti (telefono in verticale): si guarda da più lontano
    float Allarga() { return Mathf.Clamp(1.25f / Mathf.Max(occhio.aspect, 0.3f), 1f, 1.7f); }

    const float ORA_INTERA = 8.8f;      // il sole basso alle spalle di chi arriva dal mare: il monte è tutto in luce
    void VistaIntera()
    {
        vistaIntera = true; giraPiano = true; cam.automatica = true; cam.bersaglio = new Vector3(0f, 62f, 0f);
        cam.distTarget = Mathf.Min(345f * Mathf.Clamp(1.25f / Mathf.Max(occhio.aspect, 0.3f), 1f, 2.1f), cam.distMax = occhio.aspect < 0.9f ? 760f : 520f); cam.pitchTarget = 7f; cam.yawTarget = Montagna.Yaw(-Montagna.Fuori(255f));
    }

    static Scatto ScattoDi(Segnaposto s) { return SCATTI.TryGetValue(s.luogo.id, out var x) ? x : DI_CASO; }

    void Inquadra(Segnaposto s, float dondolo, bool prendi = true)
    {
        var x = ScattoDi(s); var p = s.terra + Vector3.up * x.alto;
        if (x.figura != null && cornici.posti.TryGetValue(x.figura, out var f)) p = Vector3.Lerp(p, f + Vector3.up * x.alto, x.quanto);
        if (prendi) cam.automatica = true; vistaIntera = false; cam.bersaglio = p; cam.yawTarget = Montagna.Yaw(new Vector3(-s.terra.x, 0f, -s.terra.z)) + x.yaw + dondolo; cam.pitchTarget = x.pitch; cam.distTarget = x.dist * Allarga() * (1f + 0.7f * Mathf.Clamp01(riquadro.y) + 0.45f * Mathf.Clamp01(riquadro.x));      // accanto o sopra la scheda resta poco spazio: si guarda da più lontano

    }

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
        benvenuto = false; inViaggio = false; selezionato = s; giraPiano = false; if (s == null) return;
        distPercorsa = s.dist; tempoSosta = 0f; giorno.Verso(Giorno.LUOGHI[s.indice]); Inquadra(s, 0f); cam.Volo();
    }

    bool Visibile(Vector3 p) { return !Montagna.Coperto(cam.transform.position, p); }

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
        if (!pronto) return; float fine = perOrdine[perOrdine.Count - 1].dist; if (distPercorsa >= fine - 0.1f || distPercorsa < perOrdine[0].dist) distPercorsa = perOrdine[0].dist;      // si comincia dalla spiaggia
        prossimo = 1; while (prossimo < perOrdine.Count && perOrdine[prossimo].dist <= distPercorsa + 0.01f) prossimo++;
        benvenuto = false; inViaggio = true; giraPiano = false; vistaIntera = false; cam.automatica = true; cam.yawTarget = cam.yaw;
        if (selezionato == null) selezionato = perOrdine[Mathf.Max(prossimo - 1, 0)];
        sosta = Mathf.Abs(perOrdine[prossimo - 1].dist - distPercorsa) < 0.05f ? DurataSosta(perOrdine[prossimo - 1]) * 0.6f : 0f; tempoSosta = 0f;
        if (sosta > 0f) { giorno.Verso(Giorno.LUOGHI[selezionato.indice]); if ((cam.transform.position - selezionato.pos).magnitude > 24f) { sosta += 2f; Inquadra(selezionato, 0f); cam.Volo(); } }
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
        if (sosta > 0f) { sosta -= Time.deltaTime; tempoSosta += Time.deltaTime; if (selezionato != null) Inquadra(selezionato, 14f * Mathf.Sin(tempoSosta * 0.22f), false); return; }
        if (prossimo >= perOrdine.Count) { inViaggio = false; selezionato = null; giorno.Verso(Giorno.LUOGHI[Giorno.LUOGHI.Length - 1]); VistaIntera(); cam.Volo(); return; }

        // i giri del monte sono lunghi in basso e corti in cima: il passo cresce con la strada, così ogni tratto dura all'incirca lo stesso; si parte e si arriva piano
        var qua = perOrdine[prossimo - 1]; var la = perOrdine[prossimo]; float lungo = la.dist - qua.dist, fatta = distPercorsa - qua.dist, rampa = Mathf.Max(4f, lungo * 0.16f);
        float fattore = 0.12f + 0.88f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(lungo - fatta, fatta + 0.8f) / rampa));
        distPercorsa += Mathf.Max(VELOCITA, lungo / SECONDI_PER_TRATTO) * via.Passo(distPercorsa) * fattore * Time.deltaTime;
        giorno.Verso(Mathf.Lerp(Giorno.LUOGHI[qua.indice], Giorno.LUOGHI[la.indice], Mathf.Clamp01(fatta / lungo)));
        if (distPercorsa >= la.dist) { distPercorsa = la.dist; selezionato = la; sosta = DurataSosta(la); tempoSosta = 0f; prossimo++; cam.automatica = true; if (saltato) { saltato = false; giorno.Verso(Giorno.LUOGHI[la.indice]); Inquadra(la, 0f); cam.Volo(); } return; }

        // in cammino: dietro i poeti, dalla parte del vuoto; quando si va più in fretta la camera si allontana e mostra il monte
        var p = via.A(distPercorsa); var dir = via.Direzione(distPercorsa); var h = new Vector3(dir.x, 0f, dir.z).normalized; var dentro = new Vector3(-p.x, 0f, -p.z).normalized;
        float largo = Mathf.InverseLerp(20f, 120f, lungo) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(lungo - fatta, fatta) / (rampa * 1.6f)));
        cam.bersaglio = p + Vector3.up * 1.2f + h * 0.8f; cam.yawTarget = Montagna.Yaw(h * 0.72f + dentro * Mathf.Lerp(0.45f, 0.75f, largo));
        cam.pitchTarget = 14f + Mathf.Clamp(dir.y, 0f, 0.7f) * 6f + 5f * largo; cam.distTarget = Mathf.Lerp(8f, 19f, largo) * Allarga();
    }

    void MettiPoeti()
    {
        float t = Time.time, d = distPercorsa; bool cammina = inViaggio && sosta <= 0f;
        // davanti alla porta i tre gradini occupano il cammino: i poeti ci girano attorno dalla parte del vuoto
        float scarto = -1.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.5f, 3.2f, Mathf.Abs(d - segnaposti[Montagna.PORTA].dist)));
        // da fermi si voltano verso chi hanno davanti
        guarda = null; if (!cammina && selezionato != null && Mathf.Abs(d - selezionato.dist) < 0.5f && ScattoDi(selezionato).figura != null && cornici.posti.TryGetValue(ScattoDi(selezionato).figura, out var chi)) guarda = chi;
        Posa(dante, d - 0.25f, scarto - 0.30f, cammina ? Mathf.Abs(Mathf.Sin(d * 3.6f)) * 0.035f : 0f, cammina ? Mathf.Sin(d * 3.6f) * 2.2f : Mathf.Sin(t * 0.8f) * 0.5f);
        Posa(virgilio, d + 1.25f, scarto + 0.32f, cammina ? Mathf.Abs(Mathf.Sin(d * 3.6f + 1f)) * 0.035f : 0f, cammina ? Mathf.Sin(d * 3.6f + 1f) * 2.2f : Mathf.Sin(t * 0.7f + 2f) * 0.5f);
        bool conDante = d < perOrdine[perOrdine.Count - 1].dist - 0.05f; if (virgilio.gameObject.activeSelf != conDante) virgilio.gameObject.SetActive(conDante);      // nell'Eden Virgilio non c'è più (Purg. XXX)
        var p = dante.position; Giorno.Lampada(0, p + Vector3.up * 2.4f + dante.forward * 0.8f, 11f, new Color(1f, 0.74f, 0.42f), giorno.notte * (0.80f + 0.05f * Mathf.Sin(t * 7f)));
        lume.go.transform.position = p + Vector3.up * 2.2f; float lont = Vector3.Distance(cam.transform.position, p); lume.mat.SetFloat("_Visto", selezionato != null || inViaggio ? Mathf.Clamp01((lont - 24f) / 20f) : 0f);
    }
    Vector3? guarda;
    void Posa(Transform x, float d, float lato, float su, float rolla)
    {
        d = Mathf.Clamp(d, 0f, via.Lunghezza); var dir = via.Direzione(d); dir.y = 0; if (dir.sqrMagnitude < 0.001f) dir = x.forward; dir.Normalize(); x.position = via.A(d) + Vector3.Cross(Vector3.up, dir) * lato + Vector3.up * su;
        if (guarda.HasValue) { var g = guarda.Value - x.position; g.y = 0f; if (g.sqrMagnitude > 0.5f) dir = Vector3.Slerp(dir, g.normalized, 0.75f); }
        x.rotation = Quaternion.Slerp(x.rotation, Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, rolla), 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    void Update()
    {
        InviaUi(); if (!pronto) return;
        if (!cam.automatica) giraPiano = false; if (cam.Mosso) { inViaggio = false; vistaIntera = false; }   // ci si sposta con la tastiera: il viaggio va in pausa
        if (inViaggio) AvanzaViaggio();
        else if (vistaIntera && giraPiano) { if (!cam.InVolo) cam.yawTarget += Time.deltaTime * 1.6f; }
        else if (selezionato != null && cam.automatica) { tempoSosta += Time.deltaTime; Inquadra(selezionato, 12f * Mathf.Sin(tempoSosta * 0.2f)); }

        MettiPoeti(); Selva.Aggiorna(cam.transform.position); Vita.Aggiorna(cam.transform.position); FumoDegliIracondi(); matSentiero.SetFloat("_Fatto", distPercorsa); AggiornaSuono(); Adatta();
        if (cam.ClicEseguito && !SuGui(cam.PosizioneClic)) { var s = PiuVicinoAlTocco(cam.PosizioneClic, 34f * ScalaGui()); if (s != null) Seleziona(s); }

        // cambio di luogo: si riparte dalla prima scena; in viaggio le scene scorrono da sole
        if (selezionato != precedente) { precedente = selezionato; idxScena = 0; tCiclo = 0f; }
        if (inViaggio && selezionato != null && scenePerLuogo.TryGetValue(selezionato.luogo.id, out var sc) && sc.Count > 1)
        { tCiclo += Time.deltaTime; if (tCiclo > SECONDI_PER_SCENA) { tCiclo = 0f; idxScena = (idxScena + 1) % sc.Count; } }
    }

    // la foschia vale per tutta la quota: si accende solo quando la camera è fra gli iracondi (Purg. XVI)
    void FumoDegliIracondi()
    {
        const int IRACONDI = Montagna.PORTA + 3; var l = Montagna.liv[IRACONDI]; float d = Vector3.Distance(cam.transform.position, segnaposti[IRACONDI].terra);
        Giorno.Fumo(l.y + 2.4f, 5f, 0.032f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 13f, d)));
    }

    void LateUpdate() { if (!pronto) return; Livelli.Aggiorna(cam.transform.position); SpostaCentro(); AggiornaSegni(); InviaEtichette(); }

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

    // tre atmosfere: 0 mare e spiaggia, 1 il monte, 2 il giardino. Il calcolo si divide in più fotogrammi, pochi millisecondi per volta
    bool generaTraccia; float fermati;
    bool Pausa(int i) { if ((i & 2047) != 0 || Time.realtimeSinceStartup < fermati) return false; fermati = 0f; return true; }
    IEnumerator GeneraTraccia(int tipo)
    {
        generaTraccia = true;
        const int FREQ = 22050, SEC = 24, N = FREQ * SEC; const float QUANTO = 0.004f;
        var dati = new float[N]; fermati = Time.realtimeSinceStartup + QUANTO;
        float[] note = tipo == 0 ? new[] { 110f, 164.8f, 220f } : tipo == 1 ? new[] { 98f, 146.8f, 196f, 293.7f } : new[] { 130.8f, 196f, 261.6f, 329.6f, 392f };
        var rnd = new System.Random(77 + tipo);
        for (int k = 0; k < note.Length; k++)
        {
            float f = Mathf.Round(note[k] * SEC) / SEC;      // numero intero di cicli: il ciclo si chiude senza scatto
            float fase = (float)rnd.NextDouble() * 6.28f;
            float lfo = Mathf.Round((0.07f + 0.05f * k) * SEC) / SEC;
            float amp = 0.12f / (1f + k * 0.4f);
            for (int i = 0; i < N; i++)
            {
                if (Pausa(i)) { yield return null; fermati = Time.realtimeSinceStartup + QUANTO; }
                float t = i / (float)FREQ;
                float env = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * lfo * t + fase);
                dati[i] += amp * env * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * f * t + 1f));
            }
        }
        if (tipo == 0)
        {   // onde: rumore filtrato con ampiezza lenta (si chiude con una dissolvenza)
            float y = 0f; var onda = new float[N];
            for (int i = 0; i < N; i++)
            {
                if (Pausa(i)) { yield return null; fermati = Time.realtimeSinceStartup + QUANTO; }
                y += ((float)rnd.NextDouble() * 2f - 1f - y) * 0.08f;
                float t = i / (float)FREQ;
                float lenta = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (4f / SEC) * t);
                onda[i] = y * lenta * 0.55f;
            }
            int fade = FREQ * 2;
            for (int i = 0; i < fade; i++) { float a = i / (float)fade; onda[i] = onda[i] * a + onda[N - fade + i] * (1f - a); }
            for (int i = 0; i < N; i++) dati[i] += onda[i];
        }
        else
        {   // rintocchi: note singole che si spengono, a intervalli regolari
            float[] camp = tipo == 1 ? new[] { 392f, 440f, 349.2f } : new[] { 523.3f, 659.3f, 784f, 880f };
            for (int b = 0; b < 6; b++)
            {
                float f = camp[(b * 5 + tipo) % camp.Length];
                int inizio = (int)(b * (N / 6f) + FREQ * 0.4f);
                for (int i = 0; i < FREQ * 3 && inizio + i < N; i++)
                {
                    if (Pausa(i)) { yield return null; fermati = Time.realtimeSinceStartup + QUANTO; }
                    float t = i / (float)FREQ;
                    dati[inizio + i] += 0.07f * Mathf.Exp(-t * 1.6f) * Mathf.Sin(2f * Mathf.PI * f * t);
                }
            }
        }
        yield return null;
        float massimo = 0.0001f; for (int i = 0; i < N; i++) massimo = Mathf.Max(massimo, Mathf.Abs(dati[i]));
        for (int i = 0; i < N; i++) dati[i] *= 0.8f / massimo;
        yield return null;
        var clip = AudioClip.Create("Purgatorio" + tipo, N, 1, FREQ, false);
        clip.SetData(dati, 0); tracce[tipo] = clip; generaTraccia = false;
    }

    void AggiornaSuono()
    {
        if (tracce == null)
        {
            tracce = new AudioClip[3];
            voci = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Voce " + i); go.transform.SetParent(transform, false);
                voci[i] = go.AddComponent<AudioSource>();
                voci[i].loop = true; voci[i].playOnAwake = false; voci[i].spatialBlend = 0f; voci[i].volume = 0f;
            }
        }
        if (!suonoAvviato)
        {
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0 || Input.anyKeyDown) suonoAvviato = true; else return;
        }
        int livello = 0; float best = float.MaxValue;
        for (int i = 0; i < Montagna.liv.Count; i++) { float d = Mathf.Abs(Montagna.liv[i].y - cam.bersaglio.y); if (d < best) { best = d; livello = i; } }
        int tr = livello <= 3 ? 0 : livello == 13 ? 2 : 1;
        if (tr != tracciaCorrente && tracce[tr] == null && !generaTraccia) StartCoroutine(GeneraTraccia(tr));   // si genera solo quando serve
        if (tr != tracciaCorrente && tracce[tr] != null)
        {
            vocePrincipale = 1 - vocePrincipale;
            voci[vocePrincipale].clip = tracce[tr]; voci[vocePrincipale].Play();
            tracciaCorrente = tr;
        }
        for (int i = 0; i < 2; i++)
        {
            float obiettivo = (i == vocePrincipale && suonoAcceso) ? 0.5f : 0f;
            voci[i].volume = Mathf.MoveTowards(voci[i].volume, obiettivo, Time.deltaTime * 0.3f);
            if (voci[i].isPlaying && voci[i].volume <= 0.001f && i != vocePrincipale) voci[i].Stop();
        }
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
        var u = new StatoUi { stato = stato, haPercorso = pronto, viaggio = inViaggio, suono = suonoAcceso, chiuso = benvenuto && Time.unscaledTime > versiFino, totale = perOrdine.Count };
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
            case "intera": inViaggio = false; selezionato = null; giorno.Verso(ORA_INTERA); VistaIntera(); cam.Volo(); break;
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
            bool scelto = s == selezionato, grande = true; if (giro != (scelto ? 0 : grande ? 1 : 2)) continue; s.etichetta = new Rect();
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
        sb.Append("],\"p\":").Append(benvenuto && Time.unscaledTime < versiFino ? 1 : 0).Append('}'); string j = sb.ToString(); if (j != ultimeEtichette) { ultimeEtichette = j; EsploraEtichette(j); }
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
        if (largo) { GUI.Label(new Rect(16, 12, 150, 36), "Purgatorio · 3D", stTitolo); xTitolo = 164f; }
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
