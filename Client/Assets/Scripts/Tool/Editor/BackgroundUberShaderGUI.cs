/// <summary>
/// Name: BackgroundUberShaderGUI
/// Descript: Background uber shader(mega shader)를 위한 Inspect GUI script
/// First Create: 2017/01/12
/// Auth: jhlee
/// 
/// </summary>
using System;
using UnityEngine;
using UnityEditor;

public class BackgroundUberShaderGUI : ShaderGUI
{
    private const string SHADER_BG_UBER_MAT = "FR Model/BG_Uber_Mat (Standard Material For Background)";

    private static class Styles
    {
        public static GUIContent mainTexGui = new GUIContent( "Base (RGB)" );
        public static GUIContent alphaTestGui = new GUIContent( "Base (RGB) Trans (A)" );
        public static GUIContent lightmapTexGui = new GUIContent( "Custom Lightmap" );
        public static GUIContent splatmapTexGui = new GUIContent( "Splatting Map" );
        public static GUIContent compositeTex1Gui = new GUIContent( "Composite1 Map" );
        public static GUIContent compositeTex2Gui = new GUIContent( "Composite2 Map" );
        public static GUIContent compositeTex3Gui = new GUIContent( "Composite3 Map" );
        public static GUIContent compositeTex4Gui = new GUIContent( "Composite4 Map" );
        public static GUIContent emissiveTexGui = new GUIContent( "Emissive Map" );
        public static readonly string diffuseMaterialName = "Use Diffuse Material";
        public static readonly string splattingMaterialName = "Use Splatting Material";
        public static readonly string alphaTestMaterialName = "Use AlphaTest Material";
        public static readonly string useLightmap = "Use Lightmap";
        public static readonly string useEmission = "Use Emission";
        public static readonly string lightmapPower = "Lightmap Power";
        public static readonly string customLightmap = "Set Custom Lightmap";
        public static readonly string alphaCutoff = "Alpha Cutoff";
        public static readonly string ambientBlend = "Ambient Blend Factor";
        public static readonly string useShakeWave = "Use Shake Wave";
        public static readonly string shakeWave = "Shake Wave";
        public static readonly string shakeTime = "Shake Wave Time";
        public static readonly string shakeWindspeed = "Shake Wind Speed";
        public static readonly string shakeBending = "Shake Wave Bending";
    }

    private MaterialEditor _materialEditor = null;

    private MaterialProperty _mainTex = null;
    private MaterialProperty _cutoff = null;
    private MaterialProperty _ambientBlend = null;
    private MaterialProperty _lightmapTex = null;
    private MaterialProperty _lightmapPower = null;
    private MaterialProperty _splatmapTex = null;
    private MaterialProperty _compositeTex1 = null;
    private MaterialProperty _compositeTex2 = null;
    private MaterialProperty _compositeTex3 = null;
    private MaterialProperty _compositeTex4 = null;
    private MaterialProperty _emissiveTex = null;
    private MaterialProperty _shakeWave = null;
    private MaterialProperty _shakeTime = null;
    private MaterialProperty _shakeWindspeed = null;
    private MaterialProperty _shakeBending = null;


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

