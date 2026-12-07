Shader "UI/Tutorial Multi Callout Gradient"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GradientTex ("Callout Gradient", 2D) = "white" {}
        _GradientWidth ("Gradient Width", Float) = 64
        _DimWeight ("Dim Weight", Range(0, 1)) = 1
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGBA

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                float4 worldPosition : TEXCOORD2;
            };

            sampler2D _MainTex;
            sampler2D _GradientTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _CalloutRects[64];
            int _CalloutCount;
            float _GradientWidth;
            float _DimWeight;

            v2f vert(appdata_t input)
            {
                v2f output;
                output.worldPosition = input.vertex;
                output.localPosition = input.vertex.xy;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.texcoord = input.texcoord;
                output.color = input.color * _Color;
                return output;
            }

            float GradientAxis(float coordinate, float center, float halfSize)
            {
                float delta = coordinate - center;
                float outside = abs(delta) - halfSize;
                if (outside <= 0) return 0.5;
                float t = saturate(outside / max(_GradientWidth, 0.0001));
                return delta >= 0
                    ? lerp(0.75, 1.0, t)
                    : lerp(0.25, 0.0, t);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.texcoord) * input.color;
                float calloutAlpha = 1.0;
                [unroll]
                for (int i = 0; i < 64; i++)
                {
                    if (i >= _CalloutCount) break;
                    float4 rect = _CalloutRects[i];
                    float2 gradientUv = float2(
                        GradientAxis(input.localPosition.x, rect.x, rect.z),
                        GradientAxis(input.localPosition.y, rect.y, rect.w));
                    float lightMask = LinearToGammaSpaceExact(tex2D(_GradientTex, gradientUv).r);
                    calloutAlpha = min(calloutAlpha, 1.0 - lightMask);
                }
                color.a *= calloutAlpha * saturate(_DimWeight);

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
