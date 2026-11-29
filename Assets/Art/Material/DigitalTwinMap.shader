Shader "Digital Twin/City Basemap"
{
    Properties
    {
        _MainTex ("City basemap", 2D) = "black" {}
        _MapBounds ("West, south, width, depth", Vector) = (-2072, -1880, 4144, 3760)
        _OutsideColor ("Map boundary", Color) = (0.028, 0.056, 0.088, 1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }

        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MapBounds;
            fixed4 _OutsideColor;

            struct MapVertex
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            MapVertex Vertex(float4 position : POSITION)
            {
                MapVertex output;
                output.clip = UnityObjectToClipPos(position);
                float2 world = mul(unity_ObjectToWorld, position).xz;
                output.uv = (world - _MapBounds.xy) / _MapBounds.zw;
                return output;
            }

            fixed4 Fragment(MapVertex input) : SV_Target
            {
                float2 edge = min(input.uv, 1.0 - input.uv);
                float coverage = smoothstep(0.0, 0.018, min(edge.x, edge.y));
                return lerp(_OutsideColor, tex2D(_MainTex, input.uv), coverage);
            }
            ENDCG
        }
    }
}
