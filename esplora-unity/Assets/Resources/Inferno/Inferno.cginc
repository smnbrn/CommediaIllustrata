// Parti comuni agli shader dell'Inferno: luce che scende dalla bocca della voragine, foschia che cambia con la profondità,
// luci mobili (la lanterna dei poeti) e rotazione delle schiere attorno all'asse. I valori globali li scrive Atmosfera.cs.
#ifndef INFERNO_CG
#define INFERNO_CG
#include "UnityCG.cginc"

sampler2D _InfRumore;       // R fbm, G creste, B celle, A grana
sampler2D _InfAtmo;         // 128x2: riga bassa = colore della foschia, riga alta = luce d'ambiente, per profondità
float4 _InfParam;           // x densità della foschia, y quanto la camera è dentro, z profondità totale, w tempo
float4 _InfLuceP[4];        // luci mobili: posizione, raggio
float4 _InfLuceC[4];        // colore
float4 _InfLuna;            // direzione della luna
float4 _InfLunaC;           // colore della luna (fuori dalla voragine)
float4 _InfAlba;            // da dove viene l'alba
float4 _InfNotte;           // colore dell'orizzonte fuori

#define T_INF _InfParam.w

float3 ColoreAria(float y)
{
    float3 dentro = tex2Dlod(_InfAtmo, float4(saturate(-y / _InfParam.z), 0.25, 0, 0)).rgb;
    return lerp(dentro, _InfNotte.rgb, smoothstep(-5.0, 2.0, y));
}

float3 ConFoschia(float3 c, float3 wp)
{
    float d = distance(wp, _WorldSpaceCameraPos);
    float f = 1.0 - exp(-d * _InfParam.x);
    float3 aria = lerp(ColoreAria(wp.y), ColoreAria(_WorldSpaceCameraPos.y), 0.35);
    return lerp(c, aria, f);
}

float VisibileInFoschia(float3 wp) { return exp(-distance(wp, _WorldSpaceCameraPos) * _InfParam.x * 0.8); }

// la lanterna dei poeti e le poche luci che si spostano: si calcolano solo dove arrivano
float3 LuciMobili(float3 wp, float3 n)
{
    float3 l = 0;
    for (int i = 0; i < 4; i++)
    {
        float3 d = _InfLuceP[i].xyz - wp; float q = dot(d, d), r = _InfLuceP[i].w * _InfLuceP[i].w;
        UNITY_BRANCH if (q < r) { float a = 1.0 - q / r; l += _InfLuceC[i].rgb * a * a * (0.30 + 0.70 * saturate(dot(n, d * rsqrt(q + 0.0001)))); }
    }
    return l;
}

// come Illumina, ma solo per l'interno della voragine: niente luna né alba, l'ambiente arriva già dai vertici
float3 IlluminaDentro(float3 wp, float3 n, float ao, float3 amb)
{
    float2 v = wp.xz * (-0.7619 * rsqrt(dot(wp.xz, wp.xz) + 0.001));
    return amb * ((0.71 + 0.29 * n.y) * ao + 1.15 * saturate(dot(n, float3(v.x, 0.6476, v.y))) * (0.35 + 0.65 * ao)) + LuciMobili(wp, n);
}
float3 Ambiente(float y) { return tex2Dlod(_InfAtmo, float4(saturate(-y / _InfParam.z), 0.75, 0, 0)).rgb; }

// luce d'ambiente + luce che piove dall'alto verso le pareti (fuori: la luna) + luci mobili
float3 Illumina(float3 wp, float3 n, float ao)
{
    float fuori = smoothstep(-7.0, -0.5, wp.y);
    float3 amb = tex2Dlod(_InfAtmo, float4(saturate(-wp.y / _InfParam.z), 0.75, 0, 0)).rgb;
    float2 v = -normalize(wp.xz + 0.001);
    float3 chiave = normalize(lerp(float3(v.x, 0.85, v.y), _InfLuna.xyz, fuori));
    float3 cc = lerp(amb * 1.15, _InfLunaC.rgb, fuori);
    float3 am = lerp(amb, _InfLunaC.rgb * 0.42, fuori);
    float3 l = am * (0.42 + 0.58 * (n.y * 0.5 + 0.5)) * ao + cc * saturate(dot(n, chiave)) * (0.35 + 0.65 * ao);
    float alba = smoothstep(9.0, 24.0, wp.y); l = l * (1.0 - 0.55 * alba) + alba * saturate(dot(n, _InfAlba.xyz) * 0.75 + 0.30) * float3(2.3, 0.98, 0.42);     // le cime prendono la prima luce
    return l + LuciMobili(wp, n);
}

// ---- schiere che girano attorno all'asse della voragine; si diradano dove passano i due poeti
float _Giro;            // radianti al secondo
float4 _Vuoto;          // angolo del centro, mezza larghezza (radianti)

void Gira(inout float3 p, inout float3 n, inout float3 perno)
{
    if (abs(_Giro) < 0.00001) return;
    float s, c; sincos(_Giro * T_INF, s, c);
    p.xz = float2(p.x * c - p.z * s, p.x * s + p.z * c);
    n.xz = float2(n.x * c - n.z * s, n.x * s + n.z * c);
    perno.xz = float2(perno.x * c - perno.z * s, perno.x * s + perno.z * c);
    if (_Vuoto.y > 0.0)
    {
        float d = abs(frac((atan2(perno.z, perno.x) - _Vuoto.x) / 6.2831853 + 0.5) - 0.5) * 6.2831853;
        p = perno + (p - perno) * smoothstep(_Vuoto.y * 0.82, _Vuoto.y, d);
    }
}

// base di un cartello che guarda la camera restando in piedi
float3 InPiedi(float3 centro, float2 a, float2 lati)
{
    float3 v = _WorldSpaceCameraPos - centro; v.y = 0; v = normalize(v + float3(0.0001, 0, 0));
    return centro + float3(v.z, 0, -v.x) * a.x * lati.x + float3(0, 1, 0) * a.y * lati.y;
}
#endif
