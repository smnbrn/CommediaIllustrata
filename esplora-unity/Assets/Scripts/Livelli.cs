using System.Collections.Generic;
using UnityEngine;

// Livelli di dettaglio: ogni pezzo della scena ha fino a tre maglie (vicino, medio, lontano) e se ne accende una sola,
// secondo la distanza della camera dal suo ingombro. Sulle schede grafiche integrate il limite sono i triangoli, non i punti.
public static class Livelli
{
    class Pezzo { public Renderer[] r; public Bounds b; public bool mobile; public float d1, d2; public int ora; }
    static readonly List<Pezzo> pezzi = new List<Pezzo>();
    public static float vista = 1f;          // meno di 1: si alleggerisce prima (telefoni)
    public static int Quanti { get { return pezzi.Count; } }

    public static void Svuota() { pezzi.Clear(); }

    // r: dal più ricco al più leggero; lo stesso oggetto può ripetersi. d1, d2: distanze del cambio
    public static void Aggiungi(Renderer[] r, float d1, float d2, bool mobile)
    {
        if (r[1] == r[0] && r[2] == r[0]) return;
        pezzi.Add(new Pezzo { r = r, b = r[0].bounds, d1 = d1, d2 = d2, mobile = mobile, ora = -1 });
    }
    // distanze adatte all'altezza dell'oggetto: una folla cambia presto, un gigante tardi
    public static void PerAltezza(Renderer[] r, float altezza, bool mobile, float vicino = 15f, float lontano = 2.7f)
    { float d = vicino * Mathf.Pow(Mathf.Max(altezza, 0.3f), 0.55f); Aggiungi(r, d, d * lontano, mobile); }

    public static void Aggiorna(Vector3 camera)
    {
        for (int i = 0; i < pezzi.Count; i++)
        {
            var p = pezzi[i]; if (p.mobile) { if (p.r[0] == null) continue; p.b = p.r[0].bounds; }
            float d = Mathf.Sqrt(p.b.SqrDistance(camera)) / vista; int l = d > p.d2 ? 2 : d > p.d1 ? 1 : 0;
            if (p.ora >= 0 && l < p.ora && d > (p.ora == 2 ? p.d2 : p.d1) * 0.93f) l = p.ora;      // un margine, per non cambiare di continuo sul confine
            if (l == p.ora) continue; p.ora = l; var scelto = p.r[l];
            foreach (var x in p.r) if (x != null && x.enabled != (x == scelto)) x.enabled = x == scelto;
        }
    }
}
