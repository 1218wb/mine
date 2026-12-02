/// <summary>
/// Name: ShaderGUIHelper
/// Descript: Shader Inspect GUI를 위한 helper utility
/// First Create: 2017/01/12
/// Auth: jhlee
/// 
/// </summary>
using System;
using UnityEngine;
using UnityEditor;

namespace FRTools.Editor
{
    public static class ShaderGUIHelper
    {
        public enum BlendMode
        {
            Opaque,
            Cutout,
            Transparent
        }

        public static void SetKeyword( MaterialEditor material, string keyword, bool state )
        {
            material.targets.ForEach( m => SetKeyword( (Material)m, keyword, state ) );
        }

        public static void SetKeyword( Material material, string keyword, bool state )
        {
            if ( state )
                material.EnableKeyword( keyword );
            else
                material.DisableKeyword( keyword );
        }

        public static bool IsKeywordEnable( MaterialEditor material, string keyword, out bool mixedValue )
        {
            bool keywordEnabled = ((Material)material.target).IsKeywordEnabled( keyword );

            bool result = false;
            mixedValue = false;
            material.targets.ForEach( m => 
            {
                if ( ((Material)m).IsKeywordEnabled( keyword ) != keywordEnabled )
                    result = true;
            } );
            mixedValue = result;

            return keywordEnabled;
        }

        public static void SetupMaterialWithBlendMode( MaterialEditor material, BlendMode blendMode )
        {
            material.targets.ForEach( m => SetupMaterialWithBlendMode( (Material)m, blendMode ) );
        }

        public static void SetupMaterialWithBlendMode( Material material,  BlendMode blendMode )
        {
            switch( blendMode )
            {
                case BlendMode.Opaque:
                    material.SetOverrideTag( Framework.Utils.ShaderDefinitions.BlendStateDef.RENDER_TYPE, "Opaque" );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.SRC_BLEND, (int)UnityEngine.Rendering.BlendMode.One );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.DST_BLEND, (int)UnityEngine.Rendering.BlendMode.Zero );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.ZWRITE, 1 );
                    material.SetFloat( Framework.Utils.ShaderDefinitions.BlendStateDef.MODE, (float)BlendMode.Opaque );
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
                    break;

                case BlendMode.Cutout:
                    material.SetOverrideTag( Framework.Utils.ShaderDefinitions.BlendStateDef.RENDER_TYPE, "TransparentCutout" );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.SRC_BLEND, (int)UnityEngine.Rendering.BlendMode.One );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.DST_BLEND, (int)UnityEngine.Rendering.BlendMode.Zero );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.ZWRITE, 1 );
                    material.SetFloat( Framework.Utils.ShaderDefinitions.BlendStateDef.MODE, (float)BlendMode.Cutout );
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                    break;

                case BlendMode.Transparent:
                    material.SetOverrideTag( Framework.Utils.ShaderDefinitions.BlendStateDef.RENDER_TYPE, "Transparent" );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.SRC_BLEND, (int)UnityEngine.Rendering.BlendMode.SrcAlpha );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.DST_BLEND, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha );
                    material.SetInt( Framework.Utils.ShaderDefinitions.BlendStateDef.ZWRITE, 0 );
                    material.SetFloat( Framework.Utils.ShaderDefinitions.BlendStateDef.MODE, (float)BlendMode.Transparent );
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    break;
            }
        }
    }
}
