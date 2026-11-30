Shader "Custom/Mirror"
{
    Properties
    {
        _ReflectionTex ("Reflection Tex", 2D) = "black" {}
        _Tint ("Tint", Color) = (0.75, 0.85, 0.95, 0.4)
        _FadeStart ("Fade Start", Float) = 15
        _FadeEnd ("Fade End", Float) = 50
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _ReflectionTex;
            fixed4 _Tint;
            float _FadeStart;
            float _FadeEnd;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float dist : TEXCOORD1;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screenPos = ComputeScreenPos(o.pos);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.dist = distance(worldPos, _WorldSpaceCameraPos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screenPos.xy / i.screenPos.w;
                uv.x = 1.0 - uv.x;   // 镜像相机左右翻转了画面，采样时翻回来对齐
                fixed4 refl = tex2D(_ReflectionTex, uv);
                fixed4 col = refl * _Tint;
                float fade = saturate((i.dist - _FadeStart) / (_FadeEnd - _FadeStart));
                col.a = _Tint.a * (1.0 - fade);
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}