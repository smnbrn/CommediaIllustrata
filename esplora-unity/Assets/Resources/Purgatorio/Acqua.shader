// Letè ed Eunoè: acqua limpida nei letti dell'Eden, cascate dal ciglio e di cornice in cornice, spruzzi.
// TEXCOORD0 = lungo la corrente, attraverso (-1..1), quanto cade (0 piano, 1 a piombo), tipo (0 acqua, 1 spruzzo). Per lo spruzzo NORMAL.xy = angolo del quadro e misura in z
Shader "Esplora/Purgatorio/Acqua"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float4 aria : TEXCOORD3; float libero : TEXCOORD4; };
            v2f vert (appdata v)
            {
                v2f o; o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = v.normal; o.uv = v.uv;
                if (v.uv.w > 0.5) { o.wp = InPiedi(o.wp, v.normal.xy, v.normal.zz * (1 + 0.12 * sin(T_INF * 0.9 + v.uv.x * 7))); o.uv.xy = v.normal.xy; o.uv.z = v.uv.x; o.n = float3(0, 1, 0); }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1)); o.aria = float4(AriaVerso(o.wp), QuantaAria(o.wp)); o.libero = SoleLibero(o.wp, o.wp.y > 140 ? 0 : 1.2);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 c; float a; float3 luce = _PurAmb.rgb * 0.85 + _PurSoleC.rgb * i.libero * 0.62;
                UNITY_BRANCH if (i.uv.w > 0.5)
                {
                    float d = 1 - saturate(length(i.uv.xy) * 2 - 0.02), r = tex2D(_InfRumore, i.uv.xy * 0.35 + float2(i.uv.z, i.uv.z * 0.37 - T_INF * 0.06)).r * 0.6 + tex2D(_InfRumore, i.uv.xy * 0.8 - float2(i.uv.z * 1.7, T_INF * 0.10)).r * 0.4;
                    a = d * d * smoothstep(0.25, 0.75, r) * 0.75; c = float3(0.92, 0.96, 1.0) * luce * 1.05;
                }
                else
                {
                    float cade = i.uv.z, s = i.uv.x - T_INF * lerp(0.9, 5.5, cade);
                    float f1 = tex2D(_InfRumore, float2(i.uv.y * 0.26 + i.uv.x * 0.004, s * 0.045)).r, f2 = tex2D(_InfRumore, float2(i.uv.y * 0.83 + 0.37, s * 0.105)).g, f3 = tex2D(_InfRumore, float2(i.uv.y * 0.31 + 0.6, s * 0.21)).a;
                    float3 v = normalize(_WorldSpaceCameraPos - i.wp), n = normalize(normalize(i.n) + float3(f1 - 0.5, 0, f3 - 0.5) * lerp(0.55, 0.2, cade));
                    float fr = 0.03 + 0.97 * pow(1 - saturate(abs(dot(n, v))), 4); float3 rif = Cielo(float3(reflect(-v, n).x, abs(reflect(-v, n).y), reflect(-v, n).z));
                    c = lerp(float3(0.10, 0.30, 0.30) * luce, rif, fr * 0.8) + _PurSoleC.rgb * i.libero * pow(saturate(dot(reflect(-v, n), _PurSole.xyz)), 90) * 0.8;
                    float schiuma = saturate(smoothstep(0.52, 0.80, f2 * 0.6 + f3 * 0.4 + cade * 0.30 - 0.24 * (1 - saturate(cade * 4))) + cade * 0.45 + smoothstep(0.62, 0.95, abs(i.uv.y)) * 0.35);
                    c *= lerp(0.62, 1, saturate(cade * 4));          // in piano è limpido e «bruno sotto l'ombra perpetua» (XXVIII 31-32)
                    c = lerp(c, float3(0.93, 0.97, 1.0) * luce * (0.72 + 0.42 * f3), schiuma);
                    float bordo = 1 - smoothstep(0.55, 1.0, abs(i.uv.y) + (f1 - 0.5) * lerp(0.25, 0.9, cade)); a = bordo * lerp(0.80, 0.62 + 0.55 * f2, cade);
                }
                return fixed4(lerp(c, i.aria.rgb, i.aria.w), saturate(a));
            }
            ENDCG
        }
    }
}
