// Ultimo passaggio sull'immagine: bagliore attorno alle fiamme, curva dei toni, colore, vignettatura e grana leggera.
Shader "Esplora/Purgatorio/Finale"
{
    Properties { _MainTex ("Immagine", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bagliore; float4 _MainTex_TexelSize; float4 _Dati;   // x soglia, y forza del bagliore, z esposizione, w vignettatura
    float4 _Toni; float _Seme;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
    float3 C(float2 u) { return max(tex2D(_MainTex, u).rgb, 0); }
    float3 Quattro(float2 u, float k)
    {
        float2 t = _MainTex_TexelSize.xy * k;
        return (C(u + t * float2(-1, -1)) + C(u + t * float2(1, -1)) + C(u + t * float2(-1, 1)) + C(u + t * float2(1, 1))) * 0.25;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass   // 0: solo le parti luminose
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target
            {
                float3 c = min(Quattro(i.uv, 1.0), 8.0); float m = max(c.r, max(c.g, c.b));
                float k = max(m - _Dati.x, 0); k = k * k / (k + 0.35);
                return float4(c * k / max(m, 0.0001), 1);
            }
            ENDCG
        }
        Pass   // 1: rimpicciolisce
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target { return float4(Quattro(i.uv, 1.0) * 0.5 + Quattro(i.uv, 2.0) * 0.5, 1); }
            ENDCG
        }
        Pass   // 2: ingrandisce e somma
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target { return float4((Quattro(i.uv, 1.0) * 0.6 + C(i.uv) * 0.4) * 0.80, 1); }
            ENDCG
        }
        Pass   // 3: composizione
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 Toni(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
            float4 frag (v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Bagliore, i.uv).rgb * _Dati.y;
                c = c * c;                                        // la scena è in spazio gamma: i toni si curvano in lineare
                c = Toni(c * _Dati.z * _Toni.rgb);
                c = sqrt(c);
                float2 q = i.uv - 0.5; c *= 1 - dot(q, q) * _Dati.w;
                float l = dot(c, float3(0.30, 0.59, 0.11)); c = lerp(l.xxx, c, _Toni.w);
                c += (frac(sin(dot(i.uv + _Seme, float2(12.9898, 78.233))) * 43758.5453) - 0.5) * 0.018;
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
