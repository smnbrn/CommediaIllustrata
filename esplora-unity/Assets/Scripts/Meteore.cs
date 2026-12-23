using System.Collections.Generic;
using UnityEngine;

// Pioggia, vento, fuoco che cade, faville e neve: un sistema di particelle ad anello per ogni cerchio.
// Girano solo quelli vicini alla quota della camera.
public class Meteore
{
    class Voce { public ParticleSystem ps; public float y0, y1; public bool acceso; }
    readonly List<Voce> voci = new List<Voce>(); readonly Transform radice; readonly bool leggero; readonly Texture2D bianca; ParticleSystem polvere; Material matPolvere, matFavilla;

    Material Mat(float forza, float copre, float netta)
    { var m = new Material(Statue.Ombra("Favilla")); m.SetFloat("_Forza", forza); m.SetFloat("_Copre", copre); m.SetFloat("_Netta", netta); return m; }

    public Meteore(Transform padre, bool leggero)
    {
        this.leggero = leggero; radice = new GameObject("Meteore").transform; radice.SetParent(padre, false); matFavilla = Mat(2.4f, 0f, 0.2f);
        var grigio = new Color(0.55f, 0.52f, 0.46f, 0.30f);
        Crea("Polvere degli ignavi", -9.9f, -5f, 103f, 95f, grigio, grigio * 0.8f, 0.05f, 0.16f, 0.25f, 0.03f, 60, 9f, 0.5f, Mat(1f, 0.5f, 0f));
        Crea("Bufera", -27f, -17f, 86f, 74f, new Color(0.75f, 0.62f, 0.95f, 0.16f), new Color(0.55f, 0.50f, 0.80f, 0.10f), 0.05f, 0.11f, 0.1f, 0.42f, 260, 3.2f, 0.7f, Mat(1.0f, 0.15f, 0.2f), 3.2f);
        Crea("Pioggia", -27.5f, -36f, 81.5f, 74.5f, new Color(0.62f, 0.68f, 0.70f, 0.42f), new Color(0.50f, 0.54f, 0.52f, 0.34f), 0.022f, 0.045f, -12f, 0f, 1500, 0.72f, 0f, Mat(0.9f, 0.35f, 0.5f), 1.6f);
        Crea("Grandine", -27.5f, -36f, 81f, 75f, new Color(0.85f, 0.88f, 0.90f, 0.7f), new Color(0.7f, 0.75f, 0.78f, 0.6f), 0.04f, 0.08f, -10f, 0f, 160, 0.86f, 0f, Mat(0.9f, 0.7f, 0.9f));
        Crea("Polvere d'oro", -44f, -37f, 75f, 69f, new Color(1f, 0.78f, 0.34f, 0.5f), new Color(0.9f, 0.62f, 0.25f, 0.35f), 0.03f, 0.08f, 0.3f, 0.02f, 60, 9f, 0.35f, Mat(1.2f, 0f, 0.3f));
        Crea("Fumo dello Stige", -52f, -47f, 68f, 63f, new Color(0.35f, 0.55f, 0.45f, 0.30f), new Color(0.3f, 0.5f, 0.42f, 0.22f), 0.03f, 0.07f, 0.35f, 0.01f, 45, 9f, 0.4f, Mat(1f, 0f, 0.2f));
        Crea("Faville di Dite", -55f, -46f, 62f, 57f, new Color(1f, 0.50f, 0.14f, 1f), new Color(1f, 0.72f, 0.30f, 0.9f), 0.03f, 0.085f, 1.35f, 0.01f, 170, 5.5f, 0.8f, matFavilla);
        Crea("Faville di sangue", -64f, -58f, 56f, 52f, new Color(1f, 0.32f, 0.10f, 0.9f), new Color(1f, 0.48f, 0.16f, 0.8f), 0.03f, 0.07f, 0.9f, 0.01f, 70, 5f, 0.6f, matFavilla);
        Crea("Falde di fuoco", -57.5f, -68.4f, 47.4f, 42.6f, new Color(1f, 0.46f, 0.12f, 1f), new Color(1f, 0.70f, 0.28f, 1f), 0.07f, 0.17f, -1.35f, 0f, 110, 8.2f, 0.45f, matFavilla);
        Crea("Faville delle bolge", -97f, -86f, 41f, 19f, new Color(1f, 0.52f, 0.18f, 0.9f), new Color(0.95f, 0.75f, 0.35f, 0.6f), 0.025f, 0.07f, 0.9f, 0.01f, 90, 8f, 0.7f, matFavilla);
        Crea("Neve di Cocito", -98f, -110.4f, 17.5f, 0f, new Color(0.88f, 0.95f, 1f, 0.85f), new Color(0.70f, 0.85f, 1f, 0.6f), 0.03f, 0.075f, -1.15f, 0.12f, 130, 10f, 0.8f, Mat(1.1f, 0.4f, 0.4f));
        // granelli nell'aria attorno alla camera: danno il senso della profondità
        matPolvere = Mat(0.9f, 0.1f, 0f); polvere = Nuovo("Aria", matPolvere, 0f); var mn = polvere.main; mn.startLifetime = 7f; mn.startSpeed = 0f; mn.maxParticles = leggero ? 60 : 150; mn.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.045f); mn.startColor = new Color(0.8f, 0.76f, 0.7f, 0.5f);
        var em = polvere.emission; em.rateOverTime = leggero ? 8 : 21; var sh = polvere.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = Vector3.one * 22f; var no = polvere.noise; no.enabled = true; no.strength = 0.25f; no.frequency = 0.2f; no.quality = ParticleSystemNoiseQuality.Low; Sfuma(polvere, 0.25f); polvere.Play();
    }

    ParticleSystem Nuovo(string nome, Material m, float stira)
    {
        var go = new GameObject(nome); go.transform.SetParent(radice, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.renderMode = ParticleSystemRenderMode.Billboard;
        if (stira > 0f) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f * stira; r.lengthScale = 1.5f; }
        var mn = ps.main; mn.loop = true; mn.playOnAwake = false; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; return ps;
    }
    static void Sfuma(ParticleSystem ps, float quota)
    {
        var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, quota), new GradientAlphaKey(0.9f, 1f - quota), new GradientAlphaKey(0f, 1f) }); c.color = g;
    }

    // y0 = quota dove nascono, y1 = quota dove finiscono; giro = radianti al secondo attorno all'asse
    void Crea(string nome, float y0, float y1, float rEst, float rInt, Color a, Color b, float d0, float d1, float vel, float giro, float quante, float vita, float rumore, Material m, float stira = 0f)
    {
        if (leggero) quante *= 0.45f; var ps = Nuovo(nome, m, stira); var t = ps.transform; bool sparse = Mathf.Abs(vel) < 0.5f; t.position = new Vector3(0, sparse ? (y0 + y1) * 0.5f : y0, 0); t.rotation = Quaternion.Euler(-90f, 0f, 0f);
        var mn = ps.main; mn.startLifetime = vita; mn.startSpeed = 0f; mn.startSize = new ParticleSystem.MinMaxCurve(d0, d1); mn.startColor = new ParticleSystem.MinMaxGradient(a, b); mn.maxParticles = Mathf.CeilToInt(quante * vita * 1.1f) + 8; mn.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = ps.emission; em.rateOverTime = quante; var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Donut;
        // anello: l'emettitore è un toro schiacciato
        sh.radius = (rEst + rInt) * 0.5f; sh.donutRadius = (rEst - rInt) * 0.5f; sh.radiusThickness = 1f; sh.scale = new Vector3(1f, 1f, sparse ? Mathf.Abs(y1 - y0) / Mathf.Max(0.1f, rEst - rInt) : 0.05f);
        if (rInt <= 0.1f) { sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = rEst; sh.scale = Vector3.one; }
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(0f); v.z = new ParticleSystem.MinMaxCurve(vel); if (giro != 0f) v.orbitalZ = new ParticleSystem.MinMaxCurve(giro);
        if (rumore > 0f) { var n = ps.noise; n.enabled = true; n.strength = rumore; n.frequency = 0.35f; n.scrollSpeed = 0.2f; n.quality = ParticleSystemNoiseQuality.Low; }
        Sfuma(ps, Mathf.Abs(vel) > 6f ? 0.06f : 0.18f); voci.Add(new Voce { ps = ps, y0 = Mathf.Min(y0, y1), y1 = Mathf.Max(y0, y1) }); ps.gameObject.SetActive(false);
    }

    public void Aggiorna(Vector3 occhio)
    {
        bool dentro = occhio.y < 6f && new Vector2(occhio.x, occhio.z).magnitude < Voragine.R + 1f;
        foreach (var v in voci)
        {
            bool si = dentro && occhio.y > v.y0 - 9f && occhio.y < v.y1 + 24f; if (si == v.acceso) continue; v.acceso = si; v.ps.gameObject.SetActive(si);
            if (si) { v.ps.Clear(); v.ps.Simulate(Mathf.Min(v.ps.main.startLifetime.constant, 6f), true, true, false); v.ps.Play(); }
        }
        polvere.transform.position = occhio;
        var c = Atmosfera.Aria(occhio.y) * 2.6f; c.a = 1f; var mn = polvere.main; mn.startColor = new Color(Mathf.Min(1f, c.r + 0.25f), Mathf.Min(1f, c.g + 0.22f), Mathf.Min(1f, c.b + 0.2f), 0.5f);
    }

    // scintille che salgono dalla bocca quando il coperchio si apre
    public void Eruzione()
    {
        var ps = Nuovo("Eruzione", matFavilla, 0f); ps.transform.position = new Vector3(0, -5f, 0); ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); var mn = ps.main; mn.loop = false; mn.duration = 2.6f; mn.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f); mn.startSpeed = new ParticleSystem.MinMaxCurve(7f, 22f); mn.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.55f);
        mn.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.12f, 1f), new Color(1f, 0.78f, 0.36f, 1f)); mn.maxParticles = 1200; mn.gravityModifier = 0.10f; var em = ps.emission; em.rateOverTime = leggero ? 120 : 340; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 88f; sh.radiusThickness = 1f;
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(9f); v.z = new ParticleSystem.MinMaxCurve(0f); var no = ps.noise; no.enabled = true; no.strength = 2.2f; no.frequency = 0.1f; no.quality = ParticleSystemNoiseQuality.Low; Sfuma(ps, 0.15f); ps.Play(); Object.Destroy(ps.gameObject, 10f);
    }

    // braci davanti alla bocca della caverna
    public void Braci(Vector3 p)
    {
        var ps = Nuovo("Braci", matFavilla, 0f); ps.transform.position = p; ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); var mn = ps.main; mn.startLifetime = 4f; mn.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f); mn.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f); mn.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.38f, 0.1f, 1f), new Color(1f, 0.7f, 0.25f, 1f)); mn.maxParticles = 80;
        var em = ps.emission; em.rateOverTime = 14f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 20f; sh.radius = 2.4f; var no = ps.noise; no.enabled = true; no.strength = 0.6f; no.frequency = 0.4f; no.quality = ParticleSystemNoiseQuality.Low; Sfuma(ps, 0.2f); ps.Play();
    }
}
