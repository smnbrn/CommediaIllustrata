// La roccia della voragine: rilievo proiettato dai tre assi (nessuna cucitura), luce fissa calcolata nei vertici,
// crepe incandescenti, fango lucido e ghiaccio secondo il cerchio.
// COLOR = colore e ombra (alfa); TEXCOORD0 = luce dei fuochi (rgb) e tremolio; TEXCOORD1 = suolo crepato (negativo: terra con erba e foglie), brace, umido, gelo
Shader "Esplora/Inferno/Roccia"
{
    Properties { _Roccia ("Roccia", 2D) = "gray" {} _Suolo ("Suolo", 2D) = "gray" {} _Scala ("Scala", Float) = 0.11 _Rilievo ("Rilievo", Float) = 1.0
                 _Apri ("Apertura del coperchio", Float) = -10 _RagApri ("Raggio del coperchio", Float) = 104 }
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
            #pragma multi_compile_local _ COPERCHIO      // solo la terra che si apre scarta punti: tutto il resto può saltare ciò che è già coperto
            #pragma multi_compile_local _ FUORI          // luna, alba, erba e foglie: solo in superficie e nei primi cerchi
            #include "Inferno.cginc"

            sampler2D _Roccia, _Suolo; float _Scala, _Rilievo, _Apri, _RagApri;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 luce : TEXCOORD0; float4 stile : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float4 luce : TEXCOORD0; float4 stile : TEXCOORD1; float3 wp : TEXCOORD2; float3 n : TEXCOORD3; float3 aria : TEXCOORD4; float4 foschia : TEXCOORD5; float4 amb : TEXCOORD6; };

            v2f vert (appdata v)
            {
                v2f o;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1));
                o.n = UnityObjectToWorldNormal(v.normal);
                o.color = v.color; o.stile = v.stile;
                o.luce = float4(v.luce.rgb * (1 + (tex2Dlod(_InfRumore, float4(T_INF * 0.23, v.luce.w, 0, 0)).r - 0.5) * 0.55), 1);      // i fuochi tremano
                o.aria = ColoreAria(o.wp.y); float d = distance(_WorldSpaceCameraPos, o.wp);
                o.foschia = float4(lerp(o.aria, ColoreAria(_WorldSpaceCameraPos.y), 0.35), 1 - exp(-d * _InfParam.x)); o.amb = float4(Ambiente(o.wp.y), 1.25 - d * 0.045);
                return o;
            }

            #define RUM(p, dx, dy, k, o) tex2Dgrad(_InfRumore, (p) * (k) + (o), (dx) * (k), (dy) * (k))
            // la roccia vista da un lato: la stessa texture a un passo più largo, a macchie (la ripetizione non si vede), e da vicino un secondo passo tre volte più fitto.
            // Ogni lettura si fa solo dove serve: le schede integrate passano qui quasi tutto il loro tempo
            float4 Lato(float2 u, float2 gx, float2 gy, float mm, float vic, float o1, float o2)
            {
                float4 a = 0;
                UNITY_BRANCH if (mm < 0.99) a = tex2Dgrad(_Roccia, u, gx, gy);
                UNITY_BRANCH if (mm > 0.01) { float2 k = float2(-0.47, 0.47); a = lerp(a, tex2Dgrad(_Roccia, u * k + o1, gx * k, gy * k), mm); }
                UNITY_BRANCH if (vic > 0.01) { float4 b = tex2Dgrad(_Roccia, u * 3.1 + o2, gx * 3.1, gy * 3.1); a = lerp(a, float4(a.rg * 0.62 + b.rg * 0.62 - 0.12, a.b * 0.7 + b.b * 0.3, a.a * lerp(1, b.a * 1.25, 0.6)), vic); }
                return a;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float orlo = 0;
                #ifdef COPERCHIO
                if (_Apri > -5)      // il coperchio si consuma dal centro verso il bordo, con l'orlo di brace
                {
                    float q = length(i.wp.xz) / _RagApri + (tex2D(_InfRumore, i.wp.xz * 0.021).r - 0.5) * 0.30 - _Apri;
                    clip(q); orlo = saturate(1 - q * 16);
                }
                #endif
                float3 n = normalize(i.n), occhio = _WorldSpaceCameraPos - i.wp; float verso = dot(n, occhio); if (verso < 0 && verso * verso > 0.1225 * dot(occhio, occhio)) n = -n;
                float3 w = n * n; w = w * w * abs(n); w = max(w - 0.02 * (w.x + w.y + w.z), 0); w /= (w.x + w.y + w.z);
                float2 ux = i.wp.zy * _Scala, uy = i.wp.xz * _Scala, uz = i.wp.xy * _Scala; float3 ex = ddx(i.wp), ey = ddy(i.wp), gx = ex * _Scala, gy = ey * _Scala;
                float vic = saturate(i.amb.w);
                float mm = smoothstep(0.38, 0.62, tex2D(_InfRumore, float2(i.wp.x * 0.7 + i.wp.z, i.wp.y * 1.3 + i.wp.x * 0.3) * 0.027).r);
                float grana = tex2D(_InfRumore, i.wp.xz * 0.05).a, terra = 0, zolle = 0, ciuffi = 0, secche = 0;
                #ifdef FUORI
                terra = saturate(-i.stile.x);
                #endif
                float4 a = float4(0.5, 0.5, 0.5, 1), b = a, g = a, s = float4(0.5, 0.5, 0.5, 0);
                UNITY_BRANCH if (w.x > 0) a = Lato(ux, gx.zy, gy.zy, mm, vic, 0.29, 0.37);
                UNITY_BRANCH if (w.z > 0) b = Lato(uz, gx.xy, gy.xy, mm, vic, 0.53, 0.61);
                UNITY_BRANCH if (w.y > 0 || i.stile.w > 0.01)
                {
                    float cr = saturate(i.stile.x * 1.6 - 0.1 + (grana - 0.5) * 0.6);
                    s = tex2Dgrad(_Suolo, uy * 1.15, gx.xz * 1.15, gy.xz * 1.15); g = float4(s.rgb, 1 - s.a * 0.70);
                    UNITY_BRANCH if (cr < 0.99 && terra < 0.99) g = lerp(tex2Dgrad(_Roccia, uy * 0.8, gx.xz * 0.8, gy.xz * 0.8), g, cr);
                }
                #ifdef FUORI
                UNITY_BRANCH if (terra > 0.01)
                {   // la selva e il prato del Limbo: zolle, ciuffi d'erba, foglie secche; niente lastre
                    zolle = RUM(i.wp.xz, ex.xz, ey.xz, 0.21, 0).r * 0.6 + RUM(i.wp.xz, ex.xz, ey.xz, 0.63, 0.3).r * 0.4;
                    float lon = smoothstep(45, 120, (1.25 - i.amb.w) / 0.045);      // da lontano le zolle si vedrebbero ripetere: al loro posto macchie larghe, girate di sbieco
                    UNITY_BRANCH if (lon > 0.01) { float2x2 sb = float2x2(0.8, 0.6, -0.6, 0.8); zolle = lerp(zolle, 0.10 + 0.8 * RUM(mul(sb, i.wp.xz), mul(sb, ex.xz), mul(sb, ey.xz), 0.023, 0.1).r, lon); }
                    ciuffi = RUM(i.wp.xz, ex.xz, ey.xz, 1.35, zolle * 0.25).a;
                    float4 s2 = tex2Dgrad(_Suolo, uy * 3.3 + 0.21, gx.xz * 3.3, gy.xz * 3.3);
                    g = lerp(g, float4(lerp(float2(0.5, 0.5), s2.rg, 0.55) + (float2(ciuffi, RUM(i.wp.zx, ex.zx, ey.zx, 1.35, 0.4).a) - 0.5) * 0.55, 0.22 + zolle * 0.5 + (ciuffi - 0.5) * 0.55, 0.62 + 0.38 * smoothstep(0.25, 0.6, zolle + ciuffi * 0.3)), terra);
                    secche = RUM(i.wp.xz, ex.xz, ey.xz, 0.043, 0.7).r;
                }
                #endif
                float2 na = a.rg * 2 - 1, nb = b.rg * 2 - 1, ng = g.rg * 2 - 1;
                float3 nd = float3(0, na.y, na.x) * w.x + float3(nb.x, nb.y, 0) * w.z + float3(ng.x, 0, ng.y) * w.y;
                float3 nn = normalize(n + nd * _Rilievo * (1 - i.stile.w * 0.65));
                float h = a.b * w.x + b.b * w.z + g.b * w.y;
                float cav = a.a * w.x + b.a * w.z + g.a * w.y;
                // un secondo sguardo, molto più largo, rompe la ripetizione
                float largo = tex2D(_InfRumore, i.wp.xz * 0.017 + i.wp.y * 0.013).r * 0.6 + tex2D(_InfRumore, float2(i.wp.x + i.wp.z, i.wp.y * 2.2) * 0.031).a * 0.4;

                float3 col = i.color.rgb * (0.46 + 0.86 * h) * lerp(0.68, 1.26, largo);
                col = lerp(col, dot(col, float3(0.33, 0.5, 0.17)).xxx * float3(1.04, 1.0, 0.95), 0.34 * saturate(1.4 - largo * 1.3));        // venature di pietra nuda
                col = lerp(col, col * float3(1.10, 1.04, 0.94) + 0.012, w.y * 0.6);          // polvere sui ripiani
                #ifdef FUORI
                col = lerp(col, col.g * float3(1.16, 0.93, 0.66), terra * w.y * smoothstep(0.36, 0.66, zolle * 0.45 + secche * 0.6) * 0.60);       // foglie secche
                #endif
                float ao = i.color.a * lerp(0.22, 1.14, cav);

                float3 fuochi = i.luce.rgb * (0.45 + 0.75 * cav) * (0.75 + 0.5 * saturate(dot(nn, n)));
                #ifdef FUORI
                float3 l = Illumina(i.wp, nn, ao) + fuochi;
                #else
                float3 l = IlluminaDentro(i.wp, nn, ao, i.amb.rgb) + fuochi;
                #endif

                UNITY_BRANCH if (i.stile.w > 0.01) {      // ghiaccio: più chiaro, venato, con riflessi freddi
                float3 gh = float3(0.26, 0.40, 0.52) * (0.50 + 0.6 * h) + s.a * float3(0.20, 0.26, 0.30);
                col = lerp(col, gh * (0.75 + 0.5 * largo), i.stile.w * 0.85); }
                float3 r = col * l;

                float lucido = i.stile.z + i.stile.w;
                UNITY_BRANCH if (lucido > 0.01)
                {
                    float3 vista = normalize(occhio), mezzo = normalize(vista + normalize(float3(-i.wp.x, abs(i.wp.y) * 0.5 + 20, -i.wp.z)));
                    float sp = pow(saturate(dot(nn, mezzo)), 42) * lucido, fr = pow(1 - saturate(dot(nn, vista)), 4) * lucido;
                    r += (sp * 0.85 + fr * 0.40) * (l * 0.6 + i.aria);
                }
                UNITY_BRANCH if (i.stile.y > 0.01)
                {   // brace nelle crepe
                    float br = i.stile.y * lerp(saturate(1 - a.a * w.x - b.a * w.z - w.y) * 0.8, s.a, w.y);
                    br *= 0.55 + 0.75 * RUM(i.wp.xz, ex.xz, ey.xz, 0.35 * _Scala, float2(T_INF * 0.012, -T_INF * 0.009)).r;
                    r += br * br * float3(3.4, 0.95, 0.16) + br * float3(0.55, 0.10, 0.02);
                }
                r += orlo * orlo * float3(4.0, 1.25, 0.22) + orlo * float3(0.6, 0.1, 0.02);
                return fixed4(lerp(r, i.foschia.rgb, i.foschia.w), 1);
            }
            ENDCG
        }
    }
}
