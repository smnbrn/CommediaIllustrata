// Alberi e cespugli di Selva.cs. Senza FOGLIE: tronchi e chiome piene (nessun ritaglio, la scheda scarta i pixel coperti). Con FOGLIE: le carte ritagliate.
// COLOR = tinta e ombra; TEXCOORD0 = u, v, vento, tipo; TEXCOORD1.x = orizzonte verso l'asse del monte
Shader "Esplora/Purgatorio/Fronda"
{
    Properties { _Foglie ("Foglie", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-5" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ FOGLIE
            #include "Purgatorio.cginc"
            sampler2D _Foglie;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 uv : TEXCOORD0; float2 altro : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float4 aria : TEXCOORD3; float3 sole : TEXCOORD4; float3 amb : TEXCOORD5; };

            v2f vert (appdata v)
            {
                v2f o; o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = v.normal; o.color = v.color; o.uv = v.uv;
                float f = dot(o.wp.xz, float2(0.11, 0.17)), raff = 0.6 + 0.4 * sin(T_INF * 0.35 + f * 0.4);        // le fronde «tremolando» tutte da una parte (XXVIII 10)
                o.wp.xz += float2(0.8, 0.6) * v.uv.z * raff * (0.05 * sin(T_INF * 1.7 + f * 3) + 0.05) + 0.022 * v.uv.z * sin(T_INF * 4.3 + o.wp.yx * 5);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1)); o.aria = float4(AriaVerso(o.wp), QuantaAria(o.wp));
                // il sole passa anche attraverso le foglie
                float3 vista = normalize(o.wp - _WorldSpaceCameraPos); float libero = SoleLibero(o.wp, v.altro.x), foglia = step(0.5, v.uv.w);
                o.sole = _PurSoleC.rgb * libero * (0.45 + 0.55 * v.color.a) * (1 + foglia * 0.7 * pow(saturate(dot(vista, _PurSole.xyz)), 3) * v.color.a);
                o.amb = lerp(_PurRimb.rgb, _PurAmb.rgb, v.normal.y * 0.5 + 0.5) * v.color.a + LuciMobili(o.wp, v.normal);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n), c = i.color.rgb; float som = 1;
            #ifdef FOGLIE
                fixed4 t = tex2D(_Foglie, i.uv.xy); clip(t.a - 0.45); som = 0.42 + 0.78 * t.r; n = normalize(n + (t.r - 0.75) * 0.5);
                float d = saturate(dot(n, _PurSole.xyz) * 0.72 + 0.28);
            #else
                UNITY_BRANCH if (i.uv.w < 0.5) { som = 0.55 + 0.75 * tex2D(_InfRumore, float2(i.uv.x * 0.6 + i.wp.y * 0.02, i.wp.y * 0.09)).g; }
                else if (i.uv.w > 2.5) { som = 0.45 + 0.75 * i.uv.y; }          // fili d'erba e fiori
                else
                {   // le foglie disegnate, proiettate dai tre lati e pesate con la normale: niente striature; dove il disegno è vuoto resta il buio fra le fronde
                    float3 k = pow(abs(n), 5); k /= k.x + k.y + k.z; float3 q = i.wp * 0.52;
                    fixed4 f = tex2D(_Foglie, q.zy + q.x * 0.31) * k.x + tex2D(_Foglie, q.xz + q.y * 0.27) * k.y + tex2D(_Foglie, q.xy + q.z * 0.23) * k.z;
                    float4 a = tex2D(_InfRumore, (i.wp.xz + i.wp.y * float2(0.6, -0.5)) * 0.10); float pien = smoothstep(0.25, 0.75, f.a);
                    som = lerp(0.34, 0.50 + 0.74 * f.r, pien) * (0.74 + 0.52 * a.a); n = normalize(n + (f.r - 0.6) * float3(0.8, 0.5, -0.7) * pien + (float3(a.r, a.g, a.b) - 0.5) * 0.7); c *= 0.86 + 0.30 * a.r;
                }
                float d = saturate(dot(n, _PurSole.xyz) * 0.80 + 0.20);
            #endif
                float3 r = c * som * (i.amb * 1.05 + i.sole * d);
                return fixed4(lerp(r, i.aria.rgb, i.aria.w), 1);
            }
            ENDCG
        }
    }
}
