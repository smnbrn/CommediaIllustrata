using UnityEngine;

// Camera che orbita attorno a un punto. Mouse: trascina per ruotare, rotella per zoom.
// Telefono: un dito ruota, due dita avvicinano/allontanano.
// Tastiera: W A S D (o frecce) spostano la vista, E/Q salgono e scendono, Maiusc va più veloce.
// Un tocco breve senza trascinare è un "clic" (lo legge Esplora).
public class CameraOrbita : MonoBehaviour
{
    public Vector3 bersaglio = Vector3.zero;
    public float distanza = 150f, yaw = 30f, pitch = 55f;
    public float distMin = 8f, distMax = 260f;
    public float raggioMax = 88f, yMin = -86f, yMax = 30f, raggioTerra = 96f;   // limiti del punto guardato (spostamento con WASD, E/Q)

    // Modalità automatica (viaggio cinematografico): la camera tende a questi valori.
    // Si spegne da sola se l'utente trascina o usa la rotella/pizzico.
    public bool automatica;
    public float yawTarget, pitchTarget = 30f, distTarget = 40f;
    public float morbidezza = 1.8f;
    public float scossa;   // piccolo scossone (1 = forte), si smorza da solo

    Vector3 bersaglioMorbido;
    float distMorbida;
    Vector2 inizio;
    float tempoInizio;
    bool trascinato;

    public bool Mosso { get; private set; }   // vero nel frame in cui la tastiera sposta la vista
    public bool ClicEseguito { get; private set; }
    public Vector2 PosizioneClic { get; private set; }

    void Start() { bersaglioMorbido = bersaglio; distMorbida = distanza; }

    // salto senza scivolata (prova delle inquadrature, avvio)
    public void Subito() { bersaglioMorbido = bersaglio; if (automatica) { yaw = yawTarget; pitch = pitchTarget; distanza = distTarget; } distMorbida = distanza; trattoMorbido = -1f; voloDurata = 0f; voloNuovo = false; }

    // volo fino all'inquadratura appena impostata: parte e arriva piano; in salita prende prima quota, in discesa la perde per ultima, così passa sopra la roccia
    float voloDurata, voloTempo, voloArco; Vector3 voloDa; Quaternion voloGiro; bool voloNuovo;
    public bool InVolo { get { return voloDurata > 0f || voloNuovo; } }
    public void Volo(float attesa = 0f, float arco = 0f) { voloDa = transform.position; voloGiro = transform.rotation; voloTempo = -attesa; voloArco = arco; Subito(); voloNuovo = true; }

    void Vola(ref Vector3 pos, ref Quaternion rot)
    {
        if (voloNuovo) { voloNuovo = false; float d = Vector3.Distance(voloDa, pos); voloDurata = d < 1f ? 0f : Mathf.Clamp(1.1f + d * 0.013f, 1.3f, 3.6f); }
        if (voloDurata <= 0f) return; voloTempo += Mathf.Min(Time.unscaledDeltaTime, 0.05f); float u = Mathf.Clamp01(voloTempo / voloDurata); if (u >= 1f) { voloDurata = 0f; return; }
        float s = Piano(u), su = pos.y > voloDa.y ? Piano(Mathf.Clamp01(u * 1.45f)) : Piano(Mathf.Clamp01((u - 0.31f) * 1.45f)); float alta = pos.y; var q = Vector3.Lerp(voloDa, pos, s); q.y = Mathf.Lerp(voloDa.y, pos.y, su) + voloArco * Mathf.Sin(Mathf.PI * s);
        // salendo molto lo sguardo si abbassa insieme alla quota, così non perde ciò che sta sotto
        pos = q; rot = Quaternion.Slerp(voloGiro, rot, pos.y > voloDa.y ? Mathf.Lerp(s, Piano(Mathf.Clamp01(u * 1.75f)), Mathf.InverseLerp(20f, 120f, alta - voloDa.y)) : s);
    }
    static float Piano(float t) { return t * t * t * (t * (6f * t - 15f) + 10f); }

    public void Vai(Vector3 punto, float dist)
    {
        bersaglio = punto;
        distanza = Mathf.Clamp(dist, distMin, distMax);
    }

