Shader "Lox/LevelBackground"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _VignetteStart ("Vignette Start", Range(0, 1)) = 0.35
        _VignetteStrength ("Vignette Strength", Range(0, 1)) = 0.75
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }

        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _VignetteStart;
            float _VignetteStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 screenUv : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.screenUv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);

                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float2 centered = i.screenUv - 0.5;
                centered.x *= aspect;
                float cornerRadius = length(float2(0.5 * aspect, 0.5));
                float radius = length(centered) / max(cornerRadius, 0.0001);
                float vignette = smoothstep(_VignetteStart, 1.0, radius) * _VignetteStrength;
                col.rgb *= (1.0 - vignette);

                return col;
            }
            ENDCG
        }
    }
}
