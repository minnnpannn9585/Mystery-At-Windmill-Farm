using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame
{
    /// <summary>
    /// 进局时的全屏压暗层。做法与人物对话系统一致：**只叠一层 UI**，不去抓帧、不改相机、
    /// 不给场景加后处理。玩家在交互前看到的真实游玩画面，进局后原样留在那里，只是蒙了一层黑。
    ///
    /// 层级：自己开一张排序值为负的画布，于是压在 3D 场景之上、压在全部 UI 之下
    /// （HUD / 笔记本 / 暂停菜单 / 小游戏自身都在 0 以上）。
    ///
    /// 历史坑：这里曾经用 ScreenCapture.CaptureScreenshotIntoRenderTexture 抓帧 + 两级降采样
    /// 做「逐渐模糊」。那条路会引入两个与需求无关的问题：抓帧 RT 上下颠倒（看着像镜头被翻了），
    /// 以及抓帧瞬间的画面与玩家正在看的画面错一帧。既然对话系统只用一层半透明 UI 就能达到
    /// 「场景仍可见、界面读得清」的目的，这里直接采用同一套做法，不再碰后景。
    /// </summary>
    public sealed class MiniGameBackdrop : MonoBehaviour
    {
        // 只留 20%：够把场景和 UI 拉开层次，又不至于看不见场景（沿用既有口径）。
        static readonly Color DimColor = new Color(0.06f, 0.08f, 0.10f, 0.20f);

        Canvas _canvas;
        CanvasGroup _group;

        public float Alpha { get { return _group != null ? _group.alpha : 0f; } }

        /// <summary>
        /// 建一层压暗。**不挂在任何画布下面**——挂进去就变成子画布，排序值会被父画布吃掉。
        /// </summary>
        public static MiniGameBackdrop Create()
        {
            var go = new GameObject("MiniGameBackdrop",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = MiniGameTheme.BackdropSortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(MiniGameTheme.RefWidth, MiniGameTheme.RefHeight);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var backdrop = go.AddComponent<MiniGameBackdrop>();
            backdrop._canvas = canvas;
            backdrop.Build();
            return backdrop;
        }

        void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var dim = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dim.transform.SetParent(transform, false);
            MiniGameUIKit.Stretch((RectTransform)dim.transform);
            var image = dim.GetComponent<Image>();
            image.color = DimColor;
            image.raycastTarget = false;
        }

        /// <summary>进局：把压暗层淡入。</summary>
        public void Begin(MonoBehaviour host, float duration = 0.45f)
        {
            if (host == null) { _group.alpha = 1f; return; }
            host.StartCoroutine(BeginRoutine(duration));
        }

        IEnumerator BeginRoutine(float duration)
        {
            var t = 0f;
            while (t < duration)
            {
                // 快速开局→退出时本协程可能仍在跑，但 backdrop 已被 FinishTeardown 销毁。
                if (_group == null) yield break;
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Clamp01(t / duration);
                yield return null;
            }
            if (_group == null) yield break;
            _group.alpha = 1f;
        }

        /// <summary>出局：同一层反过来淡出，跟入册演出共用一套黑底。</summary>
        public IEnumerator FadeOut(float duration)
        {
            var from = _group != null ? _group.alpha : 1f;
            var t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                if (_group != null) _group.alpha = Mathf.Lerp(from, 0f, Mathf.Clamp01(t / duration));
                yield return null;
            }
            if (_group != null) _group.alpha = 0f;
        }
    }
}
