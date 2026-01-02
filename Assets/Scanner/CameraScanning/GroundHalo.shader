Shader "Scanner/CameraScanning/GroundHalo" {
	Properties {
		[Header(Standard)][Space(5)]
		_Color      ("Tint", Color) = (1, 1, 1, 1)
		_MainTex    ("Albedo", 2D) = "white" {}
		_BumpScale  ("Normal Scale", Float) = 1.0
		_BumpTex    ("Normal", 2D) = "bump" {}
		_Glossiness ("Smoothness", Range(0, 1)) = 0.5
		_Metallic   ("Metallic", Range(0, 1)) = 0
		[Header(GroundHalo)][Space(5)]
		_Center1    ("Center1", Vector) = (0, 0, 0, 0)
		_HaloColor1 ("Halo Color 1", Color) = (1, 1, 1, 1)
		_Center2    ("Center2", Vector) = (0, 0, 0, 0)
		_HaloColor2 ("Halo Color 2", Color) = (1, 1, 1, 1)
		_Center3    ("Center3", Vector) = (0, 0, 0, 0)
		_HaloColor3 ("Halo Color 3", Color) = (1, 1, 1, 1)
		_Radius     ("Radius", Float) = 0.5
		_HaloWidth  ("Halo Width", Float) = 2
		_HaloPower  ("Halo Power", Float) = 32
		_HaloSpeed  ("Halo Speed", Float) = 1
	}
	SubShader {
		Tags { "RenderType" = "Opaque" }
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTex, _BumpTex;
		half4 _Color, _Center1, _Center2, _Center3, _HaloColor1, _HaloColor2, _HaloColor3;
		float _Radius, _HaloWidth, _HaloPower, _HaloSpeed, _Glossiness, _Metallic, _BumpScale;

		struct Input
		{
			float2 uv_MainTex;
			float2 uv_BumpTex;
			float3 worldPos;
		};
		void CalcGroundHalo(half3 wldpos, half3 center, half speed, half3 color, out half3 emission)
		{
			float d = distance(center, wldpos);
			float t = _HaloWidth * abs(sin(_Time.y * speed));
			float rng = _Radius + t;

			if (d > _Radius && d < rng)
				emission = color * pow(d / rng, _HaloPower);
			else
				emission = 0;
		}
		void surf (Input IN, inout SurfaceOutputStandard o)
		{
			half3 emission1, emission2, emission3;
			CalcGroundHalo(IN.worldPos, _Center1.xyz, _HaloSpeed, _HaloColor1, emission1);
			CalcGroundHalo(IN.worldPos, _Center2.xyz, _HaloSpeed, _HaloColor2, emission2);
			CalcGroundHalo(IN.worldPos, _Center3.xyz, _HaloSpeed, _HaloColor3, emission3);

			o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color;
			o.Emission = emission1 + emission2 + emission3;
			o.Normal = UnpackScaleNormal(tex2D(_BumpTex, IN.uv_BumpTex), _BumpScale);
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
