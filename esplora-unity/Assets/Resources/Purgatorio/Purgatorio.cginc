// Parti comuni agli shader del Purgatorio: sole e luna che girano con l'ora del viaggio, aria che sfuma nel cielo vero.
// Ha le stesse funzioni di Inferno.cginc (Illumina, ConFoschia, LuciMobili, Gira, InPiedi): gli shader delle figure valgono per tutti e due i regni.
// I valori globali li scrive Giorno.cs.
#ifndef INFERNO_CG
#define INFERNO_CG
#include "UnityCG.cginc"

sampler2D _InfRumore;       // R fbm, G creste, B celle, A grana
float4 _InfParam;           // x densità dell'aria, y quanto è notte, z altezza del monte, w tempo
float4 _InfLuceP[4], _InfLuceC[4];      // luci mobili: posizione e raggio, colore
float4 _PurSole, _PurSoleC;             // direzione e colore dell'astro che illumina (sole, o luna di notte)
float4 _PurAlto, _PurBasso, _PurVampa;  // cielo allo zenit, all'orizzonte, e attorno al sole; w di _PurVampa = larghezza
float4 _PurAmb, _PurRimb;               // luce del cielo e luce rimandata da mare e roccia
float4 _PurFumo;                        // fumo della terza cornice: quota, spessore, densità

#define T_INF _InfParam.w

// il colore del cielo in una direzione: lo usano la volta, il mare e la foschia, così l'orizzonte non ha cuciture
float3 Cielo(float3 d)
{
    float h = saturate(d.y); float3 c = lerp(_PurBasso.rgb, _PurAlto.rgb, 1 - pow(1 - h, 3.2));
    float s = saturate(dot(normalize(float3(d.x, d.y * 1.5, d.z)), _PurSole.xyz) * 0.5 + 0.5);
    return c + _PurVampa.rgb * (pow(s, _PurVampa.w) * exp(-h * 3.0) + 0.55 * pow(s, _PurVampa.w * 7));
}
float3 ColoreAria(float y) { return _PurBasso.rgb; }
// il fumo degli iracondi: uno strato orizzontale, conta solo il pezzo di sguardo che ci passa dentro (vale anche per il cielo)
static const float3 FUMO = float3(0.060, 0.053, 0.050);
float QuantoFumo(float3 wp)
{
    if (_PurFumo.z <= 0.0001) return 0;
    float a = _WorldSpaceCameraPos.y, h = _PurFumo.y * 1.3, lo = min(a, wp.y), hi = max(a, wp.y);
    float dentro = max(0, min(hi, _PurFumo.x + h) - max(lo, _PurFumo.x - h)) + 0.01 * step(abs(a - _PurFumo.x), h);
    return 1 - exp(-distance(wp, _WorldSpaceCameraPos) * dentro / (hi - lo + 0.01) * _PurFumo.z);
}
float SoloAria(float3 wp) { return 1 - exp(-distance(wp, _WorldSpaceCameraPos) * _InfParam.x); }
float QuantaAria(float3 wp)
{
    return 1 - (1 - SoloAria(wp)) * (1 - QuantoFumo(wp));
}
float3 AriaVerso(float3 wp) { float3 d = normalize(wp - _WorldSpaceCameraPos); float s = QuantoFumo(wp), a = SoloAria(wp) * (1 - s); return lerp(Cielo(float3(d.x, max(d.y, 0) * 0.5, d.z)), FUMO, s / (s + a + 0.0001)); }
float3 ConFoschia(float3 c, float3 wp) { return lerp(c, AriaVerso(wp), QuantaAria(wp)); }
float VisibileInFoschia(float3 wp) { return 1 - QuantaAria(wp); }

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
// il monte copre il sole? orizzonte = tangente dell'altezza della parete verso l'asse
float SoleLibero(float3 wp, float orizzonte)
{
    float2 f = wp.xz * rsqrt(dot(wp.xz, wp.xz) + 0.01); float dietro = -dot(f, _PurSole.xz);
    return smoothstep(-0.10, 0.12, _PurSole.y - max(dietro, 0) * orizzonte);
}
float3 Ambiente(float y) { return _PurAmb.rgb; }
float3 IlluminaCon(float3 wp, float3 n, float ao, float libero)
{
    return lerp(_PurRimb.rgb, _PurAmb.rgb, n.y * 0.5 + 0.5) * ao + _PurSoleC.rgb * saturate(dot(n, _PurSole.xyz)) * libero * (0.4 + 0.6 * ao) + LuciMobili(wp, n);
}
// per le figure: stanno sulle cornici, la parete è alle loro spalle
float3 Illumina(float3 wp, float3 n, float ao) { return IlluminaCon(wp, n, ao, wp.y < 148 ? SoleLibero(wp, 1.5) : 1); }
float3 IlluminaDentro(float3 wp, float3 n, float ao, float3 amb) { return Illumina(wp, n, ao); }

float _Giro; float4 _Vuoto;
void Gira(inout float3 p, inout float3 n, inout float3 perno)
{
    if (abs(_Giro) < 0.00001) return;
    float s, c; sincos(_Giro * T_INF, s, c);
    p.xz = float2(p.x * c - p.z * s, p.x * s + p.z * c); n.xz = float2(n.x * c - n.z * s, n.x * s + n.z * c); perno.xz = float2(perno.x * c - perno.z * s, perno.x * s + perno.z * c);
    if (_Vuoto.y > 0.0) { float d = abs(frac((atan2(perno.z, perno.x) - _Vuoto.x) / 6.2831853 + 0.5) - 0.5) * 6.2831853; p = perno + (p - perno) * smoothstep(_Vuoto.y * 0.82, _Vuoto.y, d); }
}
float3 InPiedi(float3 centro, float2 a, float2 lati)
{
    float3 v = _WorldSpaceCameraPos - centro; v.y = 0; v = normalize(v + float3(0.0001, 0, 0));
    return centro + float3(v.z, 0, -v.x) * a.x * lati.x + float3(0, 1, 0) * a.y * lati.y;
}
#endif
