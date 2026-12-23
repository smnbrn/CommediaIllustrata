using UnityEngine;

// Ultimo passaggio sull'immagine: bagliore delle fiamme, curva dei toni, vignettatura. Sui telefoni gira con meno livelli.
[RequireComponent(typeof(Camera))]
public class PostEffetti : MonoBehaviour
{
    public float soglia = 0.80f, bagliore = 0.58f, esposizione = 2.35f, vignetta = 0.80f, saturazione = 0.88f;
    public Color toni = Color.white;
    public int livelli = 5;
    Material m; readonly RenderTexture[] rt = new RenderTexture[8]; RenderTextureFormat formato;

    void Awake()
    {
        m = new Material(Statue.Ombra("Finale"));
        formato = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.Default;
        if (!m.shader.isSupported) enabled = false;
    }

    void OnRenderImage(RenderTexture s, RenderTexture d)
    {
        int w = Mathf.Max(2, s.width / 2), h = Mathf.Max(2, s.height / 2), n = 0;
        m.SetVector("_Dati", new Vector4(soglia, bagliore, esposizione, vignetta));
        m.SetVector("_Toni", new Vector4(toni.r, toni.g, toni.b, saturazione)); m.SetFloat("_Seme", Mathf.Repeat(Time.unscaledTime * 0.37f, 1f));
        for (; n < livelli && w > 8 && h > 8; n++, w /= 2, h /= 2)
        {
            rt[n] = RenderTexture.GetTemporary(w, h, 0, formato); rt[n].filterMode = FilterMode.Bilinear;
            Graphics.Blit(n == 0 ? s : rt[n - 1], rt[n], m, n == 0 ? 0 : 1);
        }
        for (int i = n - 1; i > 0; i--) Graphics.Blit(rt[i], rt[i - 1], m, 2);
        m.SetTexture("_Bagliore", n > 0 ? (Texture)rt[0] : Texture2D.blackTexture);
        Graphics.Blit(s, d, m, 3);
        for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(rt[i]);
    }
}
