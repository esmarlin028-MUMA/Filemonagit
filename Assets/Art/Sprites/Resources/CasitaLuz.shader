Shader "Filomena/Luz de la casita"
{
    Properties
    {
        [PerRendererData] _MainTex ("Casita", 2D) = "white" {}
        [HideInInspector] _Feet ("Pies", Vector) = (-100,-100,0,0)
        [HideInInspector] _Foliage ("Follaje", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Feet;
                float _Foliage;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            float Pool(float2 p, float2 center, float2 radius)
            {
                float2 d = (p - center) / radius;
                float weight = saturate(1 - dot(d, d));
                return weight * weight;
            }

            // Ajustar el pigmento en sRGB conserva las diferencias entre las
            // sombras y las luces de cada color de la ilustración.
            float3 Palette(float3 c, float2 p)
            {
                float green = smoothstep(-0.08, 0.055, c.g - c.r) * smoothstep(0.07, 0.2, c.g - c.b);
                float wood = smoothstep(0.04, 0.19, c.r - c.g) * smoothstep(0.05, 0.17, c.g - c.b);
                float coral = smoothstep(0.10, 0.27, c.r - c.g) * smoothstep(-0.13, -0.02, c.b - c.g);
                float stove = step(799, p.x) * step(p.x, 1005) * step(213, p.y) * step(p.y, 410);
                float curtains = step(468, p.x) * step(p.x, 754) * step(p.y, 203);
                c *= float3(0.96, 1.015, 1.04);
                c += green * float3(-0.155, 0.045, 0.025);
                c += wood * float3(-0.02, 0.039, -0.028);
                c -= coral * (stove + curtains) * float3(-0.035, 0.06, 0.155);
                return saturate((c - 0.5) * 1.12 + 0.5);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Misma referencia que las huellas en HouseRoom, también en el follaje.
                float2 p = floor(float2(i.uv.x, 1 - i.uv.y) * float2(1536, 1024)) + 0.5;
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 c = LinearToSRGB(texel.rgb);
                // El marco de madera conserva su contorno. El margen se funde con la cámara.
                if ((p.x < 14 || p.x > 1521 || p.y < 30 || p.y > 936) &&
                    c.g < 0.19 && c.r > c.g + 0.09 && c.b > c.g + 0.018)
                    discard;
                // Entre las hojas se ve el jugador. Descartar el tono miel
                // del suelo y el borde crema de la alfombra en estas piezas.
                if (_Foliage > 0.5 && c.r > 0.55 && c.r > c.g + 0.015 && c.g > c.b + 0.095)
                    discard;

                float3 albedo = SRGBToLinear(Palette(c, p));
                float window = Pool(p, float2(607, 186), float2(430, 370));
                float lamp = Pool(p, float2(1240, 232), float2(175, 165));
                // Las dos hojas de la ventana proyectan luz en diagonal sobre la madera.
                float u = abs(p.x - 605 - 0.74 * (p.y - 400));
                float panes = smoothstep(3, 17, u) * (1 - smoothstep(105, 153, u));
                float sun = panes * smoothstep(381, 420, p.y) * (1 - smoothstep(508, 684, p.y));
                float shade = smoothstep(0.38, 1.0, length((p - float2(752, 442)) / float2(885, 677)));
                float3 light = float3(0.99, 0.99, 1.035) - shade * float3(0.215, 0.163, 0.08);
                light += window * float3(0.20, 0.19, 0.13) + lamp * float3(0.32, 0.175, 0.01);
                light += sun * float3(0.20, 0.185, 0.09);
                float3 lit = albedo * light + window * float3(0.009, 0.009, 0.005);
                lit += lamp * float3(0.046, 0.019, 0.002) + sun * float3(0.028, 0.023, 0.009);
                float shadow = Pool(p, _Feet.xy + float2(3, 4), float2(45, 13));
                lit *= 1 - shadow * float3(0.52, 0.55, 0.46);
                // Conservar el dibujo de la cortina y la lámpara en las luces altas.
                float3 highlights = max(0, lit - 0.82);
                lit -= highlights * highlights / (highlights + 0.27);
                return half4(saturate(lit), texel.a);
            }
            ENDHLSL
        }
    }
}
