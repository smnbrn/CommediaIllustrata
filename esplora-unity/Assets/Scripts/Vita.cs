using System.Collections.Generic;
using UnityEngine;

// Quello che si muove da solo sul monte: gabbiani sul mare, stormi attorno alle cornici, gli «augelletti per le cime» (Purg. XXVIII 14),
// le foglie che cadono nella foresta e la nuvola di fiori gettata dagli angeli attorno al carro (XXX 28-30). Il moto è tutto in Vita.shader.
public static class Vita
{
    static readonly List<Vector3> v = new List<Vector3>(); static readonly List<Color> c = new List<Color>(); static readonly List<Vector4> u = new List<Vector4>(), q = new List<Vector4>(); static readonly List<int> t = new List<int>();
    static System.Random caso; static float Q { get { return (float)caso.NextDouble(); } } static float Fra(float a, float b) { return a + (b - a) * Q; }
    static GameObject giardino; static Vector3 centroGiardino;

    static void V(float x, float y, float z, float s, Color k, Vector4 dati, Vector4 centro) { v.Add(new Vector3(x, y, z) * s); c.Add(k); dati.x = x; u.Add(dati); q.Add(centro); }
    // apertura d'ali = 2 s
    static void Uccello(Vector3 centro, float raggio, float velocita, float s, Color corpo, Color ali, Color punte)
    {
        var d = new Vector4(0f, Q, velocita / raggio * (Q < 0.7f ? 1f : -1f), 0f); var e = new Vector4(centro.x, centro.y, centro.z, raggio); int k = v.Count;
        V(0f, 0f, .52f, s, corpo * .9f, d, e); V(-.085f, .02f, .10f, s, corpo, d, e); V(.085f, .02f, .10f, s, corpo, d, e); V(0f, -.085f, .08f, s, corpo * .75f, d, e); V(0f, .01f, -.30f, s, corpo, d, e); V(-.10f, 0f, -.52f, s, punte, d, e); V(.10f, 0f, -.52f, s, punte, d, e);
        t.AddRange(new[] { k, k + 1, k + 2, k, k + 3, k + 1, k, k + 2, k + 3, k + 1, k + 4, k + 2, k + 1, k + 3, k + 4, k + 2, k + 4, k + 3, k + 4, k + 5, k + 6 });
        for (int l = -1; l <= 1; l += 2)
        {
            int j = v.Count; V(l * .07f, .02f, .24f, s, ali, d, e); V(l * .07f, .02f, -.10f, s, ali, d, e); V(l * .50f, .02f, .30f, s, ali, d, e); V(l * .50f, .02f, .02f, s, ali, d, e); V(l * 1f, 0f, .02f, s, punte, d, e);
            t.AddRange(new[] { j, j + 2, j + 1, j + 1, j + 2, j + 3, j + 2, j + 4, j + 3 });
        }
    }
    static void Petalo(Vector3 dove, float alto, float periodo, float s, float tipo, Color k)
    {
        var d = new Vector4(0f, Q, 1f / periodo, tipo); var e = new Vector4(dove.x, dove.y, dove.z, alto); int j = v.Count;
        V(0f, 0f, 1f, s, k, d, e); V(-.52f, .10f, 0f, s, k * .92f, d, e); V(.52f, .10f, 0f, s, k * .92f, d, e); V(0f, 0f, -1f, s, k * .75f, d, e); t.AddRange(new[] { j, j + 1, j + 2, j + 2, j + 1, j + 3 });
    }
    static GameObject Chiudi(Transform padre, string nome, Material mat, Bounds b)
    {
        var m = new Mesh { name = nome }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, u); m.SetUVs(1, q); m.SetTriangles(t, 0); m.bounds = b; v.Clear(); c.Clear(); u.Clear(); q.Clear(); t.Clear();
        var o = new GameObject(nome); o.transform.SetParent(padre, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Statue.Pulito(r); return o;
    }

