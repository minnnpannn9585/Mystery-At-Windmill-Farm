#if UNITY_EDITOR
using System.Collections;
using EggRescue.MiniGame.Boards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.EditorTools
{
    /// <summary>
    /// 编辑器里执行小游戏时，自动出现在屏幕左侧的调试菜单。
    /// 三块能力：
    ///   ① 任务表单第 7 项（表单编号 6）：Q1–Q19 任意跳转，快速切换交互部分审核 / 开发；
    ///   ② 原 T7 的加 / 减卡片，验证堆叠、悬浮置顶与判定。
    ///   ③ F6 切换四章和尾声，独立存档或只预览结算。
    /// 面板常驻左侧、可折叠；整份代码被 UNITY_EDITOR 包住，不进正式包。
    /// </summary>
    public sealed partial class MiniGameDebugMenu : MonoBehaviour
    {
        static MiniGameDebugMenu _instance;

        static readonly string[] CaseIds =
        {
            "Q01", "Q02", "Q03", "Q04", "Q05", "Q06", "Q07", "Q08", "Q09", "Q10",
            "Q11", "Q12", "Q13", "Q14", "Q15", "Q16", "Q17", "Q18", "Q19",
        };

        RectTransform _panel;
        RectTransform _body;
        TMP_Text _status;
        Button _add;
        Button _remove;
        bool _collapsed;
        bool _jumping;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (_instance != null) return;
            var go = new GameObject("MiniGameDebugMenu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MiniGameDebugMenu));
            DontDestroyOnLoad(go);
            _instance = go.GetComponent<MiniGameDebugMenu>();
            _instance.Build();
        }

        void Build()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // 小游戏画布 400 / 黑底 -100：菜单取 900，永远压在最上面
            canvas.sortingOrder = 900;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(MiniGameTheme.RefWidth, MiniGameTheme.RefHeight);

            _panel = MiniGameUIKit.Panel(transform, "Panel",
                new Color(0.07f, 0.09f, 0.11f, 0.94f), 12f, true);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0f, 1f);
            _panel.pivot = new Vector2(0f, 1f);
            _panel.anchoredPosition = new Vector2(18f, -40f);
            _panel.sizeDelta = new Vector2(224f, 632f);

            var toggle = MiniGameUIKit.Btn(_panel, "Toggle", "调试  ▾",
                MiniGameTheme.Yellow, MiniGameTheme.Deep, 20f);
            MiniGameUIKit.Place((RectTransform)toggle.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(200f, 40f));
            toggle.onClick.AddListener(TogglePanel);

            _body = MiniGameUIKit.Node(_panel, "Body");
            MiniGameUIKit.Place(_body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -52f), new Vector2(204f, 560f));

            _status = MiniGameUIKit.Label(_body, "Status", 17f, MiniGameTheme.Yellow);
            MiniGameUIKit.Place(_status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(196f, 30f));
            _status.text = "未打开";

            var jumpTitle = MiniGameUIKit.Label(_body, "JumpTitle", 17f, MiniGameTheme.Cream);
            MiniGameUIKit.Place(jumpTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(196f, 26f));
            jumpTitle.text = "跳局 Q1–Q19";

            // 4 列 × 5 行按钮网格
            const int cols = 4;
            const float cellW = 47f, cellH = 42f, gapX = 3f, gapY = 4f;
            for (var i = 0; i < CaseIds.Length; i++)
            {
                var id = CaseIds[i]; // 闭包捕获每次迭代的局号
                var col = i % cols;
                var row = i / cols;
                // 让 cols 列整体居中：首列 = -(cols-1)/2 * 步长。
                // 旧式 -1.5f*(cols-1)*步长 多乘了一次 (cols-1)，首列被推到 Body 左边界外，
                // 1920×1080 下第一列整个跑到屏幕外点不到。
                var x = -(cols - 1) * 0.5f * (cellW + gapX) + col * (cellW + gapX);
                var y = -76f - row * (cellH + gapY);
                var btn = MiniGameUIKit.Btn(_body, "Jump_" + id, id,
                    MiniGameTheme.Cream, MiniGameTheme.Deep, 17f);
                MiniGameUIKit.Place((RectTransform)btn.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, y), new Vector2(cellW, cellH));
                btn.onClick.AddListener(() => JumpTo(id));
            }

            var t7Title = MiniGameUIKit.Label(_body, "T7Title", 17f, MiniGameTheme.Cream);
            MiniGameUIKit.Place(t7Title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -306f), new Vector2(196f, 26f));
            t7Title.text = "T7 卡片";

            _add = MiniGameUIKit.Btn(_body, "Add", "+1 卡", MiniGameTheme.Yellow, MiniGameTheme.Deep, 19f);
            MiniGameUIKit.Place((RectTransform)_add.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -352f), new Vector2(190f, 44f));
            _add.onClick.AddListener(() => Apply(true));

            _remove = MiniGameUIKit.Btn(_body, "Remove", "-1 卡", MiniGameTheme.Cream, MiniGameTheme.Deep, 19f);
            MiniGameUIKit.Place((RectTransform)_remove.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -408f), new Vector2(190f, 44f));
            _remove.onClick.AddListener(() => Apply(false));
            BuildChapters();
        }

        void TogglePanel()
        {
            _collapsed = !_collapsed;
            if (_body != null) _body.gameObject.SetActive(!_collapsed);
            _panel.sizeDelta = new Vector2(224f, _collapsed ? 60f : 632f);
        }

        void Update()
        {
            UpdateChapters();
            if (_status != null)
                _status.text = MiniGameHost.IsOpen
                    ? "当前：" + MiniGameHost.CurrentId
                    : "未打开";

            var board = MiniGameHost.IsOpen ? FindObjectOfType<TestimonyBoard>() : null;
            var t7 = board != null && !MiniGameHost.InputLocked;
            if (_add != null) _add.interactable = t7;
            if (_remove != null) _remove.interactable = t7 && board.CardCount > 1;
        }

        /// <summary>先关掉当前局（收尾是协程），等关干净再开目标局，避免 "already open"。</summary>
        void JumpTo(string id)
        {
            if (MiniGameHost.InputLocked || _jumping || _choosingChapter || Recaps.RecapScenes.IsPlaying) return;
            StartCoroutine(JumpRoutine(id));
        }

        IEnumerator JumpRoutine(string id)
        {
            _jumping = true;
            if (MiniGameHost.IsOpen)
            {
                MiniGameHost.Close();
                var t = 0f;
                while (MiniGameHost.IsOpen && t < 2f)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            MiniGameHost.Open(id);
            _jumping = false;
        }

        void Apply(bool add)
        {
            var board = FindObjectOfType<TestimonyBoard>();
            if (board == null) return;
            if (add) board.DebugAddCard();
            else board.DebugRemoveCard();
        }
    }
}
#endif
