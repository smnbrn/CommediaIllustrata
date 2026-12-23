// La roccia del monte: rilievo proiettato dai tre assi, prati, gradini levigati, riva bagnata.
// COLOR = pietra e ombra (alfa); TEXCOORD0 = luci fisse (rgb) e tremolio; TEXCOORD1 = erba, levigato (scale), bagnato, orizzonte verso l'asse
Shader "Esplora/Purgatorio/Monte"
{
    Properties { _Roccia ("Roccia", 2D) = "gray" {} _Suolo ("Suolo", 2D) = "gray" {} _Scala ("Scala", Float) = 0.10 _Rilievo ("Rilievo", Float) = 1.0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"
            sampler2D _Roccia, _Suolo; float _Scala, _Rilievo;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 luce : TEXCOORD0; float4 stile : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float4 luce : TEXCOORD0; float4 stile : TEXCOORD1; float4 wp : TEXCOORD2; float3 n : TEXCOORD3; float4 aria : TEXCOORD4; };

            v2f vert (appdata v)
            {
                v2f o; o.wp.xyz = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.wp.xyz, 1)); o.n = v.normal; o.color = v.color; o.stile = v.stile;
                o.luce = float4(v.luce.rgb * (1 + (tex2Dlod(_InfRumore, float4(T_INF * 0.23, v.luce.w, 0, 0)).r - 0.5) * 0.45), SoleLibero(o.wp.xyz, v.stile.w));
                o.wp.w = 1.25 - distance(_WorldSpaceCameraPos, o.wp.xyz) * 0.035; o.aria = float4(AriaVerso(o.wp.xyz), QuantaAria(o.wp.xyz));
                return o;
            }
            float4 Lato(float2 u, float2 gx, float2 gy, float mm, float vic, float o1)
            {
                float4 a = 0;
                UNITY_BRANCH if (mm < 0.99) a = tex2Dgrad(_Roccia, u, gx, gy);
                UNITY_BRANCH if (mm > 0.01) { float2 k = float2(-0.47, 0.47); a = lerp(a, tex2Dgrad(_Roccia, u * k + o1, gx * k, gy * k), mm); }
                UNITY_BRANCH if (vic > 0.01) { float4 b = tex2Dgrad(_Roccia, u * 3.1 + o1 * 2, gx * 3.1, gy * 3.1); a = lerp(a, float4(a.rg * 0.62 + b.rg * 0.62 - 0.12, a.b * 0.7 + b.b * 0.3, a.a * lerp(1, b.a * 1.25, 0.6)), vic); }
                return a;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 wp = i.wp.xyz, n = normalize(i.n), occhio = _WorldSpaceCameraPos - wp; float verso = dot(n, occhio); if (verso < 0 && verso * verso > 0.1225 * dot(occhio, occhio)) n = -n;
                float3 w = n * n; w = w * w * abs(n); w = max(w - 0.02 * (w.x + w.y + w.z), 0); w /= (w.x + w.y + w.z);
                float3 ex = ddx(wp), ey = ddy(wp), gx = ex * _Scala, gy = ey * _Scala; float vic = saturate(i.wp.w);
                float mm = smoothstep(0.38, 0.62, tex2D(_InfRumore, float2(wp.x * 0.7 + wp.z, wp.y * 1.3 + wp.x * 0.3) * 0.023).r);
                float largo = tex2D(_InfRumore, wp.xz * 0.013 + wp.y * 0.011).r * 0.6 + tex2D(_InfRumore, float2(wp.x + wp.z, wp.y * 2.2) * 0.027).a * 0.4;
                float4 a = float4(0.5, 0.5, 0.5, 1), b = a, g = a;
                UNITY_BRANCH if (w.x > 0) a = Lato(wp.zy * _Scala, gx.zy, gy.zy, mm, vic, 0.29);
                UNITY_BRANCH if (w.z > 0) b = Lato(wp.xy * _Scala, gx.xy, gy.xy, mm, vic, 0.53);
                UNITY_BRANCH if (w.y > 0) g = Lato(wp.xz * _Scala * 0.8, gx.xz * 0.8, gy.xz * 0.8, mm, vic, 0.71);
                float2 na = a.rg * 2 - 1, nb = b.rg * 2 - 1, ng = g.rg * 2 - 1; float h = a.b * w.x + b.b * w.z + g.b * w.y, cav = a.a * w.x + b.a * w.z + g.a * w.y;
                float3 col = i.color.rgb * (0.50 + 0.80 * h) * lerp(0.74, 1.22, largo);
                float strati = tex2D(_InfRumore, float2(wp.y * 0.13 + wp.x * 0.035 + largo * 0.8, 0.37)).r; col *= lerp(1, 0.84 + 0.32 * strati, 1 - w.y);      // gli strati della montagna
                // l'erba prende dove il masso è più basso: margini irregolari, mai una linea
                float erba = 0; UNITY_BRANCH if (i.stile.x > 0.02)
                {
                    float z1 = tex2Dgrad(_InfRumore, wp.xz * 0.19, ex.xz * 0.19, ey.xz * 0.19).r, z2 = tex2Dgrad(_InfRumore, wp.zx * 0.83 + z1 * 0.13, ex.zx * 0.83, ey.zx * 0.83).a * 0.45 + tex2Dgrad(_InfRumore, wp.xz * 2.9 + z1 * 0.2, ex.xz * 2.9, ey.xz * 2.9).b * 0.55, z3 = tex2D(_InfRumore, wp.xz * 0.031 + 0.4).r;
                    erba = smoothstep(0.42, 0.62, i.stile.x * 0.95 + (0.5 - h) * 0.5 + (z1 - 0.5) * 0.7);
                    float3 ve = lerp(float3(0.17, 0.29, 0.09), float3(0.44, 0.50, 0.17), saturate(z3 * 1.5 - 0.3 + (z1 - 0.5) * 0.7)) * (0.55 + 0.9 * z2);
                    col = lerp(col, ve, erba); ng = lerp(ng, float2(z2, z1) - 0.5, erba); cav = lerp(cav, 0.7 + 0.3 * z2, erba);
                }
                float sab = saturate(-i.stile.y) * (1 - erba); UNITY_BRANCH if (sab > 0.01)
                {   // sabbia: niente crepe, grana fine e piccole dune lasciate dalle onde
                    float s1 = tex2D(_InfRumore, wp.xz * 0.9).a, s2 = tex2D(_InfRumore, wp.xz * 0.11).r, s3 = sin((i.stile.z * 26 + s2 * 9) * 1.4);
                    col = lerp(col, i.color.rgb * (0.80 + 0.30 * s1 + 0.24 * (s2 - 0.5)), sab); ng = lerp(ng, float2(s1 - 0.5, s2 - 0.5) * 0.35 + s3 * 0.05, sab); cav = lerp(cav, 0.86 + 0.14 * s1, sab);
                }
                float mar = saturate(i.stile.y * 2 - 2.5); UNITY_BRANCH if (mar > 0.01)
                {   // marmo: liscio, con venature sottili e morbide al posto delle crepe
                    float2 q = float2(wp.x + wp.z * 0.6, wp.y + wp.z * 0.4); float m1 = tex2D(_InfRumore, q * 0.09).r, m2 = tex2D(_InfRumore, q * 0.31 + m1 * 0.5).r;
                    float ven = saturate(1 - abs(m2 - 0.5) * 16) * smoothstep(0.35, 0.65, m1);
                    col = lerp(col, i.color.rgb * (0.94 + 0.14 * (m1 - 0.5) - 0.24 * ven), mar); cav = lerp(cav, 0.88, mar);
                }
                float3 nn = normalize(n + (float3(0, na.y, na.x) * w.x + float3(nb.x, nb.y, 0) * w.z + float3(ng.x, 0, ng.y) * w.y) * _Rilievo * (1 - saturate(i.stile.y) * 0.6) * (1 - mar * 0.85));
                float ao = i.color.a * lerp(0.35, 1.12, cav);
                float3 l = IlluminaCon(wp, nn, ao, i.luce.w) + i.luce.rgb * (0.45 + 0.75 * cav);
                float3 r = col * l;
                UNITY_BRANCH if (i.stile.z > 0.01) { float3 v = normalize(_WorldSpaceCameraPos - wp); r += i.stile.z * pow(1 - saturate(dot(nn, v)), 4) * Cielo(reflect(-v, nn)) * 0.5; }
                return fixed4(lerp(r, i.aria.rgb, i.aria.w), 1);
            }
            ENDCG
        }
    }
}