    public static void Costruisci(Transform padre, Vector3 carro, bool leggero)
    {
        caso = new System.Random(1300); var mat = new Material(Statue.Ombra("Vita")); float spiaggia = Montagna.liv[Montagna.SPIAGGIA].ang; var E = Montagna.liv[Montagna.EDEN];
        Color bianco = new Color(.92f, .92f, .90f), grigio = new Color(.66f, .69f, .73f), nero = new Color(.10f, .10f, .12f), scuro = new Color(.17f, .15f, .15f);
        // gabbiani: sul mare davanti alla spiaggia, e qualcuno tutt'intorno
        for (int i = 0; i < 44; i++)
        {
            bool vicini = i < 18; float g = i < 30 ? spiaggia + Fra(-30f, 30f) : Q * 360f, r = vicini ? Fra(9f, 17f) : Fra(16f, 34f); var p = Montagna.Polare(g, vicini ? Fra(184f, 200f) : Fra(200f, 236f), vicini ? Fra(6f, 14f) : Fra(8f, 34f));
            Uccello(p, r, Fra(6f, 8.5f), Fra(.85f, 1.15f), bianco, Color.Lerp(grigio, bianco, Q * .5f), nero);
        }
        // stormi che girano attorno al monte, sopra le cornici
        for (int s = 0; s < 5; s++)
        {
            var l = Montagna.liv[Montagna.PORTA + 1 + s]; float r = l.rEst + Fra(13f, 22f), y = l.y + Fra(9f, 16f), g = Q * 360f; var centro = Montagna.Polare(g, r + 8f, y);
            for (int i = 0; i < 11; i++) Uccello(centro + new Vector3(Fra(-5f, 5f), Fra(-3f, 3f), Fra(-5f, 5f)), Fra(9f, 15f), Fra(7f, 9f), Fra(.50f, .64f), scuro, scuro, nero);
        }
        // nel giardino
        for (int i = 0; i < 30; i++)
        {
            bool radura = i < 14; var p = radura ? Montagna.Polare(E.ang + Fra(-20f, 20f), Fra(18f, 33f), 0f) : Montagna.Polare(Q * 360f, Fra(4f, E.rEst * .8f), 0f); p.y = E.y + (radura ? Fra(4.5f, 9f) : Fra(10f, 17f)); float k = Q; var tinta = k < .4f ? new Color(.30f, .42f, .60f) : k < .75f ? new Color(.62f, .44f, .22f) : new Color(.78f, .74f, .62f);
            Uccello(p, Fra(5f, 13f), Fra(5f, 7f), Fra(.30f, .42f), tinta, tinta * .85f, tinta * .5f);
        }
        Chiudi(padre, "Uccelli", mat, new Bounds(new Vector3(0f, 80f, 0f), new Vector3(560f, 190f, 560f)));

        for (int i = 0, n = 0; i < 2000 && n < (leggero ? 130 : 260); i++)
        {
            float g = Q * 360f, r = Mathf.Sqrt(Q) * (E.rEst - 1.5f); bool aperto = Mathf.Abs(Mathf.DeltaAngle(g, E.ang)) < 20f && r > 26f; if (aperto && Q < .6f) continue; n++; float k = Q;
            var tinta = k < .45f ? new Color(.42f, .52f, .18f) : k < .75f ? new Color(.66f, .60f, .22f) : k < .88f ? new Color(.92f, .74f, .76f) : new Color(.93f, .91f, .84f);
            Petalo(Montagna.ATerra(g, r, 0.05f), Fra(6f, 10f), Fra(9f, 16f), Fra(.09f, .15f), 1f, tinta);
        }
        for (int i = 0; i < (leggero ? 150 : 320); i++)
        {
            float a = Q * 6.28f, r = 0.8f + Mathf.Sqrt(Q) * 2f, k = Q; var tinta = k < .5f ? new Color(1.05f, 1.02f, .96f) : k < .78f ? new Color(.95f, .24f, .18f) : k < .9f ? new Color(1f, .82f, .30f) : new Color(.98f, .70f, .74f);
            Petalo(carro + new Vector3(Mathf.Cos(a) * r, 2.2f, Mathf.Sin(a) * r), Fra(2.4f, 4.6f), Fra(3.8f, 6.4f), Fra(.085f, .14f), 2f, tinta);
        }
        centroGiardino = new Vector3(0f, E.y, 0f); giardino = Chiudi(padre, "Foglie e fiori", mat, new Bounds(centroGiardino + Vector3.up * 5f, new Vector3(E.rEst * 2f + 8f, 18f, E.rEst * 2f + 8f)));
    }
    public static void Aggiorna(Vector3 cam) { if (giardino == null) return; bool a = (cam - centroGiardino).sqrMagnitude < 130f * 130f; if (giardino.activeSelf != a) giardino.SetActive(a); }
}
