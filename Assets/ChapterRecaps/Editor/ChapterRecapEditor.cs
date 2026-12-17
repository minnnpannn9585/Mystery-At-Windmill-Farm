using UnityEditor;
using UnityEngine;

namespace EggRescue.Recaps
{
    [CustomEditor(typeof(ChapterRecap))]
    internal sealed class ChapterRecapEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            var player = (ChapterRecap)target;
            if (player.stage && player.film)
            {
                if (Application.isPlaying)
                {
                    string status = player.IsFinished ? "放映结束" : player.Waiting ?
                        player.Current.area.name : $"播放中  {player.Position:0.00} s";
                    EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), player.Position / player.film.length, status);
                    if (GUILayout.Button(player.OriginalColors ? "切回减色版" : "对照上一版原色"))
                        player.SetOriginalColors(!player.OriginalColors);
                    if (GUILayout.Button("从头重播")) player.Replay();
                }
                else
                {
                    EditorGUILayout.HelpBox("按 Play 后依次点击画面中的星光或物件。选中分镜后可在 Animation 窗口调整图层和换图帧。", MessageType.Info);
                    if (GUILayout.Button("选中分镜  ·  " + player.film.name))
                        Selection.activeGameObject = player.stage.gameObject;
                    if (player.clues != null)
                    {
                        foreach (var cue in player.clues)
                        {
                            if (!cue.area) continue;
                            if (GUILayout.Button($"{cue.time,6:0.00} s     {cue.area.name}", EditorStyles.miniButton))
                                Selection.activeGameObject = cue.area.gameObject;
                        }
                    }
                }
                EditorGUILayout.Space();
            }
            DrawDefaultInspector();
        }
    }
}
