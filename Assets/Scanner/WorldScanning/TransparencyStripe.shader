Shader "Scanner/WorldScanning/Transparency Stripe" {
	Properties {
		[Header(Surface)][Space(5)]
		_BaseMap                        ("Base Map", 2D) = "white" {}
		_BaseColor                      ("Base Color", Color) = (1, 1, 1, 1)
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
		_LightSweepAmp      ("Light Sweep Amp", Float) = 1
		_LightSweepExp      ("Light Sweep Exp", Float) = 10
		_LightSweepInterval ("Light Sweep Interval", Float) = 20
		_LightSweepSpeed    ("Light Sweep Speed", Float) = 10
		_LightSweepAddColor ("Light Sweep Add Color", Color) = (0, 0, 0, 0)
		_FadeOutDistance    ("Fade Out Distance", Float) = 9
		_FadeInDistance     ("Fade In Distance", Float) = 8
		[Header(Stripe)][Space(5)]
		_StripeTex     ("Stripe", 2D) = "white" {}
		_StripeColor   ("Stripe Color", Color) = (1, 0.8, 0, 1)
		_StripeWidth   ("Stripe Width", Float) = 0.1
		_StripeDensity ("Stripe Density", Float) = 5
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalRenderPipeline" "IgnoreProjector" = "True" "RenderType" = "Transparent" "Queue" = "Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha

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
			TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
			sampler2D _StripeTex;
			float4 _StripeColor;
			float _StripeWidth, _StripeDensity;

			void SurfaceFunction (Varyings IN, out CustomSurfaceData surfaceData)
			{
				surfaceData = (CustomSurfaceData)0;
				float2 uv = TRANSFORM_TEX(IN.uv, _BaseMap);

				half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
				surfaceData.diffuse = baseColor.rgb;
				surfaceData.normalWS = GetPerPixelNormalScaled(TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), uv, IN.normalWS, IN.tangentWS, 1.0);
				surfaceData.alpha = baseColor.a;
				surfaceData.positionWS = IN.positionWS;
			}
			////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
			half4 LightingFunction (CustomSurfaceData surfaceData, CustomLightingData lightingData)
			{
				half3 tc = surfaceData.diffuse.rgb * _LightSweepAmp;
				float4 sonar = LightSweepColor(float4(surfaceData.positionWS, 1.0));

				half3 stripeUvw = surfaceData.positionWS * _StripeDensity;
				float stripex = tex2D(_StripeTex, float2(stripeUvw.x, 1.0 - _StripeWidth)).x;
				float stripey = tex2D(_StripeTex, float2(stripeUvw.y, 1.0 - _StripeWidth)).x;
				float stripez = tex2D(_StripeTex, float2(stripeUvw.z, 1.0 - _StripeWidth)).x;
				float checker = stripex * stripey * stripez;
				half3 rgb = lerp(tc, _StripeColor.rgb, sonar.a) * lightingData.light.color * lightingData.NdotL;
				half a = lerp(surfaceData.alpha, 1.0 - checker, sonar.a);
				return half4(rgb * lightingData.light.shadowAttenuation, a);
			}
			ENDHLSL
		}
		UsePass "Universal Render Pipeline/Lit/ShadowCaster"
		UsePass "Universal Render Pipeline/Lit/DepthOnly"
		UsePass "Universal Render Pipeline/Lit/Meta"
	}
	FallBack Off
}