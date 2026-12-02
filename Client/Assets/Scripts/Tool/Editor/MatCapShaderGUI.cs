/// <summary>
/// Name: MatCapShaderGUI
/// Descript: MatCapShader를 위한 Inspect GUI script
/// First Create: 2016/12/27
/// Auth: jhlee
/// 
/// </summary>
using System;
using UnityEngine;
using UnityEditor;

public class MatCapShaderGUI : ShaderGUI
{
    private const string SHADER_MATCAP_DIFFUSE_RIM = "FR Model/CH_MatCap_Diffuse_Rim";

    private static class Styles
    {
        public static GUIContent diffuseGui = new GUIContent( "Diffuse" );
        public static GUIContent maskmapGui = new GUIContent( "Mask Map" );
        public static GUIContent emissionGui = new GUIContent( "Emission" );
        public static GUIContent metalMatcapGui = new GUIContent("Metal MatCap Map", "Metal 재질을 부분에 적용될 Specular 정보를 가진 MatCap texture 설정");
        public static GUIContent skinMatcapGui = new GUIContent("Skin MapCap Map", "Skin 부분에 적용될 Ambient Light 정보를 가진 MatCap texture 설정");
        public static GUIContent rimmapGui = new GUIContent("Rim Map", "Rim Light 정보를 담고 있는 Rim texture 설정");
        public static readonly string useEmission = "Use Emission";
        public static readonly string metalMatcapAddFactor = "Metal Matcap Additional Factor";
        public static readonly string useSkinMatcap = "Use Skin Matcap";
        public static readonly string skinMatcapBlendFactor = "Skin MatCap Blend Factor";
        public static readonly string rimLightPower = "Rim Light Power";
        public static readonly string skyColor = "Sky Color";
        public static readonly string groundColor = "Ground Color";
    }

    private MaterialEditor _materialEditor;

    private MaterialProperty _diffuseTex = null;
    private MaterialProperty _metalMatCapTex = null;
    private MaterialProperty _metalMatCapAdditionFactor = null;
    private MaterialProperty _skinMatCapTex = null;
    private MaterialProperty _skinMatCapBlendFactor = null;
    private MaterialProperty _maskTex = null;
    private MaterialProperty _rimTex = null;
    private MaterialProperty _rimPower = null;
    private MaterialProperty _rimColor = null;
    private MaterialProperty _emissiveTex = null;
    private MaterialProperty _skyColor = null;
    private MaterialProperty _GroundColor = null;

    #region ShaderGUI
    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        _materialEditor = materialEditor;

        FindAllProperties( properties );

