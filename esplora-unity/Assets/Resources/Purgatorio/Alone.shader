// Bagliori e banchi di nebbia: quadrati morbidi rivolti alla camera, in una sola mesh.
// TEXCOORD1 = larghezza, altezza, fase, genere (0 = bagliore che si somma, 1 = nebbia che copre)
Shader "Esplora/Purgatorio/Alone"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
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
                v2f o; float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 r = UNITY_MATRIX_V[0].xyz, u = lerp(UNITY_MATRIX_V[1].xyz, float3(0, 1, 0), v.d.w * 0.8);
                float dist = distance(w, _WorldSpaceCameraPos), vicino = smoothstep(v.d.x * 0.25, v.d.x * 1.1, dist);     // non si entra dentro un cartello
                float3 p = w + r * v.uv.x * v.d.x + u * v.uv.y * v.d.y + r * v.d.w * sin(T_INF * 0.07 + v.d.z * 20) * v.d.x * 0.25;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1)); o.uv = v.uv * 2; o.color = v.color;
                float tr = 0.86 + 0.28 * (tex2Dlod(_InfRumore, float4(T_INF * 0.21, v.d.z, 0, 0)).r - 0.5) * 2;
                o.color.a *= vicino * VisibileInFoschia(w) * lerp(tr, 1, v.d.w); o.d = v.d.zw;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float r = dot(i.uv, i.uv), g = saturate(1 - r); g = g * g;
                if (i.d.y > 0.5)
                {
                    float2 q = i.uv * float2(0.30, 0.16) + i.d.x * 7.3;
                    float n = tex2D(_InfRumore, q + float2(T_INF * 0.010, 0)).r * tex2D(_InfRumore, q * 1.9 - float2(T_INF * 0.013, 0.2)).r * 2.1;
                    float a = g * saturate(n * 1.6 - 0.28) * i.color.a;
                    return fixed4(i.color.rgb * a, a);
                }
                return fixed4(i.color.rgb * i.color.a * (g * 0.75 + g * g * g * 0.6), 0);
            }
            ENDCG
        }
    }
}
