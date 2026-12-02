Shader "Ultrakillstyle/UIBackdropGreek"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [NoScaleOffset] _SkyTex ("Sky", 2D) = "black" {}
        [NoScaleOffset] _RaysTex ("Sun Rays", 2D) = "black" {}
        [NoScaleOffset] _HaloTex ("Sun Halo", 2D) = "black" {}
        [NoScaleOffset] _CloudsTex ("Clouds", 2D) = "black" {}
        [NoScaleOffset] _SunTex ("Sun", 2D) = "black" {}
        [NoScaleOffset] _TempleTex ("Temple", 2D) = "black" {}
        [NoScaleOffset] _SeaTex ("Sea", 2D) = "black" {}
        [NoScaleOffset] _ShineTex ("Sea Shine", 2D) = "black" {}
        [NoScaleOffset] _GlintsTex ("Sea Glints", 2D) = "black" {}
        [NoScaleOffset] _PillarTex ("Pillar", 2D) = "black" {}
        [NoScaleOffset] _EmbersTex ("Embers", 2D) = "black" {}
        [NoScaleOffset] _ShadeTex ("Readability Shade", 2D) = "white" {}
        _GlowA ("Sunlight", Vector) = (1, 0.72, 0.3, 1)
        _GlowB ("Sunset", Vector) = (0.91, 0.33, 0.18, 1)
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
            sampler2D _RaysTex;
            sampler2D _HaloTex;
            sampler2D _CloudsTex;
            sampler2D _SunTex;
            sampler2D _TempleTex;
            sampler2D _SeaTex;
            sampler2D _ShineTex;
            sampler2D _GlintsTex;
            sampler2D _PillarTex;
            sampler2D _EmbersTex;

            static const float2 SUN = float2(0.734, 0.565);

            float3 sunlight(float2 p)
            {
                float2 toSun = p - float2(SUN.x * ART_ASPECT, SUN.y);
                float turn = _Clock * 0.03 / 22.0 * 6.2831853;
                float2 spun = float2(toSun.x * cos(turn) + toSun.y * sin(turn), toSun.y * cos(turn) - toSun.x * sin(turn));

                float rays = sampleLayer(_RaysTex, spun / 3.0 + 0.5).a;
                float halo = sampleLayer(_HaloTex, toSun / 3.0 + 0.5).a;
                return (_GlowA.rgb * rays * 0.2 + _GlowB.rgb * halo * 0.3) * _Power;
            }

            float glints(float2 p)
            {
                float row = floor(p.y * 90.0);
                float speed = 0.4 + 0.5 * frac(sin((row + 2.0) * 127.1) * 43758.5453);
                float2 glintUv = float2((p.x * 9.0 + _Clock * speed) / 64.0, (row + 0.5) / 23.0);
                return sampleLayer(_GlintsTex, glintUv).a;
            }

            float3 scene(float2 uv, float2 p)
            {
                float3 col = sampleLayer(_SkyTex, uv).rgb;
                col += sunlight(p);

                float4 clouds = sampleLayer(_CloudsTex, float2((p.x * 2.2 + _Clock * 0.03) / 16.0, uv.y));
                col = lerp(col, clouds.rgb, clouds.a * 0.35);

                col = over(col, sampleLayer(_SunTex, uv));
                col = over(col, sampleLayer(_TempleTex, uv));

                col = over(col, sampleLayer(_SeaTex, uv));
                col += _GlowB.rgb * glints(p) * sampleLayer(_ShineTex, uv).a / 2.5;

                col = over(col, sampleLayer(_PillarTex, uv));
                col += _GlowA.rgb * drift(_EmbersTex, p, 15.0, -0.8) * 0.6;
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
