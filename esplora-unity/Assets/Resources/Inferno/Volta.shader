// La notte sopra la selva: orizzonte livido, stelle, luna piena, e l'alba dietro il colle («vestite già de' raggi del pianeta»).
Shader "Esplora/Inferno/Volta"
{
    Properties { _Alba ("Direzione dell'alba", Vector) = (0.9, 0.05, -0.35, 0) }
    SubShader
    {
        Tags { "Queue"="Geometry+400" "RenderType"="Background" "IgnoreProjector"="True" }
        ZWrite Off Cull Off      // dopo le cose piene: il cielo coperto non si calcola
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Inferno.cginc"
            float4 _Alba;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float Caso(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float h = saturate(d.y);
                float3 c = lerp(_InfNotte.rgb, float3(0.012, 0.016, 0.040), pow(h, 0.45));
                float3 al = normalize(_Alba.xyz); float a = saturate(dot(d, al));
                c += (pow(a, 5) * float3(0.42, 0.17, 0.10) + pow(a, 22) * float3(0.55, 0.28, 0.12)) * exp(-h * 7);
                // stelle
                float3 q = d * 90, g = floor(q); float s = Caso(g);
                float3 o = frac(q) - 0.5 - (float3(Caso(g + 1.3), Caso(g + 2.7), Caso(g + 4.1)) - 0.5) * 0.6;
                float st = step(0.975, s) * smoothstep(0.16, 0.0, length(o)) * smoothstep(0.02, 0.25, d.y);
                c += st * (0.45 + 0.55 * sin(T_INF * (1 + s * 3) + s * 90)) * lerp(float3(0.7, 0.8, 1), float3(1, 0.85, 0.7), Caso(g + 9.1)) * 1.4;
                // luna
                float m = dot(d, normalize(_InfLuna.xyz)); float3 u = d * 9;
                float disco = smoothstep(0.99935, 0.99955, m);
                c += disco * float3(1.25, 1.22, 1.10) * (0.65 + 0.5 * tex2D(_InfRumore, u.xy * 0.35 + u.z * 0.2).r) + pow(saturate(m), 220) * float3(0.20, 0.22, 0.28) + pow(saturate(m), 14) * float3(0.030, 0.036, 0.055);
                // veli di nubi
                float2 n = d.xz / (d.y + 0.22) * 0.16;
                float nu = saturate(tex2D(_InfRumore, n + T_INF * 0.0012).r * 1.7 - 0.72) * smoothstep(0.0, 0.3, d.y);
                c = lerp(c, float3(0.050, 0.055, 0.085) + pow(saturate(m), 10) * 0.16 + pow(a, 4) * float3(0.16, 0.06, 0.03), nu * 0.75);
                return fixed4(lerp(_InfNotte.rgb, c, smoothstep(-0.06, 0.03, d.y)), 1);
            }
            ENDCG
        }
    }
}
