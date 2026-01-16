#ifndef UTILS_INCLUDED
#define UTILS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/BSDF.hlsl"

struct Attributes
{
	float4 positionOS  : POSITION;
	float3 normalOS    : NORMAL;
	float4 tangentOS   : TANGENT;
	float2 uv          : TEXCOORD0;
#if LIGHTMAP_ON
	float2 uvLightmap  : TEXCOORD1;
#endif
	UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
	float2 uv          : TEXCOORD0;
#if LIGHTMAP_ON
	float2 uvLightmap  : TEXCOORD1;
#endif
	float3 positionWS  : TEXCOORD2;
	half3  normalWS    : TEXCOORD3;
	half4 tangentWS    : TEXCOORD4;
	float4 positionCS  : SV_POSITION;
};

struct CustomSurfaceData
{
	half3 diffuse;              // diffuse color. should be black for metals.
	half3 reflectance;          // reflectance color at normal indicence. It's monochromatic for dieletrics.
	half3 normalWS;             // normal in world space
	half  ao;                   // ambient occlusion
	half  perceptualRoughness;  // perceptual roughness. roughness = perceptualRoughness * perceptualRoughness;
	half3 emission;             // emissive color
	half  alpha;                // 0 for transparent materials, 1.0 for opaque.
	float3 positionWS;          // world position
};

struct CustomLightingData
{
	Light light;
	half3 environmentLighting;
	half3 environmentReflections;
	half3 halfDirectionWS;
	half3 viewDirectionWS;
	half3 reflectionDirectionWS;
	half3 normalWS;
	half NdotL;
	half NdotV;
	half NdotH;
	half LdotH;
};

void SurfaceFunction (Varyings IN, out CustomSurfaceData surfaceData);
half4 LightingFunction (CustomSurfaceData surfaceData, CustomLightingData lightingData);

half3 GetPerPixelNormalScaled (TEXTURE2D_PARAM(normalMap, sampler_NormalMap), float2 uv, half3 normal, half4 tangent, half scale)
{
	half3 bitangent = cross(normal, tangent.xyz) * tangent.w;
	half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(normalMap, sampler_NormalMap, uv), scale);
	return normalize(mul(normalTS, half3x3(tangent.xyz, bitangent, normal)));
}

// defined in latest URP, Computes the world space view direction (pointing towards the viewer).
#if SHADER_LIBRARY_VERSION_MAJOR < 9
float3 GetWorldSpaceViewDir (float3 positionWS)
{
	if (unity_OrthoParams.w == 0)
	{
		// Perspective
		return _WorldSpaceCameraPos - positionWS;
	}
	else
	{
		// Orthographic
		float4x4 viewMat = GetWorldToViewMatrix();
		return viewMat[2].xyz;
	}
}
#endif

half3 EnvironmentBRDF (half3 f0, half roughness, half NdotV)
{
	half fresnelTerm = Pow4(1.0 - NdotV);
	half3 grazingTerm = saturate((1.0 - roughness) + f0);

	half surfaceReduction = 1.0 / (roughness * roughness + 1.0);
	return lerp(f0, grazingTerm, fresnelTerm) * surfaceReduction;
}

Varyings SurfaceVertex (Attributes IN)
{
	VertexPositionInputs vertexInput = GetVertexPositionInputs(IN.positionOS.xyz);
	VertexNormalInputs vertexNormalInput = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

	Varyings OUT;
	OUT.uv = IN.uv;
#if LIGHTMAP_ON
	OUT.uvLightmap = IN.uvLightmap.xy * unity_LightmapST.xy + unity_LightmapST.zw;
#endif
	OUT.positionWS = vertexInput.positionWS;
	OUT.normalWS = vertexNormalInput.normalWS;
	OUT.tangentWS = float4(vertexNormalInput.tangentWS, IN.tangentOS.w * GetOddNegativeScale());
	OUT.positionCS = vertexInput.positionCS;
	return OUT;
}

