#ifndef ECHO_WAVE_INCLUDED
#define ECHO_WAVE_INCLUDED

// ---------------------------------------------------------------------------
//  ECHO RUNNER - calculo de la onda sonora
//  EchoWaveSystem.cs envia estas variables globales UNA sola vez por emision;
//  todo el movimiento y el desvanecimiento se resuelve aqui, en la GPU.
// ---------------------------------------------------------------------------
#define ECHO_MAX_WAVES 16

float4 _EchoWaves[ECHO_MAX_WAVES];   // xy = origen, z = instante de emision, w = radio maximo
float4 _EchoShape[ECHO_MAX_WAVES];   // x = velocidad, y = memoria (s), z = intensidad, w = grosor del frente
float4 _EchoColors[ECHO_MAX_WAVES];  // rgb = color de la onda
float4 _EchoAmbient;                 // rgb = color, a = revelado global (laboratorio, intro, derrota)
float  _EchoWaveCount;
float  _EchoClock;

// Afterglow : memoria luminosa que deja la onda despues de pasar por un punto
// Front     : frente de la onda (anillo brillante + ecos secundarios)
// WaveColor : color ponderado de todas las ondas que tocan el punto
void EchoReveal_float(float3 PositionWS, out float Afterglow, out float Front, out float3 WaveColor)
{
#if defined(SHADERGRAPH_PREVIEW)
    Afterglow = 0.85; Front = 0.0; WaveColor = float3(0.3, 0.92, 1.0);
#else
    float glow = _EchoAmbient.a;
    float front = 0.0;
    float3 col = _EchoAmbient.rgb * _EchoAmbient.a;
    float weight = _EchoAmbient.a;

    int count = (int)_EchoWaveCount;
    UNITY_LOOP
    for (int i = 0; i < ECHO_MAX_WAVES; i++)
    {
        if (i >= count) break;

        float4 wave = _EchoWaves[i];
        float4 shape = _EchoShape[i];

        // 1) distancia del pixel al origen de la onda
        float dist = distance(PositionWS.xy, wave.xy);
        // 2) alcance: se apaga suavemente al llegar al radio maximo
        float reach = smoothstep(0.0, 0.3, 1.0 - dist / max(wave.w, 0.001)) * shape.z;
        // 3) distancia del pixel al frente (positiva cuando la onda ya ha pasado)
        float behind = (_EchoClock - wave.z) * shape.x - dist;

        // 4) memoria: desde que el frente toca el punto se desvanece en shape.y segundos
        float age = behind / max(shape.x, 0.001);
        float fade = saturate(1.0 - age / max(shape.y, 0.001));
        float g = step(0.0, behind) * fade * fade * reach;

        // 5) frente: borde delantero nítido y un tren de anillos concéntricos que se apaga detrás
        float w = behind > 0.0 ? shape.w * 2.2 : shape.w * 0.45;
        float f = exp(-(behind * behind) / (w * w));
        float gap = 0.20 + shape.w * 0.65;
        float comb = 0.5 + 0.5 * cos(6.28318 * behind / gap);
        comb *= comb; comb *= comb; comb *= comb;
        f += step(gap * 0.5, behind) * comb * 0.85 * exp(-behind / (gap * 7.0));
        f *= reach;

        float k = g + f;
        col += _EchoColors[i].rgb * k;
        weight += k;
        glow = max(glow, g);
        front += f;
    }

    Afterglow = glow;
    Front = min(front, 1.5);
    WaveColor = col / max(weight, 0.0001);
#endif
}

void EchoReveal_half(half3 PositionWS, out half Afterglow, out half Front, out half3 WaveColor)
{
    float a, f; float3 c;
    EchoReveal_float(PositionWS, a, f, c);
    Afterglow = a; Front = f; WaveColor = c;
}
#endif
