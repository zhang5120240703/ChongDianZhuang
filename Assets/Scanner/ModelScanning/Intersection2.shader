Shader "Scanner/ModelScanning/Intersection2" {
	Properties {
		[Header(Basic)][Space(5)]
		[HDR]_TintColor ("Tint", Color) = (0, 2, 2, 1)
		_MainTex        ("Pattern", 2D) = "white" {}
		_TextureScroll  ("Texture Scroll", Vector) = (0, 0, 0, 0)
		_RimPower       ("Rim Power", Range(1, 10)) = 3
		_RimIntensity   ("Rim Intensity", Range(0, 1)) = 1
		_Opacity        ("Opacity", Range(0.0, 0.2)) = 0.03

		[Header(Grayscale)][Space(5)]
		[Toggle(GRAYSCALE)]_GRAYSCALE ("Grayscale", Float) = 0
		_GrayScaleLevel               ("Level", Range(0, 1)) = 0
		_GrayScaleBrightness          ("Brightness", Range(0, 2)) = 1

		[Header(Wave)][Space(5)]
		[Toggle(WAVECOLOR)]_WAVECOLOR ("Wave Color", Float) = 0
		_CollisionPos   ("Collision", Vector) = (0, 0, 0, 0)
		_WaveScale      ("Wave Scale", Range(0, 1)) = 0
		_WaveColor      ("Wave Color", Color) = (0, 1, 0, 1)

		[Header(Distortion)][Space(5)]
		_BumpTex        ("Bump", 2D) = "bump" {}
		_BumpUvScroll   ("Bump Uv Scroll", Vector) = (0, 0, 0, 0)
		_BumpIntensity  ("Bump Intensity", Range(1, 16)) = 1

		[Header(Intersection)][Space(5)]
		_IntersectionMax        ("Intersection Max", Range(0.1, 2)) = 1
		_IntersectionIntenstiy  ("Intersection Intensity", Range(0, 1)) = 1
		[HDR]_IntersectionColor ("Intersection Color", Color) = (1, 1, 1, 1)
	}
	SubShader {
		Tags { "Queue" = "Transparent-1" "RenderType" = "Transparent" }
		Blend Off ZWrite Off
//		Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.0
			#pragma shader_feature WAVECOLOR
			#pragma shader_feature GRAYSCALE
			#include "UnityCG.cginc"

			#define COMPUTESCREENPOS ComputeNonStereoScreenPos

			sampler2D _CameraDepthTexture, _MainTex, _BumpTex, _Global_GrabTex;
			half4 _TintColor, _IntersectionColor, _TextureScroll, _BumpUvScroll, _WaveColor;
			half _IntersectionMax, _IntersectionIntenstiy, _Opacity, _RimPower, _RimIntensity, _WaveScale, _BumpIntensity;
			float4 _MainTex_ST, _BumpTex_ST, _Global_GrabTex_TexelSize, _CollisionPos;
			half _GrayScaleLevel, _GrayScaleBrightness;

			struct v2f
			{
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
				float4 scrpos : TEXCOORD1;
				float fresnel : TEXCOORD2;
				float3 wldpos : TEXCOORD3;
				float2 uv2 : TEXCOORD4;
			};
			v2f vert (appdata_base v)
			{
				float4 wp = mul(unity_ObjectToWorld, v.vertex);
				float3 vdir = normalize(ObjSpaceViewDir(v.vertex));

				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
				o.uv2 = TRANSFORM_TEX(v.texcoord, _BumpTex);
				o.scrpos = COMPUTESCREENPOS(o.pos);
				o.scrpos.z = lerp(o.pos.w, mul(UNITY_MATRIX_V, wp).z, unity_OrthoParams.w);
				o.fresnel = 1.0 - saturate(dot(vdir, v.normal));
				o.wldpos = mul(unity_ObjectToWorld, v.vertex);
				return o;
			}
			half4 frag (v2f i) : SV_Target
			{
				// ripple wave distortion
				float2 scruv = i.scrpos.xy / i.scrpos.w;
				float d = distance(i.wldpos, _CollisionPos.xyz);
				half o2r = pow(1.0 - _WaveScale, 1.0 / 2.2) * 0.8;
				half w = 0.2 * _WaveScale;
				float pr = smoothstep(o2r, o2r + w, d) * (1.0 - smoothstep(o2r + w, o2r + 2.0 * w, d));
				float wave = pr * sin(d * 50.0) * 30.0 * _WaveScale;

				// bump wave distortion
				float3 bump = UnpackNormal(tex2D(_BumpTex, i.uv2 + _BumpUvScroll.xy * _Time.x));
				scruv += _Global_GrabTex_TexelSize.xy * bump.xy * _BumpIntensity;

				half3 scrcol = tex2D(_Global_GrabTex, scruv + _Global_GrabTex_TexelSize.xy * wave).rgb;

#if GRAYSCALE
				half gs = dot(scrcol * _GrayScaleBrightness, half3(0.3, 0.59, 0.11));
				scrcol = lerp(scrcol, gs.xxx, _GrayScaleLevel);
#endif

				// depth intersection
				float sceneZ = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.scrpos));
				float perpectiveZ = LinearEyeDepth(sceneZ);
#if defined(UNITY_REVERSED_Z)
				sceneZ = 1 - sceneZ;
#endif
				float orthoZ = sceneZ * (_ProjectionParams.y - _ProjectionParams.z) - _ProjectionParams.y;
				sceneZ = lerp(perpectiveZ, orthoZ, unity_OrthoParams.w);
				float dist = saturate(sqrt(pow(sceneZ - i.scrpos.z, 1)));

				half mask = max(0, sign(_IntersectionMax - dist));
				mask *= 1.0 - dist / _IntersectionMax;
				mask *= _IntersectionIntenstiy;

				half4 c = tex2D(_MainTex, i.uv + _TextureScroll.xy * _Time.x);
				c *= _TintColor * (1.0 - mask);

				//c += c * _IntersectionColor * mask;   // make intersection color stronger.
				c.rgb = lerp(c.rgb, _IntersectionColor.rgb, mask);
				//c += saturate(wave) * _TintColor;

				float fsl = pow(i.fresnel, _RimPower) * _RimIntensity + _Opacity;  // fresnel

				c.rgb = (fsl + mask) * (c.rgb - scrcol) + scrcol;

#if WAVECOLOR
				c.rgb += _WaveColor * wave;
#endif
				return c;
			}
			ENDCG
		}
	}
	FallBack "Unlit/Color"
}
