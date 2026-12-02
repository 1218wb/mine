// soft clip용
Shader "Hidden/FR Light Sweep 1"
{
	Properties{
		_MainTex("Mask Tex", 2D) = "white" {}
		_LightTex0("Light Tex A", 2D) = "black" {}
		_LightTex1("Light Tex B", 2D) = "black" {}
		_SweepPos0("SweepPos0", Float) = 0
		_SweepPos1("SweepPos1", Float) = 0
	}

		Category{
			Tags { "Queue" = "Transparent+100" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
			Blend SrcAlpha One

			ColorMask RGBA
			Cull Off Lighting Off ZWrite Off
			//BindChannels {
			//	Bind "Color", color
			//	Bind "Vertex", vertex
			//	Bind "TexCoord", texcoord
			//}

		// ---- Fragment program cards
		SubShader {
			Pass {

				CGPROGRAM
				#pragma vertex vert
				#pragma fragment frag
				#pragma fragmentoption ARB_precision_hint_fastest
				#pragma multi_compile_particles

				#include "UnityCG.cginc"

				sampler2D _MainTex;
				sampler2D _LightTex0;
				sampler2D _LightTex1;
				float4 _ClipRange0 = float4(0.0, 0.0, 1.0, 1.0);
				float2 _ClipArgs0 = float2(1000.0, 1000.0);
				float _SweepPos0;
				float _SweepPos1;

				struct appdata_t {
					float4 vertex : POSITION;
					fixed4 color : COLOR;
					float2 texcoord : TEXCOORD0;
					float2 texcoord1 : TEXCOORD1;
				};

				struct v2f {
					float4 vertex : POSITION;
					fixed4 color : COLOR;
					float2 texcoord : TEXCOORD0;
					float2 worldPos : TEXCOORD1;
					float2 texcoord1 : TEXCOORD2;
				};

				//float4 _MainTex_ST;

				v2f vert(appdata_t v)
				{
					v2f o;
					o.vertex = UnityObjectToClipPos(v.vertex);
					o.color = v.color;
					o.texcoord = v.texcoord;
					o.texcoord1 = v.texcoord1;
					o.worldPos = v.vertex.xy * _ClipRange0.zw + _ClipRange0.xy;
					return o;
				}

				fixed4 frag(v2f i) : COLOR
				{
					// _MainTex R채널 - 첫번째 이미지
					// _MainTex G채널 - 두번째 이미지
					// _MainTex B채널 - 마스크

					fixed4 light0 = tex2D(_LightTex0, i.texcoord1 + float2(_SweepPos0, 0));
					fixed4 light1 = tex2D(_LightTex1, i.texcoord1 + float2(_SweepPos1, 0));
					fixed4 mask = tex2D(_MainTex, i.texcoord);

					fixed4 c = (light0 + light1) * mask;

					// Softness factor
					float2 factor = (float2(1.0, 1.0) - abs(i.worldPos)) * _ClipArgs0;
					c *= clamp(min(factor.x, factor.y), 0.0, 1.0);

					return c * i.color;
				}
				ENDCG
			}
		}

	}
}