        if ( oldShader.name != SHADER_BG_UBER_MAT )
        {
            SetDefaultKeyword( material );
            FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_DIFFUSE, true );
            FRTools.Editor.ShaderGUIHelper.SetupMaterialWithBlendMode( material, (FRTools.Editor.ShaderGUIHelper.BlendMode)material.GetFloat( Framework.Utils.ShaderDefinitions.BlendStateDef.MODE ) );
        }
    }
    #endregion

    #region Private Interface
    private void FindAllProperties( MaterialProperty[] props )
    {
        _mainTex = FindProperty( Framework.Utils.ShaderDefinitions.MAIN_TEX, props );
        _cutoff = FindProperty( Framework.Utils.ShaderDefinitions.CUTOFF, props );
        _ambientBlend = FindProperty( Framework.Utils.ShaderDefinitions.AMBIENT_BLEND, props );

        _lightmapTex = FindProperty( Framework.Utils.ShaderDefinitions.LIGHTMAP_TEX, props );
        _lightmapPower = FindProperty( Framework.Utils.ShaderDefinitions.LIGHTMAP_POWER, props );

        _splatmapTex = FindProperty( Framework.Utils.ShaderDefinitions.SPLATMAP_TEX, props );
        _compositeTex1 = FindProperty( Framework.Utils.ShaderDefinitions.COMPOSITE_TEX1, props );
        _compositeTex2 = FindProperty( Framework.Utils.ShaderDefinitions.COMPOSITE_TEX2, props );
        _compositeTex3 = FindProperty( Framework.Utils.ShaderDefinitions.COMPOSITE_TEX3, props );
        _compositeTex4 = FindProperty( Framework.Utils.ShaderDefinitions.COMPOSITE_TEX4, props );

        _emissiveTex = FindProperty( Framework.Utils.ShaderDefinitions.EMISSION_TEX, props );

        _shakeWave = FindProperty( Framework.Utils.ShaderDefinitions.SHAKE_WAVE, props );
        _shakeTime = FindProperty( Framework.Utils.ShaderDefinitions.SHAKE_TIME, props );
        _shakeWindspeed = FindProperty( Framework.Utils.ShaderDefinitions.SHAKE_WIND_SPEED, props );
        _shakeBending = FindProperty( Framework.Utils.ShaderDefinitions.SHAKE_BENDING, props );
    }

    private void ShaderPropertiesGUI( Action onSeparator )
    {
        EditorGUIUtility.labelWidth = 0;

        SetupDiffuseMaterial( onSeparator );
        SetupSplattingMaterial( onSeparator );
        SetupLightmap( onSeparator );
        SetupAlphaTestMaterial( onSeparator );
    }

    private void SetDefaultKeyword( Material material )
    {
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_DIFFUSE, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_SPLATTING, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_LIGHTMAP, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.SET_CUSTOM_LIGHTMAP, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_ALPHA_TEST, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_EMISSION, false );
        FRTools.Editor.ShaderGUIHelper.SetKeyword( material, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_WIND_WAVE, false );
    }

    private void SetDefaultKeyword( MaterialEditor material )
    {
        material.targets.ForEach( m => SetDefaultKeyword( (Material)m ) );
    }

    private void SetupDiffuseMaterial( Action onSeparator )
    {
        GUILayout.Label( "Setup Diffuse", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            bool mixedValue;
            bool useMatDiffuse = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_DIFFUSE, out mixedValue );
            EditorGUI.showMixedValue = mixedValue;
            useMatDiffuse = EditorGUILayout.Toggle( Styles.diffuseMaterialName, useMatDiffuse );
            EditorGUI.showMixedValue = false;
            if ( EditorGUI.EndChangeCheck() )
            {
                SetDefaultKeyword( _materialEditor );
                FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_DIFFUSE, useMatDiffuse );
            }

            if ( useMatDiffuse )
            {
                FRTools.Editor.ShaderGUIHelper.SetupMaterialWithBlendMode( _materialEditor, FRTools.Editor.ShaderGUIHelper.BlendMode.Opaque );

                EditorGUI.BeginChangeCheck();

                _materialEditor.TexturePropertySingleLine( Styles.mainTexGui, _mainTex );
                _materialEditor.TextureScaleOffsetProperty( _mainTex );

                _materialEditor.RangeProperty( _ambientBlend, Styles.ambientBlend );

                EditorGUI.EndChangeCheck();

                if ( useMatDiffuse )
                {
                    EditorGUILayout.Separator();

                    EditorGUI.BeginChangeCheck();
                    bool useEmission = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_EMISSION, out mixedValue );
                    EditorGUI.showMixedValue = mixedValue;
                    useEmission = EditorGUILayout.Toggle( Styles.useEmission, useEmission );
                    EditorGUI.showMixedValue = false;
                    if ( EditorGUI.EndChangeCheck() )
                        FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_EMISSION, useEmission );

                    if ( useEmission )
                    {
                        EditorGUI.BeginChangeCheck();

                        _materialEditor.TexturePropertySingleLine( Styles.emissiveTexGui, _emissiveTex );
                        _materialEditor.TextureScaleOffsetProperty( _emissiveTex );

                        EditorGUI.EndChangeCheck();
                    }
                }
            }
        }

        onSeparator();
    }

    private void SetupSplattingMaterial( Action onSeparator )
    {
        GUILayout.Label( "Setup Splatting", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            bool mixedValue;
            bool useMatSplatting = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_SPLATTING, out mixedValue );
            EditorGUI.showMixedValue = mixedValue;
            useMatSplatting = EditorGUILayout.Toggle( Styles.splattingMaterialName, useMatSplatting );
            EditorGUI.showMixedValue = false;
            if ( EditorGUI.EndChangeCheck() )
            {
                SetDefaultKeyword( _materialEditor );
                FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_SPLATTING, useMatSplatting );
            }

            if ( useMatSplatting )
            {
                FRTools.Editor.ShaderGUIHelper.SetupMaterialWithBlendMode( _materialEditor, FRTools.Editor.ShaderGUIHelper.BlendMode.Opaque );

                EditorGUI.BeginChangeCheck();

                _materialEditor.TexturePropertySingleLine( Styles.splatmapTexGui, _splatmapTex );
                _materialEditor.TextureScaleOffsetProperty( _splatmapTex );
                _materialEditor.TexturePropertySingleLine( Styles.compositeTex1Gui, _compositeTex1 );
                _materialEditor.TextureScaleOffsetProperty( _compositeTex1 );
                _materialEditor.TexturePropertySingleLine( Styles.compositeTex2Gui, _compositeTex2 );
                _materialEditor.TextureScaleOffsetProperty( _compositeTex2 );
                _materialEditor.TexturePropertySingleLine( Styles.compositeTex3Gui, _compositeTex3 );
                _materialEditor.TextureScaleOffsetProperty( _compositeTex3 );
                _materialEditor.TexturePropertySingleLine( Styles.compositeTex4Gui, _compositeTex4 );
                _materialEditor.TextureScaleOffsetProperty( _compositeTex4 );

                EditorGUI.EndChangeCheck();
            }
        }

        onSeparator();
    }

    private void SetupLightmap( Action onSeparator )
    {
        GUILayout.Label( "Setup Lightmap", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            bool mixedValue;
            bool useLightmap = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_LIGHTMAP, out mixedValue );
            EditorGUI.showMixedValue = mixedValue;
            useLightmap = EditorGUILayout.Toggle( Styles.useLightmap, useLightmap );
            EditorGUI.showMixedValue = false;
            _materialEditor.RangeProperty( _lightmapPower, Styles.lightmapPower );
            if ( EditorGUI.EndChangeCheck() )
                FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_LIGHTMAP, useLightmap );

            if ( useLightmap )
            {
                EditorGUILayout.Separator();

                EditorGUI.BeginChangeCheck();

                bool setCustomLightmap = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.SET_CUSTOM_LIGHTMAP, out mixedValue );
                EditorGUI.showMixedValue = mixedValue;
                setCustomLightmap = EditorGUILayout.Toggle( Styles.customLightmap, setCustomLightmap );
                EditorGUI.showMixedValue = false;
                if ( EditorGUI.EndChangeCheck() )
                    FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.SET_CUSTOM_LIGHTMAP, setCustomLightmap );

                if ( setCustomLightmap )
                {
                    EditorGUI.BeginChangeCheck();

                    _materialEditor.TexturePropertySingleLine( Styles.lightmapTexGui, _lightmapTex );
                    _materialEditor.TextureScaleOffsetProperty( _lightmapTex );

                    EditorGUI.EndChangeCheck();
                }
            }
        }

        onSeparator();
    }

    private void SetupAlphaTestMaterial( Action onSeparator )
    {
        GUILayout.Label( "Setup Alpha Test", EditorStyles.boldLabel );
        {
            EditorGUI.BeginChangeCheck();

            bool mixedValue;
            bool useMatAlphaTest = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_ALPHA_TEST, out mixedValue );
            EditorGUI.showMixedValue = mixedValue;
            useMatAlphaTest = EditorGUILayout.Toggle( Styles.alphaTestMaterialName, useMatAlphaTest );
            EditorGUI.showMixedValue = false;
            if ( EditorGUI.EndChangeCheck() )
            {
                SetDefaultKeyword( _materialEditor );
                FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.MAT_ALPHA_TEST, useMatAlphaTest );
            }

            if ( useMatAlphaTest )
            {
                FRTools.Editor.ShaderGUIHelper.SetupMaterialWithBlendMode( _materialEditor, FRTools.Editor.ShaderGUIHelper.BlendMode.Cutout );

                EditorGUI.BeginChangeCheck();

                _materialEditor.TexturePropertySingleLine( Styles.alphaTestGui, _mainTex );
                _materialEditor.TextureScaleOffsetProperty( _mainTex );
                _materialEditor.RangeProperty( _cutoff, Styles.alphaCutoff );

                EditorGUI.EndChangeCheck();

                EditorGUI.BeginChangeCheck();

                bool useShakeWave = FRTools.Editor.ShaderGUIHelper.IsKeywordEnable( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_WIND_WAVE, out mixedValue );
                EditorGUI.showMixedValue = mixedValue;
                useShakeWave = EditorGUILayout.Toggle( Styles.useShakeWave, useShakeWave );
                EditorGUI.showMixedValue = false;
                if ( EditorGUI.EndChangeCheck() )
                    FRTools.Editor.ShaderGUIHelper.SetKeyword( _materialEditor, Framework.Utils.ShaderDefinitions.ShaderFeatureDef.USE_WIND_WAVE, useShakeWave );

                if ( useShakeWave )
                {
                    EditorGUI.BeginChangeCheck();

                    _materialEditor.ColorProperty( _shakeWave, Styles.shakeWave );
                    _materialEditor.RangeProperty( _shakeTime, Styles.shakeTime );
                    _materialEditor.RangeProperty( _shakeWindspeed, Styles.shakeWindspeed );
                    _materialEditor.RangeProperty( _shakeBending, Styles.shakeBending );

                    EditorGUI.EndChangeCheck();
                }
            }
        }

        onSeparator();
    }
    #endregion
}
