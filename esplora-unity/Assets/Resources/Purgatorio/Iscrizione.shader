// Le parole incise sulla porta: «di colore oscuro», con un riflesso di brace che va e viene.
Shader "Esplora/Purgatorio/Iscrizione"
{
    Properties { _MainTex ("Lettere (alfa)", 2D) = "white" {} _Brace ("Brace", Color) = (1, 0.42, 0.12, 1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"
            sampler2D _MainTex; fixed4 _Brace;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; };
            v2f vert (float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.wp = mul(unity_ObjectToWorld, v).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1)); o.uv = uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a, n = tex2D(_InfRumore, float2(i.uv.x * 1.3 + T_INF * 0.03, i.uv.y * 0.3 - T_INF * 0.05)).r;
                float3 c = lerp(float3(0.05, 0.03, 0.025), _Brace.rgb * 1.25, saturate(0.55 + n * 0.8)) * VisibileInFoschia(i.wp);
                return fixed4(c * a, a);
            }
            ENDCG
        }
    }
}
