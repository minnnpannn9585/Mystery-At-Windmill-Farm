using UnityEditor;
using UnityEngine;

namespace EggRescue.Recaps
{
    // _SourceN.a is the colour range, independent of the opacity of the sprite.
    public sealed class RecapCrayonEditor : ShaderGUI
    {
        public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
        {
            editor.ShaderProperty(FindProperty("_Amount", properties), "减色强度");
            editor.ShaderProperty(FindProperty("_Grain", properties), "蜡笔颗粒");
            EditorGUILayout.Space();
            if (editor.targets.Length != 1)
            {
                EditorGUILayout.HelpBox("选中单张材质可以调整取色和容差。", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("原图取色    →    蜡笔色         容差", EditorStyles.boldLabel);
            for (int i = 0; i < 8; i++)
            {
                var from = FindProperty("_Source" + i, properties);
                var to = FindProperty("_Ink" + i, properties);
                Rect row = EditorGUILayout.GetControlRect();
                float width = (row.width - 30) * .25f;
                var cell = new Rect(row.x, row.y, width, row.height);
                EditorGUI.BeginChangeCheck();
                Color src = EditorGUI.ColorField(cell, GUIContent.none, from.colorValue, true, false, false);
                GUI.Label(new Rect(cell.xMax + 3, row.y, 20, row.height), "→");
                cell.x += width + 21;
                Color dst = EditorGUI.ColorField(cell, GUIContent.none, to.colorValue, true, false, false);
                row.xMin = cell.xMax + 8;
                int range = EditorGUI.IntSlider(row, Mathf.RoundToInt(from.colorValue.a * 255), 0, 255);
                if (!EditorGUI.EndChangeCheck()) continue;

                editor.RegisterPropertyChangeUndo("剪片配色");
                src.a = range / 255f;
                dst.a = 1;
                from.colorValue = src;
                to.colorValue = dst;
            }
            EditorGUILayout.HelpBox("取色相近的区域会归到右边的颜色。容差越大，影响范围越广，设为 0 可关闭该行。多个取色可以共用一种蜡笔色。", MessageType.Info);
        }
    }
}