        ShaderPropertiesGUI( () =>
        {
            EditorGUILayout.Separator();
            EditorGUILayout.Separator();
        });
    }

    public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
    {
        base.AssignNewShaderToMaterial(material, oldShader, newShader);

        if ( oldShader.name != SHADER_MATCAP_DIFFUSE_RIM )
            SetDefaultKeyword( material );
    }
    #endregion

    #region Private Interface
    private void FindAllProperties( MaterialProperty[] props )
    {
        _diffuseTex = FindProperty( Framework.Utils.ShaderDefinitions.DIFFUSE_TEX, props );
        
        _metalMatCapTex = FindProperty( Framework.Utils.ShaderDefinitions.METAL_MATCAP_TEX, props );
        _metalMatCapAdditionFactor = FindProperty( Framework.Utils.ShaderDefinitions.METAL_MATCAP_ADDITION_FACTOR, props );

        _skinMatCapTex = FindProperty( Framework.Utils.ShaderDefinitions.SKIN_MATCAP_TEX, props );
        _skinMatCapBlendFactor = FindProperty( Framework.Utils.ShaderDefinitions.SKIN_MATCAP_BLEND_FACTOR, props );

        _maskTex = FindProperty( Framework.Utils.ShaderDefinitions.MASK_TEX, props );

        _rimTex = FindProperty( Framework.Utils.ShaderDefinitions.RIM_TEX, props );
        _rimPower = FindProperty( Framework.Utils.ShaderDefinitions.RIM_POWER, props );
        _rimColor = FindProperty( Framework.Utils.ShaderDefinitions.RIM_COLOR, props );

        _emissiveTex = FindProperty( Framework.Utils.ShaderDefinitions.EMISSION_TEX, props, false );

        _skyColor = FindProperty( Framework.Utils.ShaderDefinitions.SKY_COLOR, props );
        _GroundColor = FindProperty( Framework.Utils.ShaderDefinitions.GROUND_COLOR, props );
    }

    private void ShaderPropertiesGUI( Action onSeparactor )
    {
        EditorGUIUtility.labelWidth = 0;

        SetupDiffuseMap( onSeparactor );
        SetupMaskMap( onSeparactor );
        SetupEmissionMap( onSeparactor );
        SetupMatcapMap( onSeparactor );
        SetupTestHemisphereLightingColor( onSeparactor );
    }

    private void SetDefaultKeyword( Material material )
    {
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_EMISSION, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_SKIN_MATCAP, false );
    }

    private void SetDefaultKeyword( MaterialEditor material )
    {
        material.targets.ForEach( m => SetDefaultKeyword( (Material)m ) );
    }

    private void SetupDiffuseMap( Action onSeparator )
    {
        GUILayout.Label( "Setup Diffuse Map", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            _materialEditor.TexturePropertySingleLine( Styles.diffuseGui, _diffuseTex );
            _materialEditor.TextureScaleOffsetProperty( _diffuseTex );

            EditorGUI.EndChangeCheck();
        }

        onSeparator();
    }

    private void SetupMaskMap( Action onSeparator )
    {
        GUILayout.Label( "Setup Mask Map", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            _materialEditor.TexturePropertySingleLine( Styles.maskmapGui, _maskTex );
            _materialEditor.TextureScaleOffsetProperty( _maskTex );

            EditorGUI.EndChangeCheck();
        }

        onSeparator();
    }

    private void SetupEmissionMap( Action onSeparator )
    {
        GUILayout.Label( "Setup Emission Map", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            bool mixedValue;
            bool useEmission = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_EMISSION, out mixedValue );
            EditorGUI.showMixedValue = mixedValue;
            useEmission = EditorGUILayout.Toggle( Styles.useEmission, useEmission );
            EditorGUI.showMixedValue = false;
            if ( EditorGUI.EndChangeCheck() )
                FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_EMISSION, useEmission );

            if ( useEmission )
            {
                EditorGUI.BeginChangeCheck();
            
                _materialEditor.TexturePropertySingleLine( Styles.emissionGui, _emissiveTex );
                _materialEditor.TextureScaleOffsetProperty( _emissiveTex );

                EditorGUI.EndChangeCheck();
            }
        }

        onSeparator();
    }

    private void SetupMatcapMap( Action onSeparator )
    {
        GUILayout.Label( "Setup MatCap Map", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            _materialEditor.TexturePropertySingleLine( Styles.metalMatcapGui, _metalMatCapTex );
            _materialEditor.RangeProperty( _metalMatCapAdditionFactor, Styles.metalMatcapAddFactor );

            EditorGUI.EndChangeCheck();

            EditorGUILayout.Separator();

            EditorGUI.BeginChangeCheck();

            bool mixedValue;
            bool useSkinMatcap = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_SKIN_MATCAP, out mixedValue );
            EditorGUI.showMixedValue = mixedValue;
            useSkinMatcap = EditorGUILayout.Toggle( Styles.useSkinMatcap, useSkinMatcap );
            EditorGUI.showMixedValue = false;
            if ( EditorGUI.EndChangeCheck() )
                FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_SKIN_MATCAP, useSkinMatcap );

            if ( useSkinMatcap )
            {
                EditorGUI.BeginChangeCheck();

                _materialEditor.TexturePropertySingleLine( Styles.skinMatcapGui, _skinMatCapTex );
                _materialEditor.RangeProperty( _skinMatCapBlendFactor, Styles.skinMatcapBlendFactor );

                EditorGUI.EndChangeCheck();
            }

            EditorGUILayout.Separator();

            EditorGUI.BeginChangeCheck();

            _materialEditor.TexturePropertySingleLine( Styles.rimmapGui, _rimTex, _rimColor );
            _materialEditor.RangeProperty( _rimPower, Styles.rimLightPower );

            EditorGUI.EndChangeCheck();
        } 

        onSeparator();
    }

    private void SetupTestHemisphereLightingColor( Action onSeparator )
    {
        GUILayout.Label( "Setup Test Hemisphere Lighting Color", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            _materialEditor.ColorProperty( _skyColor, Styles.skyColor );
            _materialEditor.ColorProperty( _GroundColor, Styles.groundColor );

            EditorGUI.EndChangeCheck();
        } 

        onSeparator();
    }

    #endregion
}
