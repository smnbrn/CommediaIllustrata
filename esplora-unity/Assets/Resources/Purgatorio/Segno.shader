// Segnaposto di un luogo: un punto di luce con un anello sottile, sempre rivolto alla camera e mai più piccolo di pochi pixel.
Shader "Esplora/Purgatorio/Segno"
{
    Properties { _Colore ("Colore", Color) = (1,0.85,0.5,1) _Scelto ("Scelto", Range(0,1)) = 0 _Lato ("Lato", Float) = 1 _Visto ("Visto", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Purgatorio.cginc"
            fixed4 _Colore; float _Scelto, _Lato, _Visto;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o; float3 c = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float d = distance(c, _WorldSpaceCameraPos), s = _Lato * clamp(d * 0.028, 0.55, 5.0) * (1 + _Scelto * 0.7);
                float2 a = uv * 2 - 1;
                o.pos = mul(UNITY_MATRIX_VP, float4(c + (UNITY_MATRIX_V[0].xyz * a.x + UNITY_MATRIX_V[1].xyz * a.y) * s * 0.5, 1)); o.uv = a;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv), p = 0.5 + 0.5 * sin(T_INF * 2.2);
                float punto = smoothstep(0.26, 0.17, r), an = smoothstep(0.07, 0.02, abs(r - lerp(0.52, 0.60 + 0.10 * p, _Scelto)));
                float al = saturate(1 - r); al = al * al * al;
                float k = saturate(punto + an * lerp(0.55, 1, _Scelto));
                float3 c = lerp(_Colore.rgb, float3(1, 0.97, 0.9), punto * 0.7);
                return fixed4((c * k * 1.25 + _Colore.rgb * al * (0.5 + _Scelto * 0.6)) * _Visto, k * 0.85 * _Visto);
            }
            ENDCG
        }
    }
}
