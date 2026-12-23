// Particelle (faville, pioggia, neve, fuoco che cade): morbide, con la foschia e una forza oltre il bianco per il bagliore finale.
Shader "Esplora/Purgatorio/Favilla"
{
    Properties { _Forza ("Forza", Float) = 1 _Copre ("Quanto copre", Range(0,1)) = 0 _Netta ("Bordo netto", Range(0,1)) = 0.3 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Purgatorio.cginc"
            float _Forza, _Copre, _Netta;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.uv = v.uv * 2 - 1; o.color = v.color;
                o.color.a *= VisibileInFoschia(w) * smoothstep(0.6, 3.0, distance(w, _WorldSpaceCameraPos));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float g = saturate(1 - dot(i.uv, i.uv)); g = lerp(g * g, smoothstep(0, 0.35, g), _Netta);
                float a = g * i.color.a;
                return fixed4(i.color.rgb * a * _Forza, a * _Copre);
            }
            ENDCG
        }
    }
}
