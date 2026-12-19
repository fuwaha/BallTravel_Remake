using System;
using UnityEditor;
using UnityEngine;

namespace BallTravel_Remake.Shaders.Editor
{
    //GrassWindシェーダーのInspector。風の項目を上に出して、残りはURP Litと同じ画面(LitShader)にまかせる
    //URPのLitShaderクラスはURPの外から直接使えないので、名前から作って処理を渡している
    public class GrassWindShaderGUI : ShaderGUI
    {
        private const string LIT_SHADER_GUI_TYPE = "UnityEditor.Rendering.Universal.ShaderGUI.LitShader, Unity.RenderPipelines.Universal.Editor";
        private static readonly string[] WIND_PROPERTY_NAMES =
        {
            "_WindStrength", "_WindSpeed", "_WindScale", "_WindDirection", "_GustStrength", "_GrassHeight",
        };

        private ShaderGUI _litShaderGUI;
        private bool _isLitShaderGUICreated;
        private bool _isWindFoldout = true;

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            _isWindFoldout = EditorGUILayout.BeginFoldoutHeaderGroup(_isWindFoldout, "風(草のなびき)");
            if (_isWindFoldout)
            {
                foreach (var propertyName in WIND_PROPERTY_NAMES)
                {
                    var property = FindProperty(propertyName, properties, false);
                    if (property != null)
                        materialEditor.ShaderProperty(property, property.displayName);
                }
                EditorGUILayout.HelpBox("Grass Height はメッシュの根元(y=0)から先端までの高さ。先端ほど大きく揺れる", MessageType.None);
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();

            var litShaderGUI = GetLitShaderGUI();
            if (litShaderGUI != null)
                litShaderGUI.OnGUI(materialEditor, properties);
            else
                base.OnGUI(materialEditor, properties);
        }

        public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
        {
            var litShaderGUI = GetLitShaderGUI();
            if (litShaderGUI != null)
                litShaderGUI.AssignNewShaderToMaterial(material, oldShader, newShader);
            else
                base.AssignNewShaderToMaterial(material, oldShader, newShader);
        }

        public override void ValidateMaterial(Material material)
        {
            //Surface TypeやAlpha Clipに合わせたキーワードの設定はURPのLitShaderにまかせる
            var litShaderGUI = GetLitShaderGUI();
            if (litShaderGUI != null)
                litShaderGUI.ValidateMaterial(material);
            else
                base.ValidateMaterial(material);
        }

        private ShaderGUI GetLitShaderGUI()
        {
            if (_isLitShaderGUICreated) return _litShaderGUI;
            _isLitShaderGUICreated = true;

            var type = Type.GetType(LIT_SHADER_GUI_TYPE);
            if (type == null)
            {
                Debug.LogWarning("GrassWindShaderGUI: URPのLitShaderのInspectorが見つからない。普通のInspectorで表示する");
                return null;
            }
            _litShaderGUI = Activator.CreateInstance(type, true) as ShaderGUI;
            return _litShaderGUI;
        }
    }
}
