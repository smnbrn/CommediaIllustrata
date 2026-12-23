// La volta: sfumatura, sole o luna, nuvole sottili, e di notte le stelle (con le quattro "non viste mai fuor ch'a la prima gente", Purg. I 24)
Shader "Esplora/Purgatorio/Cielo"
{
    SubShader
    {
        Tags { "Queue"="Geometry+60" } Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"
            float4 _Stelle[8]; float4 _Disco;       // stelle grandi (direzione, forza); disco: raggio in coseno, forza, nuvole
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.d = v.xyz; o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + normalize(v.xyz) * 1500, 1)); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d), c = Cielo(d); float notte = _InfParam.y, h = saturate(d.y);
                float s = dot(d, _PurSole.xyz);
                float2 p = d.xz / (h + 0.16); float nu = 0;
                UNITY_BRANCH if (d.y > 0) { float a = tex2D(_InfRumore, p * 0.11 + T_INF * 0.0011).r, b = tex2D(_InfRumore, p * float2(0.31, 0.24) - T_INF * 0.0017).r; nu = smoothstep(0.53, 0.92, a * 0.68 + b * 0.36) * smoothstep(0.0, 0.16, h) * _Disco.z; }
                c += _PurSoleC.rgb * smoothstep(_Disco.x, _Disco.x + 0.00025, s) * _Disco.y * (1 - nu * 0.7);
                UNITY_BRANCH if (notte > 0.01 && d.y > 0)
                {
                    float2 q = float2(atan2(d.z, d.x) * 14.0, d.y * 42.0), f = frac(q) - 0.5, id = floor(q); float r = frac(sin(dot(id, float2(12.9898, 78.233))) * 43758.5453), r2 = frac(r * 91.7);
                    c += notte * smoothstep(0.985, 1.0, 1 - length(f - (float2(r, r2) - 0.5) * 0.7) * 0.28) * step(0.45, r) * (0.35 + 0.65 * r2) * (0.75 + 0.25 * sin(T_INF * 2 + r * 60)) * smoothstep(0, 0.2, h);
                    for (int k = 0; k < 8; k++) { float t = saturate(1 - (1 - dot(d, _Stelle[k].xyz)) * 9000); c += notte * _Stelle[k].w * (t * t * 1.6 + 0.14 * pow(saturate(dot(d, _Stelle[k].xyz)), 9000)) * float3(0.9, 0.95, 1.1); }
                }
                c = lerp(c, _PurBasso.rgb * 1.05 + _PurVampa.rgb * (0.25 + 0.6 * saturate(s)) + _PurAmb.rgb * 0.22, nu * 0.62);
                c = lerp(c, FUMO, QuantoFumo(_WorldSpaceCameraPos + d * 1500));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
