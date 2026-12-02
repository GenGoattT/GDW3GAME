#ifndef ULTRAKILLSTYLE_UI_INCLUDED
#define ULTRAKILLSTYLE_UI_INCLUDED

struct appdata
{
    float4 vertex : POSITION;
    float4 color : COLOR;
    float2 uv : TEXCOORD0;
};

struct v2f
{
    float4 pos : SV_POSITION;
    fixed4 color : COLOR;
    float2 uv : TEXCOORD0;
    float4 screen : TEXCOORD1;
};

v2f vert(appdata v)
{
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.color = v.color;
    o.uv = v.uv;
    o.screen = ComputeScreenPos(o.pos);
    return o;
}

float bayer4(int2 p)
{
    p = p & 3;
    int v = ((p.x ^ p.y) & 1) * 8 + (p.y & 1) * 4 + (((p.x ^ p.y) >> 1) & 1) * 2 + ((p.y >> 1) & 1);
    return (v + 0.5) / 16.0;
}

float2 snapUv(v2f i, float targetHeight, out int2 lowPx)
{
    float2 screenPx = (i.screen.xy / i.screen.w) * _ScreenParams.xy;
    float cell = max(1.0, _ScreenParams.y / targetHeight);
    float2 cellIndex = floor(screenPx / cell);
    lowPx = int2(cellIndex);

    float2 offset = (cellIndex + 0.5) * cell - screenPx;
    float flipY = ddy(screenPx.y) < 0.0 ? -1.0 : 1.0;
    return i.uv + ddx(i.uv) * offset.x + ddy(i.uv) * offset.y * flipY;
}

fixed4 ditherOut(float3 rgb, float alpha, int2 lowPx, float colorSteps, float scanlines)
{
    clip(alpha - bayer4(lowPx) - 0.001);

    float steps = max(2.0, colorSteps);
    rgb = floor(saturate(rgb) * (steps - 1.0) + 0.5) / (steps - 1.0);
    rgb *= 1.0 - scanlines * (lowPx.y & 1);
    return fixed4(rgb, 1.0);
}

static const float ART_ASPECT = 16.0 / 9.0;

float2 coverUv(float2 uv)
{
    float ratio = (_ScreenParams.x / _ScreenParams.y) / ART_ASPECT;
    float2 scale = ratio > 1.0 ? float2(1.0, 1.0 / ratio) : float2(ratio, 1.0);
    return (uv - 0.5) * scale + 0.5;
}

fixed4 retroFinish(float3 col, float threshold, int2 lowPx, float colorSteps, float scanlines)
{
    float steps = max(2.0, colorSteps) - 1.0;
    col = saturate(floor(saturate(col) * steps + threshold) / steps);
    col *= 1.0 - scanlines * (lowPx.y & 1);

    #ifndef UNITY_COLORSPACE_GAMMA
    col = GammaToLinearSpace(col);
    #endif

    return fixed4(col, 1.0);
}

#endif
