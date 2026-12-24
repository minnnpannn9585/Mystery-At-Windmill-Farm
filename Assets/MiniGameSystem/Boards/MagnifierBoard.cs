using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    /// <summary>
    /// T1 放大镜调查（§6）。Q06 / Q09 / Q11 / Q14。
    ///
    /// 放大采样、可点击提示与调查共用镜片的实际圆心。相邻线索独立确认。
    /// 手势沿用骨架的 8px / 点击分支：拖动只移动，原地松手才算一次「调查」。
    /// 没命中不报错，弹一句「好像没什么特别的……」，这是告诉玩家动作有效、只是这儿没有（§6.6）。
    /// </summary>
    public sealed class MagnifierBoard : MiniGameBoard
    {
        sealed class TargetView
        {
            public MiniGameTarget Spec;
            public RectTransform Dot;
            public RectTransform Rail;
            public RectTransform RailIcon;
            public RectTransform LensNote;
            public TMP_Text RailLabel;
            public bool Confirmed;
        }

        // 镜片 PNG 是 300×320，圆心约在 (175,105)、外圈直径约 200px。
        // 镜片内容层只占内圈 176×176，正好盖住 PNG 自带的浅蓝玻璃，露出外框与手柄。
        static readonly Vector2 LensFrameSize = new Vector2(300f, 320f);
        static readonly Vector2 LensGlassSize = new Vector2(176f, 176f);
        static readonly Vector2 LensGlassOffset = new Vector2(175f, 105f);
        const float LensZoom = 2.4f;
        const string LensFrameResource = "MiniGameArt/SP_W01_magnifier";
        const string LensMaterialResource = "MiniGameArt/MAT_MagnifierGlass";

        readonly List<TargetView> _targets = new List<TargetView>();
        MiniGamePiece _lens;
        RectTransform _glass;
        Material _glassMat;
        Image _backdrop;
        Image _water;
        float _lastMissAt = -10f;
        Vector2 _grabOffset;
        RectTransform _clickCue;
        Color _rim;

        protected override string FooterText { get { return "调查 ｜ 拖动镜片 · 对准后点一下"; } }

        /// <summary>
        /// 镜片是「工具」不是「零件」：松手就该留在原地，弹回起点的话玩家没法在原地补一次点击
        /// ——而 T1 的判定恰恰是「原地松手 = 调查」。
        /// </summary>
        protected override bool ReturnHomeOnReject { get { return false; } }

        // 主区的痕迹已在底图上。右栏优先用独立图，绵羊章按同一目标坐标裁取现场。
        RectTransform FoundIcon(RectTransform rail, MiniGameTarget spec, int index)
        {
            if (DefId == "L02") return SheepChapterPuzzles.Ranking(rail, index, true);
            if (!string.IsNullOrEmpty(spec.SpritePath))
            {
                var art = MiniGameUIKit.SpriteArt(rail, "FoundImage", spec.SpritePath, Color.white);
                art.GetComponent<Image>().preserveAspect = true;
                return art;
            }
            var icon = MiniGameUIKit.Node(rail, "FoundImage");
            if (_backdrop != null && _backdrop.sprite != null)
            {
                var crop = icon.gameObject.AddComponent<RawImage>();
                var w = MiniGameTheme.Body.width;
                var h = MiniGameTheme.Body.height;
                var r = spec.Radius;
                crop.texture = _backdrop.sprite.texture;
                crop.uvRect = new Rect((spec.Pos.x - r) / w, 1f - (spec.Pos.y + r) / h, 2f * r / w, 2f * r / h);
                crop.raycastTarget = false;
            }
            return icon;
        }

        void OnDestroy()
        {
            if (_glassMat != null) Destroy(_glassMat);
        }

        protected override void BuildBoard()
        {
            var bg = Body.Find("BodyBackdrop");
            _backdrop = bg != null ? bg.GetComponent<Image>() : null;
            if (DefId == "Q09")
            {
                var glint = MiniGameUIKit.SpriteArt(Body, "WaterGlint", "MiniGameArt/Q09_glint", Color.white);
                MiniGameUIKit.Stretch(glint);
                _water = glint.GetComponent<Image>();
                _water.raycastTarget = false;
            }
            for (var i = 0; i < Content.Targets.Length; i++)
            {
                var spec = Content.Targets[i];
                var dot = MiniGameUIKit.Panel(Body, "Target_" + spec.Id,
                    Color.clear, 24f);
                MiniGameUIKit.Place(dot, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    BodyPoint(spec.Pos.x, spec.Pos.y), new Vector2(36f, 36f));

                var rail = AddRailSlot(spec.Label, i, hiddenUntilFound: true);
                var icon = FoundIcon(rail, spec, i);
                MiniGameUIKit.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(80f, 80f));
                icon.gameObject.SetActive(false);
                var label = rail != null ? rail.GetComponentInChildren<TMP_Text>() : null;
                if (label != null) label.text = "";

                _targets.Add(new TargetView
                {
                    Spec = spec,
                    Dot = dot,
                    Rail = rail,
                    RailIcon = icon,
                    RailLabel = label,
                });
            }

            // 镜片：PNG 外框 + 手柄（可拖），内圈换成 shader 放大层。
            var lens = MiniGameUIKit.SpriteArt(Body, "Lens", LensFrameResource, Color.white);
            lens.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var home = BodyPoint(212f, MiniGameTheme.Body.height - 232f);
            var pivot = new Vector2(LensGlassOffset.x / LensFrameSize.x, 1f - LensGlassOffset.y / LensFrameSize.y);
            MiniGameUIKit.Place(lens, new Vector2(0f, 1f), pivot, home, LensFrameSize);

            if (_backdrop != null && _backdrop.sprite != null)
            {
                var matRes = Resources.Load<Material>(LensMaterialResource);
                if (matRes != null) _glassMat = new Material(matRes);
                else
                {
                    var shader = Shader.Find("EggRescue/UI/MagnifierGlass");
                    if (shader != null) _glassMat = new Material(shader);
                }
            }
            if (_glassMat != null)
            {
                _rim = _glassMat.GetColor("_RimColor");
                var go = new GameObject("LensGlass", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(UnityEngine.UI.Image));
                go.transform.SetParent(lens, false);
                _glass = (RectTransform)go.transform;
                var glassImage = go.GetComponent<UnityEngine.UI.Image>();
                glassImage.sprite = _backdrop.sprite;
                glassImage.material = _glassMat;
                glassImage.raycastTarget = false;
                // 子节点锚 (0,1) 相对 PNG 左上角；圆心偏移按 300×320 原稿给。
                MiniGameUIKit.Place(_glass, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(LensGlassOffset.x, -LensGlassOffset.y), LensGlassSize);
            }

            _lens = AddPiece("lens", lens, home);
            _lens.MinHitSize = 96f;
            _lens.Handle.SyncTo(home);
            _clickCue = MiniGameUIKit.Panel(lens, "ClickCue", MiniGameTheme.Yellow, 16f);
            MiniGameUIKit.Place(_clickCue, pivot, Vector2.one * .5f, new Vector2(0, -122), new Vector2(184, 42));
            var cueText = MiniGameUIKit.Label(_clickCue, "Text", 21f, MiniGameTheme.Deep);
            MiniGameUIKit.Stretch(cueText.rectTransform);
            cueText.text = MiniGameText.T("点击确认");
            _clickCue.gameObject.SetActive(false);
            if (DefId == "L02")
            {
                for (var i = 0; i < _targets.Count; i++)
                {
                    // 文字来自榜单独立排版层，背景图 shader 无法直接采到。
                    var note = SheepChapterPuzzles.Ranking(lens, i, true);
                    MiniGameUIKit.Place(note, pivot, Vector2.one * .5f, Vector2.zero, new Vector2(112f, 104f));
                    note.gameObject.SetActive(false);
                    _targets[i].LensNote = note;
                }
            }

            Judge.Total = Mathf.Max(1, _targets.Count);
            UpdateLensShader();
        }

        /// <summary>每帧把镜心 / 镜片尺寸换算成背景图 UV，交给 shader 做 2.4× 取样。</summary>
        void UpdateLensShader()
        {
            if (_glass == null || _glassMat == null || _backdrop == null) return;
            var bgRect = _backdrop.rectTransform.rect;
            if (bgRect.width <= 0f || bgRect.height <= 0f) return;

            var local = Body.InverseTransformPoint(_glass.position);
            _glassMat.SetVector("_LensCenter", new Vector4(
                (local.x - bgRect.xMin) / bgRect.width,
                (local.y - bgRect.yMin) / bgRect.height, 0f, 0f));
            _glassMat.SetVector("_LensSize", new Vector4(
                _glass.rect.width / bgRect.width,
                _glass.rect.height / bgRect.height, 0f, 0f));
            _glassMat.SetFloat("_Zoom", LensZoom);
        }

        protected override void TickBoard(float dt)
        {
            UpdateLensShader();
            if (_water != null)
                _water.color = new Color(1f, 1f, 1f, .55f + .32f * Mathf.Sin(Time.unscaledTime * 2f));
            var center = _lens.Rect.anchoredPosition;
            var focus = Focus(center);
            bool canConfirm = focus != null && !focus.Confirmed;
            _clickCue.gameObject.SetActive(canConfirm);
            if (_glassMat != null)
                _glassMat.SetColor("_RimColor", canConfirm ? MiniGameTheme.Yellow : _rim);
            foreach (var target in _targets)
                if (target.LensNote != null) target.LensNote.gameObject.SetActive(target == focus);
        }

        // ---------------- 交互 ----------------

        protected override bool TryBeginCarry(Vector2 local)
        {
            if (_lens == null || !HitTest(_lens, local)) return false;
            // 按住手柄或点击镜片边缘都不改变镜心。
            var center = _lens.Rect.anchoredPosition;
            _grabOffset = center - local;
            BeginCarry(_lens, center);
            return true;
        }

        protected override bool TryCarryPoint(out Vector2 local)
        {
            if (!base.TryCarryPoint(out local)) return false;
            if (CarryingPiece == _lens) local += _grabOffset;
            return true;
        }

        /// <summary>
        /// T1 没有「落位」这一步——判定发生在点击（Investigate）里，进度也是那里推进的。
        /// 这里的实现只为满足基类契约，正常流程走不到。
        /// </summary>
        protected override JudgeResult OnJudge()
        {
            return JudgeResult.No("magnifier-uses-click");
        }

        protected override void OnPieceClick(MiniGamePiece piece)
        {
            if (piece == null || piece != _lens) return;
            Investigate(piece.Rect.anchoredPosition);
        }

        /// <summary>留在原地之后要兜一手：镜心必须还在主区内，否则玩家再也拿不到它。</summary>
        protected override void OnReject(DropTarget target, CarryHandle handle)
        {
            ClampLens();
        }

        void ClampLens()
        {
            if (_lens == null || _lens.Rect == null) return;
            var area = Body.rect;
            var inset = LensGlassSize.x * .5f;
            var p = _lens.Rect.anchoredPosition;
            p.x = Mathf.Clamp(p.x, area.xMin + inset, area.xMax - inset);
            p.y = Mathf.Clamp(p.y, area.yMin + 150f, area.yMax - inset);
            _lens.Handle.SyncTo(p);
            _lens.HomePos = p;
        }

        TargetView Focus(Vector2 lensCenter)
        {
            TargetView best = null;
            var bestD = float.MaxValue;

            // 已确认项也参与最近目标选择，防止原地连点穿透到相邻证物。
            var lensRadius = LensGlassSize.x * .5f;
            for (var i = 0; i < _targets.Count; i++)
            {
                var t = _targets[i];
                var d = Vector2.Distance(lensCenter, BodyPoint(t.Spec.Pos.x, t.Spec.Pos.y));
                // 榜单需进入对应文字列；其他调查沿用覆盖即有效的容差。
                var cover = DefId == "L02" ? t.Spec.Radius : lensRadius + Mathf.Max(8f, t.Spec.Radius);
                if (d < cover && d < bestD)
                {
                    bestD = d;
                    best = t;
                }
            }
            return best;
        }

        void Investigate(Vector2 lensCenter)
        {
            var best = Focus(lensCenter);
            if (best == null)
            {
                Miss(lensCenter);
                return;
            }
            if (!best.Confirmed) Confirm(best);
        }

        void Confirm(TargetView target)
        {
            target.Confirmed = true;
            _clickCue.gameObject.SetActive(false);
            if (_glassMat != null) _glassMat.SetColor("_RimColor", _rim);

            // ① 描边闪烁 ② 目标点转亮 ③ 右栏刷新 ④ 计数滚动（§6.5 的 M2 简化版）
            FlashHighlight(target.Dot, MiniGameTheme.Yellow, 3);
            var image = target.Dot.GetComponent<UnityEngine.UI.Image>();
            if (image != null) image.color = MiniGameTheme.Yellow;

            ShowFoundImage(target);

            Judge.Advance();
        }

        /// <summary>右栏已发现项：渐显图像、文字留空（任务表单第 8 项）。</summary>
        void ShowFoundImage(TargetView target)
        {
            if (target == null || target.Rail == null) return;
            RevealRail(target.Rail);
            if (target.RailLabel != null) target.RailLabel.text = "";
            if (target.RailIcon != null) target.RailIcon.gameObject.SetActive(true);
        }

        /// <summary>未命中反馈。同一句 3s 内不重复弹（§6.6 防连点刷屏）。</summary>
        void Miss(Vector2 lensCenter)
        {
            if (Time.unscaledTime - _lastMissAt < 3f) return;
            _lastMissAt = Time.unscaledTime;

            var toast = MiniGameUIKit.Label(Body, "Miss", 20f, MiniGameTheme.Deep,
                TextAlignmentOptions.Center);
            toast.enableWordWrapping = false;
            var messagePoint = lensCenter + new Vector2(0f, lensCenter.y > -170f ? -140f : 140f);
            messagePoint.x = Mathf.Clamp(messagePoint.x, 212f, Body.rect.width - 212f);
            MiniGameUIKit.Place(toast.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                messagePoint, new Vector2(420f, 44f));
            toast.text = MiniGameText.T("好像没什么特别的……");

            var bg = MiniGameUIKit.Panel(toast.transform.parent, "MissBg",
                MiniGameTheme.Alpha(MiniGameTheme.Cream, 0.92f), 12f);
            bg.SetSiblingIndex(toast.transform.GetSiblingIndex());
            MiniGameUIKit.Place(bg, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                messagePoint, new Vector2(420f, 52f));

            StartCoroutine(FadeOut(toast.gameObject, bg.gameObject, 0.9f));
        }

        System.Collections.IEnumerator FadeOut(GameObject text, GameObject bg, float life)
        {
            var group = text.AddComponent<CanvasGroup>();
            var bgGroup = bg.AddComponent<CanvasGroup>();
            var t = 0f;
            while (t < life)
            {
                t += Time.unscaledDeltaTime;
                var a = t < life * 0.55f ? 1f : 1f - (t - life * 0.55f) / (life * 0.45f);
                group.alpha = a;
                bgGroup.alpha = a;
                yield return null;
            }
            Destroy(bg);
            Destroy(text);
        }

        // ---------------- 提示 ----------------

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;
            for (var i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].Confirmed) continue;
                ShowHighlight(_targets[i].Dot, MiniGameTheme.Yellow, 3f, 14f);
                return;
            }
        }

        // ---------------- 进度 ----------------

        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(progress.MaskBase64)) return;

            var ids = Csv(progress.MaskBase64).Split(',');
            for (var i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue;
                for (var j = 0; j < _targets.Count; j++)
                {
                    if (_targets[j].Spec.Id != ids[i]) continue;
                    var t = _targets[j];
                    t.Confirmed = true;
                    var image = t.Dot.GetComponent<UnityEngine.UI.Image>();
                    if (image != null) image.color = MiniGameTheme.Yellow;
                    ShowFoundImage(t);
                    break;
                }
            }
            // 以去重后的真实调查项恢复。旧进度里的陈旧计数不能单独触发提交。
            int count = 0;
            foreach (var item in _targets) if (item.Confirmed) count++;
            Judge.SetDone(count);
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            var ids = new List<string>();
            for (var i = 0; i < _targets.Count; i++)
                if (_targets[i].Confirmed) ids.Add(_targets[i].Spec.Id);
            progress.MaskBase64 = Encode(string.Join(",", ids.ToArray()));
            return progress;
        }

        internal static string Encode(string text)
        {
            return System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text));
        }

        internal static string Csv(string base64)
        {
            if (string.IsNullOrEmpty(base64)) return "";
            try { return System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(base64)); }
            catch { return ""; }
        }
    }
}
