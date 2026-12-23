// Il cammino di Dante: un filo di luce posato a terra, con un chiarore che scorre verso il basso. uv.x = distanza percorsa, uv.y = -1..1
Shader "Esplora/Purgatorio/Sentiero"
{
    Properties { _Colore ("Colore", Color) = (1, 0.80, 0.42, 1) _Fatto ("Distanza già percorsa", Float) = 0 _Forza ("Forza", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Purgatorio.cginc"
            fixed4 _Colore; float _Fatto, _Forza;
            struct appdata { float4 vertex : POSITION; float3 lato : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float v : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o; float3 w = v.vertex.xyz; float d = distance(w, _WorldSpaceCameraPos);
                w += v.lato * v.uv.y * clamp(d * 0.0035, 0.075, 0.9);        // da lontano resta leggibile, da vicino è sottile
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.uv = v.uv; o.v = VisibileInFoschia(w) * lerp(0.45, 1.0, smoothstep(8, 60, d));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float b = 1 - abs(i.uv.y); b = b * b;
                float punti = smoothstep(0.30, 0.55, abs(frac(i.uv.x * 0.8) - 0.5) * 2);
                float onda = pow(saturate(sin(i.uv.x * 0.11 - T_INF * 1.4) * 0.5 + 0.5), 10);
                float fatto = i.uv.x < _Fatto ? 1.0 : 0.42;
                return fixed4(_Colore.rgb * b * (punti * fatto + onda * 0.9) * i.v * _Forza, 1);
            }
            ENDCG
        }
    }
}
