// Uccelli, foglie che cadono e la nuvola di fiori attorno al carro (Vita.cs). Si muove tutto nel programma dei vertici: una sola chiamata per rete, nessun ritaglio.
// VERTEX = forma attorno all'origine; TEXCOORD0 = (ala o verso, fase, velocità, tipo); TEXCOORD1 = (centro, raggio o altezza)
// tipo 0 = uccello che gira attorno al centro, 1 = foglia che cade, 2 = fiore gettato in alto che ricade
Shader "Esplora/Purgatorio/Vita"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Purgatorio.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; float4 c : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 col : TEXCOORD0; };

            float3 Ruota(float3 p, float3 asse, float a) { float s, c; sincos(a, s, c); return p * c + cross(asse, p) * s + asse * dot(asse, p) * (1 - c); }
            v2f vert (appdata v)
            {
                v2f o; float3 p = v.vertex.xyz, w, n = float3(0, 1, 0); float fase = v.uv.y * 6.2831853, t = T_INF;
                if (v.uv.w < 0.5)
                {
                    // un giro largo che respira, con qualche battito d'ali e lunghe planate; di notte dormono
                    float a = fase + t * v.uv.z, r = v.c.w * (1 + 0.22 * sin(a * 2 + fase * 3)), verso = sign(v.uv.z);
                    float3 av = normalize(float3(-sin(a), 0.10 * cos(a * 3 + fase), cos(a))) * verso, su = float3(0, 1, 0), lato = normalize(cross(su, av)); su = cross(av, lato);
                    float batte = smoothstep(-0.25, 0.45, sin(t * 0.55 + fase * 5)), colpo = sin(t * (7.5 + 2 * frac(fase)) + fase * 9), ala = abs(v.uv.x);
                    p.y += (ala * lerp(0.13, 0.62 * colpo + 0.12, batte) - ala * ala * lerp(0.10, 0.30 * colpo, batte)) * length(v.vertex.xyz) / max(ala, 0.35);
                    float rollio = -0.42 * verso, s, c; sincos(rollio, s, c); p.xy = float2(p.x * c - p.y * s, p.x * s + p.y * c);
                    float3 centro = v.c.xyz + float3(cos(a) * r, sin(a * 1.3 + fase) * v.c.w * 0.10 + sin(t * 0.3 + fase) * 0.8, sin(a) * r);
                    float dorme = 1 - smoothstep(0.45, 0.85, _InfParam.y); p *= dorme * smoothstep(1.5, 4.5, distance(centro, _WorldSpaceCameraPos));
                    w = centro + lato * p.x + su * p.y + av * p.z; n = normalize(su + lato * v.uv.x * 0.5);
                }
                else
                {
                    float s = frac(v.uv.y * 7.31 + t * v.uv.z), viva; float3 dove = v.c.xyz;
                    if (v.uv.w < 1.5) { dove.y += v.c.w * (1 - s); dove.xz += float2(sin(t * 0.9 + fase), cos(t * 0.7 + fase * 2)) * 0.55 + float2(0.8, 0.6) * s * 1.6; viva = smoothstep(0, 0.06, s) * smoothstep(1, 0.96, s); }
                    else { dove.y += v.c.w * 4 * s * (1 - s); float2 fuori = float2(cos(fase), sin(fase)); dove.xz += fuori * (0.4 + 2.6 * s) + 0.18 * float2(sin(t * 2.1 + fase), cos(t * 1.8 + fase)); viva = smoothstep(0, 0.10, s) * smoothstep(1, 0.93, s); }
                    float3 asse = normalize(float3(sin(fase * 3), 0.35, cos(fase * 5))); float giro = t * (1.6 + 1.4 * frac(v.uv.y * 3.7)) + fase * 4;
                    w = dove + Ruota(p, asse, giro) * viva * smoothstep(0.5, 1.4, distance(dove, _WorldSpaceCameraPos)); n = Ruota(float3(0, 1, 0), asse, giro); n *= sign(n.y + 0.001);
                }
                // luce anche in controluce: ali e petali sono sottili
                float d = saturate(dot(n, _PurSole.xyz)) * 0.65 + 0.35;
                float sotto = v.uv.w < 0.5 ? lerp(0.38, 1, smoothstep(-0.25, 0.15, _WorldSpaceCameraPos.y - w.y + 1.5)) : 1;       // visti dal basso, contro il cielo, sono sagome
                float3 l = lerp(_PurRimb.rgb, _PurAmb.rgb, n.y * 0.5 + 0.5) * 1.05 + _PurSoleC.rgb * d * SoleLibero(w, 0.5) + LuciMobili(w, n);
                o.col = ConFoschia(v.color.rgb * l * sotto, w); o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(i.col, 1); }
            ENDCG
        }
    }
}
