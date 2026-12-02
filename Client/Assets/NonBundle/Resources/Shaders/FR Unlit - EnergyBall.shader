// Upgrade NOTE: replaced 'mul(UNITY_MATRIX_MVP,*)' with 'UnityObjectToClipPos(*)'

Shader "FR Unlit/EnergyBall" {
	Properties {
		_Color ("Color", Color) = (1,1,1,1)
		_MainTex ("Main Texture", 2D) = "white" {}
		_MainXSpeed ("Main X Speed", Range (-10.0, 10.0)) = 0
		_MainYSpeed ("Main Y Speed", Range (-10.0, 10.0)) = 0
		_SubTex ("Sub Texture", 2D) = "white" {}
		_SubXSpeed ("Sub X Speed", Range (-10.0, 10.0)) = 0.1
		_SubYSpeed ("Sub Y Speed", Range (-10.0, 10.0)) = 0.1
		_EffectTex ("Effect Texture", 2D) = "black" {}
		_SmokeTex ("Smoke Texture", 2D) = "black" {}
		_EnergyValue ("Energy Value", Range (0.0, 1.0)) = 0
		//_BallHeight ("Ball Height", Range (0.0, 10.0)) = 1.0
	}

	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Pass {
			Blend SrcAlpha OneMinusSrcAlpha
			Cull Back
			Lighting Off


			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			fixed4 _Color;
			sampler2D _MainTex;
			float4 _MainTex_ST;
			fixed _MainXSpeed;
			fixed _MainYSpeed;
			sampler2D _SubTex;
			float4 _SubTex_ST;
			fixed _SubXSpeed;
			fixed _SubYSpeed;
			sampler2D _EffectTex;
			float4 _EffectTex_ST;
			sampler2D _SmokeTex;
			float4 _SmokeTex_ST;
			fixed _EnergyValue;
			//fixed _BallHeight;

			struct vertexInput {
				float4 vertex : POSITION;
				float2 texcoord : TEXCOORD0;
			};

			struct fragmentInput {
				float4 pos : POSITION;
				half2 maincoord : TEXCOORD0;
				half2 subcoord : TEXCOORD1;
				half curHeight : TEXCOORD2;
				half smokeHeight : TEXCOORD3;
			};

			fragmentInput vert(vertexInput v)
			{
				fragmentInput o;
				o.pos = UnityObjectToClipPos (v.vertex);

				half node = _Time.y;

				o.maincoord = TRANSFORM_TEX(v.texcoord, _MainTex);
				o.maincoord += half2(_MainXSpeed, _MainYSpeed) * node;

				o.subcoord = TRANSFORM_TEX(v.texcoord, _SubTex);
				o.subcoord += half2(_SubXSpeed, _SubYSpeed) * node;

				//이렇게 계산이 되어야하지만 불 필요한 연산이다. 현재 Ball의 크기는 1로 고정되었기 때문에 미리 계산된 값으로 적용
				//o.smokeHeight = (_EnergyValue * _BallHeight) - (_BallHeight * 0.5f);
				o.smokeHeight = _EnergyValue - 0.5f;

				o.curHeight = v.vertex.y;

				return o;
			}

			fixed4 frag(fragmentInput i) : COLOR
			{
				if(i.curHeight > i.smokeHeight)
				{
					fixed4 _temp = tex2D(_SmokeTex, i.maincoord) + tex2D(_SmokeTex, i.subcoord);
					_temp.a = 0.6f;
					return _temp;
				}

				fixed4 col = _Color * tex2D(_MainTex, i.maincoord);
				col.rgb *= tex2D(_SubTex, i.subcoord).rgb;
				col.rgb += tex2D(_EffectTex, i.maincoord).rgb * clamp(abs(_SinTime.w), 0.2f, 0.9f);

				return col;
			}

			ENDCG
		}
	}
	Fallback "Mobile/VertexLit"
}