half4 SurfaceFragment (Varyings IN) : SV_Target
{
	CustomSurfaceData surfaceData;
	SurfaceFunction(IN, surfaceData);

	half3 viewDirectionWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
	half3 reflectionDirectionWS = reflect(-viewDirectionWS, surfaceData.normalWS);

	// shadowCoord is position in shadow light space
	float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
	Light light = GetMainLight(shadowCoord);

	CustomLightingData lightingData;
	lightingData.light = light;
	lightingData.environmentLighting = SAMPLE_GI(IN.uvLightmap, SampleSH(surfaceData.normalWS), surfaceData.normalWS) * surfaceData.ao;
	lightingData.environmentReflections = GlossyEnvironmentReflection(reflectionDirectionWS, surfaceData.perceptualRoughness, surfaceData.ao);
	lightingData.halfDirectionWS = normalize(light.direction + viewDirectionWS);
	lightingData.viewDirectionWS = viewDirectionWS;
	lightingData.reflectionDirectionWS = reflectionDirectionWS;
	lightingData.normalWS = surfaceData.normalWS;
	lightingData.NdotL = saturate(dot(surfaceData.normalWS, lightingData.light.direction));
	lightingData.NdotV = saturate(dot(surfaceData.normalWS, lightingData.viewDirectionWS)) + HALF_MIN;
	lightingData.NdotH = saturate(dot(surfaceData.normalWS, lightingData.halfDirectionWS));
	lightingData.LdotH = saturate(dot(lightingData.light.direction, lightingData.halfDirectionWS));
	return LightingFunction(surfaceData, lightingData);
}

//////////////////////////////////////////////////////////////////////////////////////////
float4 _LightSweepPos1, _LightSweepPos2, _LightSweepPos3, _LightSweepPos4;
float4 _LightSweepColor1, _LightSweepColor2, _LightSweepColor3, _LightSweepColor4, _LightSweepAddColor;
float  _LightSweepAmp, _LightSweepExp, _LightSweepInterval, _LightSweepSpeed;
float _FadeOutDistance, _FadeInDistance;

float4 CalcSweepColor (float4 wldpos, float4 center, float4 color, float4 addColor)
{
	float w = 0;
#if ALS_SPHERICAL
	w = length(wldpos - center);
#elif ALS_DIRECTIONAL
	w = dot(wldpos, center);
#endif

	w -= _Time.y * _LightSweepSpeed;
	w /= _LightSweepInterval;
	w = w - floor(w);

	float p = _LightSweepExp;
	w = (pow(abs(w), p) + pow(abs(1.0 - w), p * 4.0)) * 0.5;
	w *= _LightSweepAmp;

	float fade = 1.0;
#if ALS_DISTANCE_FADE
	float dist = length(wldpos - center);
	fade = smoothstep(_FadeOutDistance, _FadeInDistance, dist);
#endif

	color.rgb *= color.a;
	return (color * w + addColor) * fade;
}
float4 LightSweepColor (in float4 v)
{
	float4 sweepColor1 = CalcSweepColor(v, _LightSweepPos1, _LightSweepColor1, _LightSweepAddColor);
	float4 sweepColor2 = CalcSweepColor(v, _LightSweepPos2, _LightSweepColor2, _LightSweepAddColor);
	float4 sweepColor3 = CalcSweepColor(v, _LightSweepPos3, _LightSweepColor3, _LightSweepAddColor);
	float4 sweepColor4 = CalcSweepColor(v, _LightSweepPos4, _LightSweepColor4, _LightSweepAddColor);

	float4 c = 0;
#if ALS_POS1
	c = sweepColor1;
#elif ALS_POS2
	c = sweepColor1 + sweepColor2;
#elif ALS_POS3
	c = sweepColor1 + sweepColor2 + sweepColor3;
#elif ALS_POS4
	c = sweepColor1 + sweepColor2 + sweepColor3 + sweepColor4;
#endif
	return c;
}

#endif