    void Update()
    {
        ClicEseguito = false;
        Mosso = false;

        if (Input.touchCount >= 2)
        {
            var a = Input.GetTouch(0); var b = Input.GetTouch(1);
            float prima = ((a.position - a.deltaPosition) - (b.position - b.deltaPosition)).magnitude;
            float ora = (a.position - b.position).magnitude;
            automatica = false;
            if (prima > 1f) distanza *= prima / Mathf.Max(ora, 1f);
            trascinato = true;
        }
        else if (Input.touchCount == 1 || Input.GetMouseButton(0) || Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0))
        {
            Vector2 pos; Vector2 delta; bool giu, su;
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                pos = t.position; delta = t.deltaPosition;
                giu = t.phase == TouchPhase.Began;
                su = t.phase == TouchPhase.Ended;
            }
            else
            {
                pos = Input.mousePosition;
                delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 8f;
                giu = Input.GetMouseButtonDown(0);
                su = Input.GetMouseButtonUp(0);
            }

            if (giu) { inizio = pos; tempoInizio = Time.unscaledTime; trascinato = false; }
            else if (!su)
            {
                if ((pos - inizio).magnitude > 12f) trascinato = true;
                if (trascinato) { automatica = false; yaw += delta.x * 0.25f; pitch = Mathf.Clamp(pitch - delta.y * 0.25f, altoMin, 85f); }
            }
            if (su && !trascinato && Time.unscaledTime - tempoInizio < 0.5f)
            {
                ClicEseguito = true; PosizioneClic = pos;
            }
        }

        float rotella = Input.mouseScrollDelta.y;
        if (Mathf.Abs(rotella) > 0.01f) { automatica = false; distanza *= 1f - rotella * 0.08f; }
        distanza = Mathf.Clamp(distanza, distMin, distMax);

        // spostamento con la tastiera: orizzontale rispetto a dove guarda la camera, più veloce quando si è lontani
        float avanti = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        float lato = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float salita = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
        if (avanti != 0f || lato != 0f || salita != 0f)
        {
            automatica = false; Mosso = true;
            Vector3 piano = Quaternion.Euler(0f, yaw, 0f) * new Vector3(lato, 0f, avanti);
            if (piano.sqrMagnitude > 1f) piano.Normalize();
            float v = Mathf.Max(distanza * 0.8f, 10f) * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 2.5f : 1f);
            Vector3 passo = (piano + Vector3.up * salita) * v * Time.unscaledDeltaTime;
            if (Ostacolo != null && !Ostacolo(bersaglio))
            {
                // il punto guardato non entra nella roccia, nei massi o negli alberi: se la strada è chiusa scivola lungo l'ostacolo, altrimenti si ferma
                if (Ostacolo(bersaglio + passo))
                {
                    var soloX = new Vector3(passo.x, passo.y, 0f); var soloZ = new Vector3(0f, passo.y, passo.z);
                    if (!Ostacolo(bersaglio + soloX)) passo = soloX;
                    else if (!Ostacolo(bersaglio + soloZ)) passo = soloZ;
                    else passo = Vector3.zero;
                }
            }
            bersaglio += passo;
        }
    }

    // Raggio massimo percorribile a una certa quota (fornito da Esplora: pareti della voragine). Sopra la pianura non c'e limite.
    public System.Func<float, float> LiberoRaggio;
    // Alternativa per scene dove la camera sta fuori da un solido (il monte del Purgatorio): vero se il punto è nella roccia.
    public System.Func<Vector3, bool> Ostacolo;
    // Alternativa per la voragine: dati il punto guardato e la posizione voluta, quanto è libera la visuale (in unità).
    // La camera si avvicina subito davanti a un ostacolo e si riallontana piano.
    public System.Func<Vector3, Vector3, float> Tratto;
    float trattoMorbido = -1f;
    public float altoMin = -80f;   // quanto si può guardare dal basso (gradi)
    const float MARGINE = 1.2f;   // distanza minima dal terreno

    // vero se il punto e in aria: sopra la pianura o dentro la voragine, lontano dalle pareti e dai gradini
    bool Libero(Vector3 p)
    {
        if (Ostacolo != null) return !Ostacolo(p);
        if (p.y >= MARGINE) return true;
        float r = new Vector2(p.x, p.z).magnitude;
        return r <= LiberoRaggio(p.y - MARGINE) - MARGINE && p.y > -80f + MARGINE;
    }

    // La vista resta sempre sul modello: il punto guardato non esce dal cilindro che contiene voragine, selva, colle e caverna.
    void Limita()
    {
        var h = new Vector2(bersaglio.x, bersaglio.z);
        if (h.magnitude > raggioMax) { h = h.normalized * raggioMax; bersaglio.x = h.x; bersaglio.z = h.y; }
        bersaglio.y = Mathf.Clamp(bersaglio.y, yMin, yMax);
        // se il punto guardato è finito dentro un solido (zoom, spostamenti automatici), lo si alza finché è libero
        if (Ostacolo != null && !automatica && Ostacolo(bersaglio))
            for (int i = 0; i < 24 && Ostacolo(bersaglio); i++) bersaglio.y += 0.5f;
        if (LiberoRaggio != null && bersaglio.y < MARGINE)
        {
            // anche il punto guardato resta nello spazio libero (WASD / E,Q non lo spingono nella roccia)
            float bordo = LiberoRaggio(0f);
            if (h.magnitude > bordo) bersaglio.y = MARGINE;   // fuori dal bordo: il punto resta sopra la pianura
            else
            {
                float rm = Mathf.Max(0f, LiberoRaggio(bersaglio.y - MARGINE) - MARGINE);
                if (h.magnitude > rm) { h = h.normalized * rm; bersaglio.x = h.x; bersaglio.z = h.y; }
            }
        }
    }

    void LateUpdate()
    {
        Limita();
        if (automatica)
        {
            float ka = 1f - Mathf.Exp(-morbidezza * Time.unscaledDeltaTime);
            yaw = Mathf.LerpAngle(yaw, yawTarget, ka);
            pitch = Mathf.Lerp(pitch, pitchTarget, ka);
            distanza = Mathf.Lerp(distanza, distTarget, ka);
        }
        float k = 1f - Mathf.Exp(-(automatica ? 3.5f : 8f) * Time.unscaledDeltaTime);
        bersaglioMorbido = Vector3.Lerp(bersaglioMorbido, bersaglio, k);
        distMorbida = Mathf.Lerp(distMorbida, distanza, k);
        var rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pos = bersaglioMorbido - rot * Vector3.forward * distMorbida;
        // la camera non entra mai nel terreno: se la posizione cade nella roccia, la si avvicina al punto guardato
        if (Tratto != null)
        {
            float voluta = distMorbida, libera = Mathf.Min(voluta, Tratto(bersaglioMorbido, pos));
            if (trattoMorbido < 0f || trattoMorbido > voluta) trattoMorbido = voluta;
            trattoMorbido = libera < trattoMorbido ? Mathf.Lerp(trattoMorbido, libera, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime)) : Mathf.Lerp(trattoMorbido, libera, 1f - Mathf.Exp(-2.2f * Time.unscaledDeltaTime));
            if (libera >= voluta - 0.01f && voluta - trattoMorbido < 0.05f) trattoMorbido = voluta;
            pos = bersaglioMorbido - rot * Vector3.forward * Mathf.Min(trattoMorbido, libera + 0.6f);
        }
        else if (Ostacolo != null && !Libero(pos))
        {
            // la camera non entra mai in un solido (monte, rocce, alberi, figure): dalla posizione voluta verso il punto guardato
            // si prende il primo punto libero
            Vector3 trovato = bersaglioMorbido; bool preso = false;
            for (int passo = 1; passo <= 32 && !preso; passo++)
            {
                var q = Vector3.Lerp(pos, bersaglioMorbido, passo / 32f);
                if (Libero(q)) { trovato = q; preso = true; }
            }
            if (!preso)
            {   // anche il punto guardato è dentro un solido: ci si allontana invece di avvicinarsi
                Vector3 fuori = (pos - bersaglioMorbido).normalized;
                for (int passo = 1; passo <= 60 && !preso; passo++)
                {
                    var q = pos + fuori * (passo * 0.6f);
                    if (Libero(q)) { trovato = q; preso = true; }
                }
            }
            pos = trovato;
            if ((bersaglioMorbido - pos).sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(bersaglioMorbido - pos, Vector3.up);
        }
        else if (LiberoRaggio != null && !Libero(pos))
        {
            Vector3 da = bersaglioMorbido;
            if (!Libero(da)) { da = bersaglio; }
            float lo = 0f, hi = 1f;   // lo = libero, hi = bloccato
            if (Libero(da))
            {
                for (int i = 0; i < 14; i++)
                {
                    float m = (lo + hi) * 0.5f;
                    if (Libero(Vector3.Lerp(da, pos, m))) lo = m; else hi = m;
                }
                pos = Vector3.Lerp(da, pos, lo);
            }
            else pos = da;
            if ((bersaglioMorbido - pos).sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(bersaglioMorbido - pos, Vector3.up);
        }
        if (InVolo) Vola(ref pos, ref rot);
        transform.position = pos;
        transform.rotation = rot;
        if (scossa > 0.001f)
        {
            transform.position += Random.insideUnitSphere * scossa * 0.6f;
            scossa = Mathf.MoveTowards(scossa, 0f, Time.unscaledDeltaTime * 1.4f);
        }
    }
}
