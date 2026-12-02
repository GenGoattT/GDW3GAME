Shader "Ultrakillstyle/UIBackdropNorse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _SkyTex ("Sky", 2D) = "black" {}
        [NoScaleOffset] _StarsTex ("Stars", 2D) = "black" {}
        [NoScaleOffset] _CurtainTex ("Aurora Curtain", 2D) = "black" {}
        [NoScaleOffset] _FarTex ("Far Mountains", 2D) = "black" {}
        [NoScaleOffset] _NearTex ("Near Mountains", 2D) = "black" {}
        [NoScaleOffset] _StonesTex ("Standing Stones", 2D) = "black" {}
        [NoScaleOffset] _SnowLargeTex ("Large Snow", 2D) = "black" {}
        [NoScaleOffset] _SnowSmallTex ("Small Snow", 2D) = "black" {}
        [NoScaleOffset] _ShadeTex ("Readability Shade", 2D) = "white" {}
        _GlowA ("Low Aurora", Vector) = (0.2, 0.9, 0.65, 1)
        _GlowB ("High Aurora", Vector) = (0.6, 0.25, 0.9, 1)
        _TargetHeight ("Target Height", Range(120, 1080)) = 270
        _Fade ("Fade", Range(0, 1)) = 1
        _Power ("Light Power", Range(0, 3)) = 1
        _Clock ("Clock", Float) = 0
        _ColorSteps ("Color Steps", Range(2, 64)) = 14
        _ScanlineStrength ("Scanline Strength", Range(0, 1)) = 0.15

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UltrakillstyleUI.cginc"

            sampler2D _ShadeTex;
            float4 _GlowA;
            float4 _GlowB;
            float _TargetHeight;
            float _Fade;
            float _Power;
            float _Clock;
            float _ColorSteps;
            float _ScanlineStrength;

            float4 sampleLayer(sampler2D layer, float2 uv)
            {
                return tex2Dlod(layer, float4(uv, 0.0, 0.0));
            }

            float3 over(float3 below, float4 layer)
            {
                return lerp(below, layer.rgb, layer.a);
            }

            float drift(sampler2D tile, float2 p, float scale, float fall)
            {
                float2 q = p * scale;
                q.y += _Clock * fall;
                q.x += sin(_Clock * 0.6 + floor(q.y) * 1.7) * 0.25;
                return sampleLayer(tile, q / 32.0).a;
            }

            sampler2D _SkyTex;
            sampler2D _StarsTex;
            sampler2D _CurtainTex;
            sampler2D _FarTex;
            sampler2D _NearTex;
            sampler2D _StonesTex;
            sampler2D _SnowLargeTex;
            sampler2D _SnowSmallTex;

            float3 aurora(float2 p)
            {
                float3 light = 0.0;

                for (int k = 0; k < 3; k++)
                {
                    float base = 0.52 + k * 0.12;
                    base += 0.06 * sin(p.x * 2.1 + k * 2.3 + _Clock * 0.16);
                    base += 0.025 * sin(p.x * 5.3 - _Clock * 0.25);

                    float fold = p.x * 36.0 + sin(p.x * 6.0 + _Clock * 0.5 + k) * 3.0;
                    float2 curtainUv = float2(fold / 6.2831853, (p.y - base + 0.1) / 0.75);
                    float curtain = sampleLayer(_CurtainTex, curtainUv).a;
                    light += lerp(_GlowA.rgb, _GlowB.rgb, k * 0.5) * curtain;
                }

                return light * 0.32 * _Power;
            }

            float3 scene(float2 uv, float2 p)
            {
                float3 col = sampleLayer(_SkyTex, uv).rgb;

                float4 stars = sampleLayer(_StarsTex, uv);
                col += stars.a * (0.5 + 0.5 * sin(_Clock * 2.0 + stars.r * 6.28)) * 0.45;

                col += aurora(p);

                col = over(col, sampleLayer(_FarTex, uv));
                col = over(col, sampleLayer(_NearTex, uv));
                col = over(col, sampleLayer(_StonesTex, uv));

                col += drift(_SnowLargeTex, p, 13.0, 1.1) * 0.45;
                col += drift(_SnowSmallTex, p, 26.0, 1.5) * 0.25;
                return col;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                int2 lowPx;
                float2 uv = coverUv(snapUv(i, _TargetHeight, lowPx));
                float threshold = bayer4(lowPx);
                clip(_Fade * i.color.a - threshold - 0.001);

                float2 p = float2(uv.x * ART_ASPECT, uv.y);
                float3 col = scene(uv, p) * sampleLayer(_ShadeTex, uv).r;
                return retroFinish(col, threshold, lowPx, _ColorSteps, _ScanlineStrength);
            }
            ENDCG
        }
    }
}
