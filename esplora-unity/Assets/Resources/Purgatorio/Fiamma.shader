// Fiamme: ogni quadrato guarda la camera restando in piedi; la forma viene dal rumore che sale. Tutte in una sola mesh.
// POSITION = piede, TEXCOORD0 = angolo del quadrato (x -0.5..0.5, y 0..1), TEXCOORD1 = larghezza, altezza, fase, forza
Shader "Esplora/Purgatorio/Fiamma"
{
    Properties { _Giro ("Giro", Float) = 0 _Vuoto ("Vuoto", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 d : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 d : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o; float3 c = v.vertex.xyz, n = float3(0, 1, 0), k = c;
                Gira(c, n, k); c = k;
                float vuoto = 1;
                if (_Vuoto.y > 0.0) { float q = abs(frac((atan2(c.z, c.x) - _Vuoto.x) / 6.2831853 + 0.5) - 0.5) * 6.2831853; vuoto = smoothstep(_Vuoto.y * 0.82, _Vuoto.y, q); }
                float3 w = mul(unity_ObjectToWorld, float4(c, 1)).xyz;
                float al = v.d.y * (0.88 + 0.16 * sin(T_INF * 5.1 + v.d.z * 40)) * vuoto;
                o.pos = mul(UNITY_MATRIX_VP, float4(InPiedi(w, v.uv, float2(v.d.x * vuoto, al)), 1));
                o.uv = v.uv; o.color = v.color; o.d = float2(v.d.z, v.d.w * VisibileInFoschia(w));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float y = i.uv.y, x = i.uv.x * 2, t = T_INF, f = i.d.x * 13.7;
                float n = tex2D(_InfRumore, float2(x * 0.22 + f, y * 0.42 - t * 0.62)).r - 0.5;
                float m = tex2D(_InfRumore, float2(x * 0.50 - f, y * 0.85 - t * 1.15)).a;
                x += n * (0.25 + y * 1.5);
                float larg = 0.72 * sqrt(saturate(y * 5.5 + 0.10)) * pow(saturate(1 - y), 0.62);
                float a = saturate((larg - abs(x)) * 3.0) - m * (0.15 + y * 0.95) * 0.85;
                a = saturate(a * 1.9) * smoothstep(0, 0.05, y);
                float cuore = saturate(a * 1.5 - 0.35 - y * 0.55);
                float3 c = i.color.rgb * a * 1.15 + lerp(i.color.rgb, float3(1, 0.80, 0.46), 0.65) * cuore * 1.0;
                return fixed4(c * i.d.y, 1);
            }
            ENDCG
        }
    }
}
