using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace EggRescue.Recaps
{
    // Reuse open scenes. Never save or close a scene the artist was already editing.
    internal static class RecapChecks
    {
        [MenuItem("Tools/章节回顾/检查场景和动画引用")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先退出运行模式。");

            int count = 0;
            foreach (RecapChapter chapter in Enum.GetValues(typeof(RecapChapter)))
                count += Check(RecapScenes.PathFor(chapter));
            Debug.Log($"[RecapChecks] 五个场景检查通过，共 {count} 处点击。");
        }

        static int Check(string path)
        {
            void Require(bool ok, string error)
            {
                if (!ok) throw new InvalidOperationException(path + " — " + error);
            }

            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && !scene.isLoaded)
                throw new InvalidOperationException("请先加载层级中已卸载的回顾场景 " + path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var players = roots.Select(r => r.GetComponent<ChapterRecap>()).Where(p => p).ToArray();
                Require(players.Length == 1, "根节点应有一个 ChapterRecap");
                var player = players[0];
                foreach (var root in roots)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0,
                        t.name + " 缺少脚本");

                Require(player.stage && player.film && player.GetComponent<Canvas>(), "缺少画布或分镜");
                var animator = player.stage.GetComponent<Animator>();
                Require(animator && animator.runtimeAnimatorController &&
                    animator.runtimeAnimatorController.animationClips.Contains(player.film), "动画窗口与运行片段不一致");
                Require(player.speaker && player.click && player.backdrop && player.listener, "检查相机、监听和音效");
                Require(player.repeat && player.hand && player.spark, "缺少重播或点击提示");

                var shaders = new HashSet<Shader>();
                foreach (var image in player.GetComponentsInChildren<Image>(true))
                {
                    if (!image.sprite || image.GetComponent<Mask>() ||
                        !AssetDatabase.GetAssetPath(image.sprite).StartsWith("Assets/ChapterRecaps/Art/Paper/")) continue;
                    var material = image.material;
                    Require(material && material.shader && material.shader.name == ChapterRecap.CrayonShader,
                        image.name + " / " + image.sprite.name + " 缺少剪片配色");
                    if (shaders.Add(material.shader))
                        Require(!ShaderUtil.ShaderHasError(material.shader), material.shader.name + " 编译失败");
                }

                float previous = -1;
                Require(player.clues.Length > 0, "没有点击线索");
                foreach (var cue in player.clues)
                {
                    Require(cue.area && cue.area.IsChildOf(player.stage) && cue.area.rect.width > 0 &&
                        cue.area.rect.height > 0, "点击区域丢失或为空");
                    Require(cue.time > previous && cue.time >= 0 && cue.time < player.film.length,
                        cue.area.name + " 停顿点须在片段内并按时间递增");
                    previous = cue.time;
                }
                previous = -1;
                foreach (var sound in player.sounds)
                {
                    Require(sound.clip && sound.time >= previous && sound.time >= 0 &&
                        sound.time <= player.film.length, "音效引用、时间或顺序有误");
                    previous = sound.time;
                }
                foreach (var line in player.GetComponentsInChildren<RecapLine>(true))
                    Require(line.GetComponent<Text>().font && !string.IsNullOrWhiteSpace(line.chinese) &&
                        !string.IsNullOrWhiteSpace(line.english), line.name + " 缺少字体或译文");

                var allPaths = new HashSet<string>();
                var duplicates = new HashSet<string>();
                var moving = new Dictionary<string, RecapIdle>();
                foreach (var node in player.stage.GetComponentsInChildren<RectTransform>(true))
                {
                    string relative = AnimationUtility.CalculateTransformPath(node, player.stage);
                    if (!allPaths.Add(relative)) duplicates.Add(relative);
                    if (!node.TryGetComponent(out RecapIdle idle)) continue;
                    moving[relative] = idle;
                    Require(!idle.clue || player.clues.Any(c => c.area == idle.clue),
                        relative + " 的悬停动作指向了本章以外的线索");
                }
                foreach (var cue in player.clues)
                    Require(moving.Values.Any(m => m.clue == cue.area), cue.area.name + " 没有对应的剪片");

                var film = player.film;
                var changes = AnimationUtility.GetObjectReferenceCurveBindings(film);
                foreach (var key in AnimationUtility.GetCurveBindings(film).Concat(changes))
                {
                    Require(!duplicates.Contains(key.path), "同名图层会使关键帧绑错对象 " + key.path);
                    Require(AnimationUtility.GetAnimatedObject(player.stage.gameObject, key),
                        "找不到动画图层 " + key.path + " / " + key.propertyName);
                    if (!moving.TryGetValue(key.path, out var idle)) continue;
                    bool overlap = (key.propertyName.StartsWith("m_AnchoredPosition") && (idle.drift != Vector2.zero || idle.clue))
                        || (key.propertyName.StartsWith("localEulerAngles") && (idle.tilt != 0 || idle.spin != 0 || idle.clue))
                        || (key.propertyName.StartsWith("m_LocalScale") && (idle.breath != 0 || idle.clue));
                    Require(!overlap, "独立运动会覆盖同一属性的关键帧 " + key.path + " / " + key.propertyName);
                }
                foreach (var key in changes)
                foreach (var frame in AnimationUtility.GetObjectReferenceCurve(film, key))
                    Require(frame.value, "换图帧丢失 " + key.path);

                Debug.Log($"[RecapChecks] {film.name}  {film.length:0.00}s  × {player.clues.Length}");
                return player.clues.Length;
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
