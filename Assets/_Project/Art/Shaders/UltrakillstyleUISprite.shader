Shader "Ultrakillstyle/UISprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TargetHeight ("Target Height", Range(120, 1080)) = 270
        [Toggle] _Snap ("Snap To Pixel Grid", Float) = 1
        [Toggle] _HardEdge ("Hard Edge", Float) = 1
        [Toggle] _Carve ("Use Red Channel As Carve Order", Float) = 0
        _Progress ("Carve Progress", Range(0, 1)) = 1
        _Fill ("Radial Fill", Range(0, 1)) = 1
        _FillEdge ("Fill Edge Highlight", Range(0, 1)) = 0
        _Brightness ("Brightness", Range(0, 1)) = 1
        _Flash ("Flash", Range(0, 1)) = 0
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

            sampler2D _MainTex;
            float _TargetHeight;
            float _Snap;
            float _HardEdge;
            float _Carve;
            float _Progress;
            float _Fill;
            float _FillEdge;
            float _Brightness;
            float _Flash;
            float _ColorSteps;
            float _ScanlineStrength;

            fixed4 frag(v2f i) : SV_Target
            {
                int2 lowPx;
                float2 uv = lerp(i.uv, snapUv(i, _TargetHeight, lowPx), _Snap);
                float4 tex = tex2Dlod(_MainTex, float4(uv, 0.0, 0.0));
                float alpha = lerp(tex.a, step(0.5, tex.a), _HardEdge);

                if (_Carve > 0.5)
                {
                    clip(_Progress - tex.r - 0.001);
                    tex.rgb = 1.0;
                }

                float2 p = uv * 2.0 - 1.0;
                float angle = frac(atan2(p.x, p.y) / 6.2831853 + 1.0);
                if (_Fill < 1.0) clip(_Fill > 0.0 ? _Fill - angle : -1.0);
                float edge = step(_Fill - angle, 0.014) * step(_Fill, 0.995) * _FillEdge;

                float3 rgb = tex.rgb * i.color.rgb * _Brightness;
                rgb = lerp(rgb, float3(1.0, 1.0, 1.0), saturate(edge + _Flash));
                return ditherOut(rgb, alpha * i.color.a, lowPx, _ColorSteps, _ScanlineStrength);
            }
            ENDCG
        }
    }
}
