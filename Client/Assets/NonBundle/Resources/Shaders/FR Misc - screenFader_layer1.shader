Shader "FR Misc/ScreenFader_Layer1"
{
	Properties
	{
	}
	SubShader
	{
		Tags {"Queue"="Transparent +2" "IgnoreProjector"="True" "RenderType"="Transparent"}
		ZWrite Off
		ZTest Always
		Blend SrcAlpha OneMinusSrcAlpha
		ColorMaterial AmbientAndDiffuse

		BindChannels
		{
			Bind "Color", color
			Bind "Vertex", vertex
		}
		Pass
		{
			Lighting Off
		}
	}

}

