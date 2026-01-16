Shader "Scanner/WorldScanning/Standard" {
	Properties {
		[Header(Surface)][Space(5)]
		_BaseMap                        ("Base Map", 2D) = "white" {}
		_BaseColor                      ("Base Color", Color) = (1, 1, 1, 1)
		_Smoothness                     ("Smoothness", Range(0, 1)) = 0
		_Metallic                       ("Metallic", Range(0, 1)) = 0
		[HDR]_Emission                  ("Emission", Color) = (0, 0, 0, 1)
		[Normal][NoScaleOffset]_BumpMap ("Normal Map", 2D) = "bump" {}
		[Header(Scan)][Space(5)]
		_LightSweepPos1     ("Sweep Position 1", Vector) = (0, 0, 0, 0)
		_LightSweepColor1   ("Sweep Color 1", Color) = (1, 1, 1, 1)
		_LightSweepPos2     ("Sweep Position 2", Vector) = (0, 0, 0, 0)
		_LightSweepColor2   ("Sweep Color 2", Color) = (1, 1, 1, 1)
		_LightSweepPos3     ("Sweep Position 3", Vector) = (0, 0, 0, 0)
		_LightSweepColor3   ("Sweep Color 3", Color) = (1, 1, 1, 1)
		_LightSweepPos4     ("Sweep Position 4", Vector) = (0, 0, 0, 0)
		_LightSweepColor4   ("Sweep Color 4", Color) = (1, 1, 1, 1)
		_LightSweepAmp      ("Sweep Amp", Range(0, 2)) = 1
		_LightSweepExp      ("Sweep Exp", Range(0, 32)) = 10
		_LightSweepInterval ("Sweep Interval", Range(0, 32)) = 20
		_LightSweepSpeed    ("Sweep Speed", Range(0, 16)) = 10
		_LightSweepAddColor ("Sweep Add Color", Color) = (0, 0, 0, 0)
		_FadeOutDistance    ("Fade Out Distance", Float) = 9
		_FadeInDistance     ("Fade In Distance", Float) = 8
		[Header(Debug)][Space(5)]
		[KeywordEnum(None, ScanColorOnly)] _Debug ("Debug View", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalRenderPipeline" "IgnoreProjector" = "True" }

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
		float4 _BaseMap_ST;
		half4 _BaseColor, _Emission;
		half _Metallic, _Smoothness;
		ENDHLSL

		Pass {
			Tags { "LightMode" = "UniversalForward" }

			HLSLPROGRAM
			#pragma target 3.0
			#pragma vertex SurfaceVertex
			#pragma fragment SurfaceFragment
			#pragma multi_compile ALS_DIRECTIONAL ALS_SPHERICAL
			#pragma multi_compile _ ALS_DISTANCE_FADE
			#pragma multi_compile _DEBUG_NONE _DEBUG_SCANCOLORONLY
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
			TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

			void SurfaceFunction (Varyings IN, out CustomSurfaceData surfaceData)
			{
				surfaceData = (CustomSurfaceData)0;
				float2 uv = TRANSFORM_TEX(IN.uv, _BaseMap);

				half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
				surfaceData.diffuse = baseColor.rgb;//ComputeDiffuseColor(baseColor.rgb, _Metallic);
				surfaceData.reflectance = ComputeFresnel0(baseColor.rgb, _Metallic, 0.25 * 0.16);
				surfaceData.ao = 1.0;
				surfaceData.perceptualRoughness = 1.0 - _Smoothness;
				surfaceData.normalWS = GetPerPixelNormalScaled(TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), uv, IN.normalWS, IN.tangentWS, 1.0);
				surfaceData.emission = _Emission.rgb;
				surfaceData.alpha = 1.0;
				surfaceData.positionWS = IN.positionWS;
			}
			////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
			half4 LightingFunction (CustomSurfaceData surfaceData, CustomLightingData lightingData)
			{
#if _DEBUG_SCANCOLORONLY
				return LightSweepColor(float4(surfaceData.positionWS, 1.0));
#endif

				half perceptualRoughness = max(surfaceData.perceptualRoughness, 0.089);
				half roughness = PerceptualRoughnessToRoughness(perceptualRoughness);

				half3 environmentReflection = lightingData.environmentReflections;
				environmentReflection *= EnvironmentBRDF(surfaceData.reflectance, roughness, lightingData.NdotV);

				half3 environmentLighting = lightingData.environmentLighting * surfaceData.diffuse;
				half3 diffuse = surfaceData.diffuse;

				half DV = DV_SmithJointGGX(lightingData.NdotH, lightingData.NdotL, lightingData.NdotV, roughness);

				half3 F = F_Schlick(surfaceData.reflectance, lightingData.LdotH);
				half3 specular = DV * F;
				half3 finalColor = (diffuse + specular) * lightingData.light.color * lightingData.NdotL;
				finalColor += environmentReflection + environmentLighting + surfaceData.emission;
				finalColor += LightSweepColor(float4(surfaceData.positionWS, 1.0)).rgb;
				return half4(finalColor * lightingData.light.shadowAttenuation, surfaceData.alpha);
			}
			ENDHLSL
		}
		UsePass "Universal Render Pipeline/Lit/ShadowCaster"
		UsePass "Universal Render Pipeline/Lit/DepthOnly"
		UsePass "Universal Render Pipeline/Lit/Meta"
	}
	FallBack Off
}