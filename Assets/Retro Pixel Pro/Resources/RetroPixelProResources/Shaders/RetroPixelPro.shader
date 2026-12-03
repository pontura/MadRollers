
Shader "AlpacaSound/RetroPixelPro"
{
    // MadRollers: se agregó un efecto CRT (monitor de tubo de los 80s/90s).
    // Pasadas:
    //   0 = paleta + dither (original, sin cambios)
    //   1 = solo CRT (se usa en la copia final cuando la imagen está pixelada a baja resolución)
    //   2 = paleta + dither + CRT en una sola pasada (caso normal del juego, pixelSize 1)
    Properties
    {
        _MainTex ("Texture", 2D) = "" {}
        _Colormap ("Colormap", 3D) = "" {}
        _Palette ("Palette", 2D) = "" {}
        _BlueNoise ("BlueNoise", 2D) = "" {}
        _Opacity ("Opacity", Range(0.0, 1.0)) = 1.0
        _Dither ("Dither", Range(0.0, 1.0)) = 1.0
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    struct appdata
    {
        float4 vertex : POSITION;
        float2 uv : TEXCOORD0;
    };

    struct v2f
    {
        float2 uv : TEXCOORD0;
        float4 vertex : SV_POSITION;
    };

    v2f vert (appdata v)
    {
        v2f o;
        o.vertex = UnityObjectToClipPos(v.vertex);
        o.uv = v.uv;
        return o;
    }

    sampler2D _MainTex;
    sampler3D _Colormap;
    float4 _Colormap_TexelSize;
    sampler2D _Palette;
    sampler2D _BlueNoise;
    float4 _BlueNoise_TexelSize;
    fixed _Opacity;
    fixed _Dither;

    // ---- CRT ----
    float4 _CRTOutputSize;      // ancho, alto, 1/ancho, 1/alto de la imagen final
    float _CRTCurvature;        // abombado de la pantalla
    float _CRTScanlines;        // intensidad de las scanlines
    float _CRTScanlineCount;    // cantidad de líneas en pantalla (alineadas a píxeles reales)
    float _CRTMask;             // intensidad de la máscara de fósforo RGB
    float _CRTVignette;         // oscurecimiento de bordes
    float _CRTAberration;       // desfase de color en los bordes, en píxeles
    float _CRTBrightness;       // compensa el brillo (incluye el parpadeo, calculado en C#)
    float _CRTNoise;            // intensidad de la estática
    float _CRTNoiseSeed;        // cambia cada frame para animar la estática
    float _CRTBand;             // intensidad de la franja de interferencia (VHS)
    float _CRTBandPos;          // posición vertical de la franja (0..1), animada desde C#
    float _CRTBandWidth;        // alto de la franja
    float _CRTBandDistort;      // desplazamiento horizontal dentro de la franja, en píxeles

    // Hash sin sin(): estable en GPUs móviles (Dave Hoskins, "hash without sine").
    float Hash12(float2 p)
    {
        float3 p3 = frac(float3(p.xyx) * 0.1031);
        p3 += dot(p3, p3.yzx + 33.33);
        return frac((p3.x + p3.y) * p3.z);
    }

    // 1 dentro de la franja de interferencia, 0 fuera (con bordes suaves y vuelta continua).
    float CRTBandMask(float2 uv)
    {
        float d = abs(frac(uv.y - _CRTBandPos + 0.5) - 0.5);
        return (1.0 - smoothstep(0.0, _CRTBandWidth, d)) * step(0.0001, _CRTBand);
    }

    // Dentro de la franja, cada línea se corre un poco a los costados, como un VHS gastado.
    float2 CRTBandShift(float2 uv, float band)
    {
        float scanRow = floor(uv.y * _CRTOutputSize.y * 0.5);
        float jitter = Hash12(float2(scanRow, _CRTNoiseSeed)) - 0.5;
        uv.x += band * jitter * 2.0 * _CRTBandDistort * _CRTOutputSize.z;
        return uv;
    }

    // Paleta + dither original de Retro Pixel Pro (mismo código que antes).
    fixed4 ApplyPalette(fixed4 inputColor, float2 screenPos)
    {
        inputColor = saturate(inputColor);

        //
        // colormap lookup
        //
        int colorsteps = _Colormap_TexelSize.z;
        //fixed4 colorInColormap = tex3D(_Colormap, inputColor.rgb * ((colorsteps - 1.0) / colorsteps));
        fixed4 colorInColormap = tex3D(_Colormap, inputColor.rgb);

        //
        // dither
        //
        fixed random = tex2D(_BlueNoise, screenPos / _BlueNoise_TexelSize.z).r;
        random = saturate(random);

        if (Luminance(colorInColormap.r) > Luminance(colorInColormap.g))
        {
            // fix luminance banding problem
            random = 1 - random;
        }

        fixed paletteIndex;
        fixed blend = colorInColormap.b;
        float threshold = saturate((1 / _Dither) * (blend - 0.5 + (_Dither / 2)));

        if (random < threshold)
        {
            paletteIndex = colorInColormap.g;
        }
        else
        {
            paletteIndex = colorInColormap.r;
        }

        //
        // palette lookup
        //
        fixed4 result = tex2D(_Palette, fixed2(paletteIndex, 0));

        //
        // opacity
        //
        result = lerp(inputColor, result, _Opacity);

        return result;
    }

    // Pantalla abombada: las coordenadas se estiran hacia los bordes.
    float2 CRTWarp(float2 uv)
    {
        float2 cc = uv * 2.0 - 1.0;
        cc *= 1.0 + dot(cc, cc) * _CRTCurvature;
        return cc * 0.5 + 0.5;
    }

    // Lee la imagen con un leve desfase de rojo y azul que crece hacia los bordes.
    fixed4 SampleCRT(float2 uv)
    {
        // Sin "if": con aberración 0 las lecturas extra caen en el mismo píxel (casi gratis)
        // y se evitan problemas de gradientes dentro de ramas en algunos compiladores móviles.
        float2 dir = (uv - 0.5) * 2.0 * _CRTAberration * _CRTOutputSize.zw;
        fixed4 c = tex2D(_MainTex, uv);
        c.r = tex2D(_MainTex, uv + dir).r;
        c.b = tex2D(_MainTex, uv - dir).b;
        return c;
    }

    // Scanlines, máscara de fósforo, viñeta y bordes redondeados.
    fixed3 CRTPost(fixed3 col, float2 crtUV, float2 pixelPos, float band)
    {
        // franja VHS: un poco más clara
        col *= 1.0 + band * _CRTBand * 0.3;

        // scanlines (siguen la curvatura)
        float scan = 0.5 + 0.5 * cos(crtUV.y * _CRTScanlineCount * 6.2831853);
        col *= lerp(1.0, scan, _CRTScanlines);

        // máscara de fósforo: columnas R, G, B alternadas en píxeles reales
        float px = fmod(floor(pixelPos.x), 3.0);
        float3 mask = float3(step(px, 0.5), step(0.5, px) * step(px, 1.5), step(1.5, px));
        col *= lerp(float3(1.0, 1.0, 1.0), mask, _CRTMask);

        // viñeta (1 en el centro, oscurece hacia los bordes)
        float2 v = saturate(crtUV * (1.0 - crtUV));
        // max(...) evita pow(0, 0), que da NaN en algunos GPUs
        float vig = saturate(pow(max(v.x * v.y * 16.0, 1e-5), _CRTVignette * 0.5));

        // bordes redondeados: negro fuera del tubo
        float2 edge = smoothstep(0.0, 0.008, crtUV) * smoothstep(0.0, 0.008, 1.0 - crtUV);

        // estática animada (más fuerte dentro de la franja VHS)
        float noise = Hash12(pixelPos + _CRTNoiseSeed) - 0.5;
        col += noise * _CRTNoise * (1.0 + band * _CRTBand * 2.0);

        col *= vig * edge.x * edge.y * _CRTBrightness;
        return saturate(col);
    }

    fixed4 frag_palette (v2f i) : SV_Target
    {
        return ApplyPalette(tex2D(_MainTex, i.uv), i.vertex.xy);
    }

    fixed4 frag_crt (v2f i) : SV_Target
    {
        float2 uv = CRTWarp(i.uv);
        float band = CRTBandMask(uv);
        fixed4 c = SampleCRT(CRTBandShift(uv, band));
        c.rgb = CRTPost(c.rgb, uv, i.vertex.xy, band);
        return c;
    }

    fixed4 frag_palette_crt (v2f i) : SV_Target
    {
        float2 uv = CRTWarp(i.uv);
        float band = CRTBandMask(uv);
        fixed4 c = ApplyPalette(SampleCRT(CRTBandShift(uv, band)), i.vertex.xy);
        c.rgb = CRTPost(c.rgb, uv, i.vertex.xy, band);
        return c;
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off

        // 0: paleta (original)
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag_palette
            ENDCG
        }

        // 1: solo CRT
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag_crt
            ENDCG
        }

        // 2: paleta + CRT
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag_palette_crt
            ENDCG
        }
    }

}
