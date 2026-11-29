Shader "Digital Twin/Stage Line"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _FadeRadius ("Grid Fade Radius", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _FadeRadius;

            struct StageVertex
            {
                float4 clip : SV_POSITION;
                float2 plane : TEXCOORD0;
            };

            StageVertex Vertex(float4 position : POSITION)
            {
                StageVertex output;
                output.clip = UnityObjectToClipPos(position);
                output.plane = position.xz;
                return output;
            }

            fixed4 Fragment(StageVertex input) : SV_Target
            {
                fixed4 color = _Color;
                if (_FadeRadius > 0)
                {
                    float radius = length(input.plane) / _FadeRadius;
                    color.a *= 1 - smoothstep(.44, .99, radius);
                }
                return color;
            }
            ENDCG
        }
    }
}
