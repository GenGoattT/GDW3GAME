Shader "Ultrakillstyle/UIAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FrameTex ("Spike Frame (Grey = Pulse Offset)", 2D) = "black" {}
        _WaveTex ("Wave Strip", 2D) = "white" {}
        _TargetHeight ("Target Height", Range(120, 1080)) = 270
        _Intensity ("Intensity", Range(0, 1)) = 0
        _Ornament ("Ornament", Range(0, 1)) = 0
        _Clock ("Clock", Float) = 0
        _ColorSteps ("Color Steps", Range(2, 64)) = 24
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

            sampler2D _FrameTex;
            sampler2D _WaveTex;
            float _TargetHeight;
            float _Intensity;
            float _Ornament;
            float _Clock;
            float _ColorSteps;
            float _ScanlineStrength;

            float spikes(float2 uv)
            {
                float4 frame = tex2Dlod(_FrameTex, float4(uv, 0.0, 0.0));
                float pulse = 0.75 + 0.25 * sin(_Clock * 2.0 + frame.r * 6.28);
                return frame.a > 0.0 ? 1.0 - (1.0 - frame.a) / max(_Intensity * pulse, 0.0001) : 0.0;
            }

            float waves(float2 uv)
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 toEdge = min(uv, 1.0 - uv);
                float edge = min(toEdge.x * aspect, toEdge.y);

                float2 p = uv - 0.5;
                p.x *= aspect;
                float angle = frac(atan2(p.x, p.y) / 6.2831853 + 1.0);
                float broad = tex2Dlod(_WaveTex, float4(angle * 18.0 + _Clock * 0.127324, 0.5, 0.0, 0.0)).a;
                float fine = tex2Dlod(_WaveTex, float4(angle * 31.0 - _Clock * 0.206901, 0.5, 0.0, 0.0)).a;
                float reach = _Intensity * (0.008 + 0.085 * (broad * 0.6 + fine * 0.4));
                return 1.0 - edge / max(reach, 0.0001);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                int2 lowPx;
                float2 uv = snapUv(i, _TargetHeight, lowPx);
                float body = saturate(_Ornament < 0.5 ? spikes(uv) : waves(uv));
                float alpha = saturate(body * 1.4) * 0.85 * i.color.a;
                float3 rgb = lerp(i.color.rgb, float3(1.0, 1.0, 1.0), body * body * 0.35);

                return ditherOut(rgb, alpha, lowPx, _ColorSteps, _ScanlineStrength);
            }
            ENDCG
        }
    }
}
