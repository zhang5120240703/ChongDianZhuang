Shader "Scanner/WorldScanning/Transparency Textured" {
	Properties {
		[Header(Surface)][Space(5)]
		_BaseMap            ("Base Map", 2D) = "white" {}
		_BaseColor          ("Base Color", Color) = (1, 1, 1, 1)
		[Header(Scan)][Space(5)]
		_LightSweepPos1     ("Sweep Position 1", Vector) = (0, 0, 0, 0)
		_LightSweepColor1   ("Sweep Color 1", Color) = (1, 1, 1, 1)
		_LightSweepPos2     ("Sweep Position 2", Vector) = (0, 0, 0, 0)
		_LightSweepColor2   ("Sweep Color 2", Color) = (1, 1, 1, 1)
		_LightSweepPos3     ("Sweep Position 3", Vector) = (0, 0, 0, 0)
		_LightSweepColor3   ("Sweep Color 3", Color) = (1, 1, 1, 1)
		_LightSweepPos4     ("Sweep Position 4", Vector) = (0, 0, 0, 0)
		_LightSweepColor4   ("Sweep Color 4", Color) = (1, 1, 1, 1)
		_LightSweepAmp      ("Sweep Amp", Float) = 1
		_LightSweepExp      ("Sweep Exp", Float) = 10
		_LightSweepInterval ("Sweep Interval", Float) = 20
		_LightSweepSpeed    ("Sweep Speed", Float) = 10
		_LightSweepAddColor ("Sweep Add Color", Color) = (0, 0, 0, 0)
		_FadeOutDistance    ("Fade Out Distance", Float) = 9
		_FadeInDistance     ("Fade In Distance", Float) = 8
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalRenderPipeline" "IgnoreProjector" = "True" "RenderType" = "Transparent" "Queue" = "Transparent" }
		ZWrite Off Blend SrcAlpha OneMinusSrcAlpha

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
		float4 _BaseMap_ST, _BaseColor;
		ENDHLSL

		Pass {
			Tags { "LightMode" = "UniversalForward" }

			HLSLPROGRAM
			#pragma target 3.0
			#pragma vertex SurfaceVertex
			#pragma fragment SurfaceFragment
			#pragma multi_compile ALS_DIRECTIONAL ALS_SPHERICAL
			#pragma multi_compile _ ALS_DISTANCE_FADE
			#pragma multi_compile ALS_POS1 ALS_POS2 ALS_POS3 ALS_POS4
			#include "Utils.cginc"

			// -------------------------------------
			// Universal Render Pipeline keywords
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
			#pragma multi_compile _ _SHADOWS_SOFT
			#pragma multi_compile _ DIRLIGHTMAP_COMBINED
			#pragma multi_compile _ LIGHTMAP_ON

			TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

			void SurfaceFunction (Varyings IN, out CustomSurfaceData surfaceData)
			{
				surfaceData = (CustomSurfaceData)0;
				float2 uv = TRANSFORM_TEX(IN.uv, _BaseMap);

				half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
				surfaceData.diffuse = baseColor.rgb;
				surfaceData.alpha = baseColor.a;
				surfaceData.positionWS = IN.positionWS;
			}
			////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
			half4 LightingFunction (CustomSurfaceData surfaceData, CustomLightingData lightingData)
			{
				float4 sonar = LightSweepColor(float4(surfaceData.positionWS, 1.0));
				half3 c = surfaceData.diffuse.rgb * _LightSweepAmp;
				return half4(c, sonar.a);
			}
			ENDHLSL
		}
		UsePass "Universal Render Pipeline/Lit/ShadowCaster"
		UsePass "Universal Render Pipeline/Lit/DepthOnly"
		UsePass "Universal Render Pipeline/Lit/Meta"
	}
	FallBack Off
}