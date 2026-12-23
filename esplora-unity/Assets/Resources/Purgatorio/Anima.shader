// Le anime e le grandi figure: colore nei vertici, luce fissa dei fuochi vicini, controluce, piccoli movimenti e giri attorno alla voragine.
// TEXCOORD0 = luce dei fuochi (rgb), fase; TEXCOORD1 = perno della figura (xyz), ampiezza (positiva: ondeggia in piedi; negativa: galleggia nel vento)
Shader "Esplora/Purgatorio/Anima"
{
    Properties { _Tinta ("Tinta", Color) = (1,1,1,1) _Contro ("Controluce", Float) = 0.8 _Gelo ("Sotto il ghiaccio", Range(0,1)) = 0 _Scarto ("Scarto", Float) = 0
                 _Giro ("Giro", Float) = 0 _Vuoto ("Vuoto", Vector) = (0,0,0,0) _Apri ("Apertura del coperchio", Float) = -10 _RagApri ("Raggio del coperchio", Float) = 104
                 _LuceProp ("Luce propria", Color) = (0,0,0,0) _Grana ("Grana", Float) = 0.9 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Offset [_Scarto], [_Scarto]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ COPERCHIO
            #include "Purgatorio.cginc"

            fixed4 _Tinta, _LuceProp; float _Contro, _Gelo, _Apri, _RagApri, _Grana;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 luce : TEXCOORD0; float4 perno : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 luce : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float3 perno : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, n = v.normal, k = v.perno.xyz; float f = v.luce.w * 6.283, am = v.perno.w, t = T_INF;
                float3 d = p - k;
                if (am > 0)
                {   // in piedi: il corpo oscilla di più in alto
                    float q = saturate(d.y) * am;
                    p.x += sin(t * 1.3 + f) * q * 0.10; p.z += cos(t * 1.05 + f * 1.7) * q * 0.10; p.y += sin(t * 2.1 + f) * q * 0.025;
                }
                else if (am < 0)
                {   // nel vento: sale, scende e si torce
                    float s, c; sincos(sin(t * 0.9 + f) * 0.38, s, c);
                    d.xz = float2(d.x * c - d.z * s, d.x * s + d.z * c);
                    p = k + d + float3(sin(t * 0.8 + f), sin(t * 1.1 + f * 1.3) * 1.6 + sin(t * 2.3 + f) * 0.4, cos(t * 0.7 + f)) * -am;
                    k += float3(0, 0, 0);
                }
                Gira(p, n, k);
                o.wp = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.perno = mul(unity_ObjectToWorld, float4(k, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1));
                o.n = UnityObjectToWorldNormal(n);
                o.color = v.color * _Tinta; o.luce = v.luce.rgb;
                return o;
            }

            fixed4 frag (v2f i, fixed faccia : VFACE) : SV_Target
            {
                float orlo = 0;
                #ifdef COPERCHIO
                if (_Apri > -5)
                {
                    float q = length(i.perno.xz) / _RagApri + (tex2D(_InfRumore, i.perno.xz * 0.021).r - 0.5) * 0.30 - _Apri + (tex2D(_InfRumore, i.wp.xy * 0.4).a - 0.5) * 0.10 + saturate(i.wp.y * 0.1) * 0.05;
                    clip(q); orlo = saturate(1 - q * 14);
                }
                #endif
                float3 n = normalize(i.n) * (faccia > 0 ? 1 : -1);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 l = Illumina(i.wp, n, 1) * 1.25 + i.luce * (0.62 + 0.38 * n.y);
                // pieghe della stoffa che scendono dritte e una grana leggera; le vesti chiare restano quasi pulite («bianche come gigli»)
                float3 u = (i.wp - i.perno) * _Grana, pn = abs(n); float lato = pn.z > pn.x ? u.x : u.z;
                float gr = tex2D(_InfRumore, float2(lato * 1.9 + u.y * 0.12, u.y * 0.16 + i.perno.x * 0.37)).r * 0.62 + tex2D(_InfRumore, float2(lato, u.y) * 2.1).a * 0.38;
                float forte = lerp(0.95, 0.42, smoothstep(0.30, 0.85, dot(i.color.rgb, 0.3333)));
                float3 c = i.color.rgb * (1 + (gr - 0.5) * forte) * l;
                float r = pow(1 - saturate(dot(n, v)), 2.6);
                c += r * _Contro * (ColoreAria(i.wp.y) * 1.3 + i.luce * 0.55) * (0.4 + 0.6 * i.color.rgb);
                c += _LuceProp.rgb * _LuceProp.a * 2 * i.color.rgb;
                c = lerp(c, ColoreAria(i.wp.y) * 0.55 + float3(0.05, 0.10, 0.14), _Gelo);
                c += orlo * orlo * float3(3.4, 1.0, 0.18);
                return fixed4(ConFoschia(c, i.wp), 1);
            }
            ENDCG
        }
    }
}
