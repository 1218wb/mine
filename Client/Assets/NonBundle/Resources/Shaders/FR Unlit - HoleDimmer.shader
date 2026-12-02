// Upgrade NOTE: replaced 'mul(UNITY_MATRIX_MVP,*)' with 'UnityObjectToClipPos(*)'

Shader "FR Unlit/HoleDimmer" {
Properties {
	_TintColor ("Tint Color", Color) = (1,1,1,1)
	_MainTex ("Texture", 2D) = "white" {}
	_InvHoleH ("Inverse Hole Height", Float ) = 1
    _InvHoleW ("Inverse Hole Width", Float ) = 1
}

Category {
	Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
	Blend SrcAlpha OneMinusSrcAlpha
	//AlphaTest Greater .01
	ColorMask RGBA
	Cull Off Lighting Off ZWrite Off

	SubShader {
		Pass {
		
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_particles
			
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			fixed4 _TintColor;
			
			struct appdata_t {
				float4 vertex : POSITION;
				fixed4 color : COLOR;
				float2 texcoord : TEXCOORD0;
			};

			struct v2f {
				float4 vertex : SV_POSITION;
				fixed4 color : COLOR;
				float2 texcoord : TEXCOORD0;
			};
			
			float4 _MainTex_ST;
			float _InvHoleH;
			float _InvHoleW;

			v2f vert (appdata_t v)
			{
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.color = v.color * _TintColor;
				//필요없음//o.texcoord = TRANSFORM_TEX(v.texcoord,_MainTex);

				//
				// vertex는 dimmer quad좌표이다(hole텍스쳐용 vertex는 따로 없다)
				//

				// 클라이언트에서 넘겨준 dimmer크기에 대한 hole크기 비율을 이용하여 hole uv를 구한다.
				//o.texcoord = (v.texcoord - float2(0.5, 0.5)) *float2(_InvHoleW, _InvHoleH) + float2(0.5, 0.5);
				o.texcoord = TRANSFORM_TEX(v.texcoord,_MainTex);
				
				return o;
			}

			sampler2D_float _CameraDepthTexture;
			
			fixed4 frag (v2f i) : SV_Target
			{
				// hold 텍스쳐의 컬러값을 이용하여 구멍을 뚫는다. 
				return i.color * (1 - float4(0,0,0, tex2D(_MainTex, i.texcoord).r));
				
			}
			ENDCG 
		}
	}	
}
}
