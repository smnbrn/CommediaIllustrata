// Il mare attorno all'isola: riflette lo stesso cielo della volta, si schiarisce sui bassi fondali, schiuma alla riva.
// TEXCOORD0.x = profondità dell'acqua (unità), y = 0 al largo
Shader "Esplora/Purgatorio/Mare"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry+40" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite On      // scrive la profondità: il cielo, disegnato dopo, non lo copre
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float2 u : TEXCOORD1; };
            v2f vert (float4 v : POSITION, float2 u : TEXCOORD0) { v2f o; o.wp = mul(unity_ObjectToWorld, v).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1)); o.u = u; return o; }
            float2 Onde(float2 p, float k, float2 vel) { float4 a = tex2D(_InfRumore, p * k + vel * T_INF), b = tex2D(_InfRumore, p.yx * k * 1.37 - vel.yx * T_INF * 0.8 + 0.3); return float2(a.r - b.r, a.a - b.a) ; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.wp; float d = length(v); v /= d;
                float vic = 1 / (1 + d * 0.012);
                float2 o = Onde(i.wp.xz, 0.011, float2(0.0042, 0.0031)) * 0.55 * (0.35 + 0.65 * vic) + Onde(i.wp.xz + 60 * tex2D(_InfRumore, i.wp.zx * 0.0009).r, 0.0031, float2(0.0011, 0.0009)) * 0.42 * (1 - vic) + Onde(i.wp.xz, 0.047, float2(0.011, -0.013)) * 0.65 * vic + Onde(i.wp.xz, 0.21, float2(-0.03, 0.041)) * 0.5 * vic * vic;
                float3 n = normalize(float3(o.x * 0.42, 1, o.y * 0.42));
                float fr = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5); float3 ri = reflect(-v, n); ri.y = abs(ri.y);
                float luce = dot(_PurAmb.rgb, 0.33) + dot(_PurSoleC.rgb, 0.12) * saturate(_PurSole.y + 0.2);
                float3 fondo = lerp(float3(0.16, 0.50, 0.50), float3(0.015, 0.085, 0.16), saturate(i.u.x * 0.17)) * luce;
                float3 r = lerp(fondo, Cielo(ri), fr);
                float sp = pow(saturate(dot(normalize(v + _PurSole.xyz), n)), 260) * 5 + pow(saturate(dot(normalize(v + _PurSole.xyz), n)), 40) * 0.22; r += _PurSoleC.rgb * sp;       // il tremolar de la marina
                float on = tex2D(_InfRumore, i.wp.xz * 0.09 + o * 0.05).r, riva = i.u.x + (on - 0.5) * 0.9 + sin(T_INF * 0.55 + on * 5) * 0.16;
                float sch = smoothstep(0.42, 0.10, riva) * smoothstep(0.35, 0.6, tex2D(_InfRumore, i.wp.xz * 0.34 + o * 0.12).a + 0.22 - riva * 0.2);
                r = lerp(r, luce * 1.25, sch * 0.8);
                return fixed4(ConFoschia(r, i.wp), saturate(i.u.x * 0.55 + 0.28 + fr + sch));
            }
            ENDCG
        }
    }
}
