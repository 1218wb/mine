/// <summary>
/// Name: ShaderDefinitions
/// Descript: Shader에서 사용하는 상수 값을 정의 함.
/// First Create: 2016/12/27
/// Auth: jhlee
/// 
/// </summary>
using System;

namespace Framework.Utils
{
    public static class ShaderDefinitions
    {
        public const string DIFFUSE_TEX = "_Diffuse";
        public const string METAL_MATCAP_TEX = "_MetalMatCap";
        public const string METAL_MATCAP_ADDITION_FACTOR = "_MetalMatCapAdditionFactor";
        public const string SKIN_MATCAP_TEX = "_SkinMatCap";
        public const string SKIN_MATCAP_BLEND_FACTOR = "_SkinMatCapBlendFactor";
        public const string MASK_TEX = "_Mask";
        public const string RIM_TEX = "_RimTex";
        public const string RIM_POWER = "_RimPower";
        public const string RIM_COLOR = "_RimColor";
        public const string EMISSION_TEX = "_Emissive";
        public const string SKY_COLOR = "_SkyColor";
        public const string GROUND_COLOR = "_GroundColor";
        public const string HEMISPHERE_COLOR_POWER = "_HemisphereColorPower";

        public const string MAIN_TEX = "_MainTex";
        public const string CUTOFF = "_Cutoff";
        public const string AMBIENT_BLEND = "_AmbientBlend";
        public const string LIGHTMAP_TEX = "_LightmapTex";
        public const string LIGHTMAP_POWER = "_LightmapPower";
        public const string SPLATMAP_TEX = "_SplatmapTex";
        public const string COMPOSITE_TEX1 = "_CompositeTex1";
        public const string COMPOSITE_TEX2 = "_CompositeTex2";
        public const string COMPOSITE_TEX3 = "_CompositeTex3";
        public const string COMPOSITE_TEX4 = "_CompositeTex4";

        public const string SHAKE_WAVE = "_Shake";
        public const string SHAKE_TIME = "_ShakeTime";
        public const string SHAKE_WIND_SPEED = "_ShakeWindspeed";
        public const string SHAKE_BENDING = "_ShakeBending";

        public static class ShaderFeatureDef
        {
            public const string USE_EMISSION = "_USE_EMISSION";
            public const string USE_SKIN_MATCAP = "_USE_SKIN_MATCAP";

            public const string MAT_DIFFUSE = "_MAT_DIFFUSE";
            public const string MAT_SPLATTING = "_MAT_SPLATTING";
            public const string SET_CUSTOM_LIGHTMAP = "_SET_CUSTOM_LIGHTMAP";
            public const string USE_LIGHTMAP = "_USE_LIGHTMAP";
            public const string MAT_ALPHA_TEST = "_MAT_ALPHA_TEST";
            public const string MAT_ALPHA_BLEND = "_MAT_ALPHA_BLEND";
            public const string USE_WIND_WAVE = "_USE_WIND_WAVE";
        }

        public static class BlendStateDef
        {
            public const string RENDER_TYPE = "RenderType";
            public const string SRC_BLEND = "_SrcBlend";
            public const string DST_BLEND = "_DstBlend";
            public const string ZWRITE = "_ZWrite";
            public const string MODE = "_Mode";
        }
    }
}
