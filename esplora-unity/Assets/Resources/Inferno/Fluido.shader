// I fiumi e le paludi: Acheronte, Stige, Flegetonte, la pece dei barattieri, la cascata del burrato. uv = lungo la corrente, attraverso.
// COLOR.a = 0 alla riva, 1 al centro
Shader "Esplora/Inferno/Fluido"
{
    Properties { _Fondo ("Colore profondo", Color) = (0.02,0.03,0.04,1) _Cresta ("Colore delle creste", Color) = (0.12,0.16,0.18,1) _Brace ("Luce propria", Color) = (0,0,0,0)
                 _Forza ("Forza della luce propria", Float) = 0 _Corrente ("Corrente", Float) = 0.15 _Scala ("Scala", Float) = 0.12 _Lucido ("Lucido", Float) = 1 _Bolle ("Bolle", Float) = 0 _Schiuma ("Schiuma", Color) = (0.2,0.2,0.2,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Inferno.cginc"

            fixed4 _Fondo, _Cresta, _Brace, _Schiuma; float _Forza, _Corrente, _Scala, _Lucido, _Bolle;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; fixed riva : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o; o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wp.y += (sin(o.wp.x * 1.1 + T_INF * 1.3) + sin(o.wp.z * 1.3 - T_INF * 1.1)) * 0.02 * v.normal.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1)); o.uv = v.uv; o.n = UnityObjectToWorldNormal(v.normal); o.riva = v.color.a;
                return o;
            }

            float Onda(float2 u)
            {
                float t = T_INF * _Corrente;
                float2 g = float2(tex2D(_InfRumore, u * 0.45 + float2(t * 0.35, 0.3)).r, tex2D(_InfRumore, u * 0.45 + float2(0.6, -t * 0.22)).a) - 0.5;
                return tex2D(_InfRumore, u + g * 0.30 - float2(t, 0)).g * 0.62 + tex2D(_InfRumore, u * 2.3 + g * 0.4 - float2(t * 1.7, t * 0.2)).r * 0.38;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 u = i.uv * _Scala; float e = 0.012;
                float h = Onda(u), hx = Onda(u + float2(e, 0)), hy = Onda(u + float2(0, e));
                float3 base = normalize(i.n);
                float3 n = normalize(base + float3(h - hx, 0, h - hy) * 2.4);
                float b = 0;
                if (_Bolle > 0)
                {   // bolle che gonfiano e scoppiano
                    float2 q = i.uv * 0.9, c = floor(q); float f = frac(sin(dot(c, float2(12.98, 78.23))) * 43758.5), a = frac(T_INF * (0.18 + 0.22 * f) + f * 7);
                    float d = length(frac(q) - 0.5 - 0.22 * float2(sin(f * 40), cos(f * 57)));
                    float r = 0.30 * f * a; b = smoothstep(r, r * 0.72, d) * step(0.45, f) * step(a, 0.93) * _Bolle;
                    n = normalize(n + float3(0, b, 0));
                }
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float cr = smoothstep(0.38, 0.95, h);
                float3 c = lerp(_Fondo.rgb, _Cresta.rgb, cr) * (0.5 + Illumina(i.wp, n, 1) * 0.9);
                float fr = pow(1 - saturate(dot(n, v)), 4) * _Lucido;
                float3 m = normalize(v + normalize(float3(-i.wp.x, 30, -i.wp.z)));
                c += (fr * 0.75 + pow(saturate(dot(n, m)), 70) * 0.9 * _Lucido) * (ColoreAria(i.wp.y) * 1.5 + _Brace.rgb * 0.3);
                float caldo = pow(saturate(h * 1.18), 3.2);
                c += _Brace.rgb * _Forza * (0.16 + caldo * 1.7 + b * 0.5);
                float riva = 1 - smoothstep(0.0, 0.42, i.riva + (h - 0.5) * 0.35);
                c = lerp(c, _Schiuma.rgb * (0.4 + Illumina(i.wp, n, 1)) + _Brace.rgb * _Forza * 0.25, riva * 0.75);
                c += b * _Cresta.rgb * 0.5;
                return fixed4(ConFoschia(c, i.wp), 1);
            }
            ENDCG
        }
    }
}
