// Modelli con la loro texture (Caronte, Cerbero, Lucifero, castello, sarcofagi...): stessa luce e stessa foschia della voragine.
// Se il modello è unito in un lotto, COLOR porta la luce dei fuochi vicini (divisa per 4); altrimenti si usa _LuceLocale.
Shader "Esplora/Purgatorio/Modello"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Tint ("Tinta", Color) = (1,1,1,1) _Cutoff ("Soglia alfa", Range(0,1)) = 0.5
                 _LuceLocale ("Luce dei fuochi vicini", Color) = (0,0,0,0) _UsaColore ("Luce nei vertici", Float) = 0 _Contro ("Controluce", Color) = (0.3,0.3,0.3,1)
                 _Forza ("Forza della luce", Float) = 1.3 _Giro ("Giro", Float) = 0 _Vuoto ("Vuoto", Vector) = (0,0,0,0) _Brina ("Brina", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Purgatorio.cginc"

            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Tint, _LuceLocale, _Contro; float _Cutoff, _UsaColore, _Forza, _Brina;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 perno : TEXCOORD1; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; float3 luce : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o; float3 p = v.vertex.xyz, n = v.normal, k = v.perno.xyz;
                Gira(p, n, k);
                o.wp = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.wp, 1));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(n);
                o.luce = _LuceLocale.rgb * 4 + v.color.rgb * 4 * _UsaColore;
                return o;
            }

            fixed4 frag (v2f i, fixed faccia : VFACE) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Tint;
                clip(c.a - _Cutoff);
                float3 n = normalize(i.n) * (faccia > 0 ? 1 : -1);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 a = lerp(c.rgb, float3(0.55, 0.68, 0.78), _Brina * saturate(n.y * 0.7 + 0.35 + (tex2D(_InfRumore, i.wp.xz * 0.35 + i.wp.y * 0.2).r - 0.5)));
                float3 l = Illumina(i.wp, n, 1) * _Forza + i.luce * (0.65 + 0.35 * dot(n, float3(0, -0.4, 0)));
                float r = pow(1 - saturate(dot(n, v)), 3);
                float3 o = a * l + r * _Contro.rgb * (0.35 + 0.5 * i.luce + ColoreAria(i.wp.y));
                return fixed4(ConFoschia(o, i.wp), 1);
            }
            ENDCG
        }
    }
}
