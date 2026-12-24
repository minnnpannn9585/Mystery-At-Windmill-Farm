using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    // 拨开、证词与镊取共用 id@x:y。旧存档只有 id 时由模板提供默认位置。
    internal static class SavedPiecePosition
    {
        public static string Encode(string id, Vector2 point)
        {
            return id + "@" + point.x.ToString("R", CultureInfo.InvariantCulture)
                + ":" + point.y.ToString("R", CultureInfo.InvariantCulture);
        }

        public static bool TryRead(string token, out string id, out Vector2? point)
        {
            point = null;
            int at = token.IndexOf('@');
            id = at < 0 ? token : token.Substring(0, at);
            if (string.IsNullOrEmpty(id)) return false;
            if (at < 0) return true;
            var xy = token.Substring(at + 1).Split(':');
            float x, y;
            if (xy.Length != 2 ||
                !float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                !float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y))
                return false;
            point = new Vector2(x, y);
            return true;
        }
    }

    /// <summary>
    /// T2 寻找线索（§7）。Q10 / Q12 的前半段。
    ///
    /// 《任务表单》2026-12-11 第 5 项定稿：
    /// · 被遮挡物**始终显示**，只是被上层障碍物挡住；障碍物一经挪开就能直接看到，
    ///   没有「挪到停放区 → 逐渐淡入」这一步；
    /// · **取消停放区**：障碍物丢在画面任意位置即可，就地留下；
    /// · 每个目标周围有一个**判定框**，初始压在框内的障碍物都算阻碍；
    ///   障碍物移出框就减少一个阻碍，全部移出后目标可点击（§7.5 的「看见 / 查验」仍是两步）。
    ///
    /// 判定框不是可见 UI，只是交互几何；目标节点在障碍物之前创建，天然被盖在下面。
    /// </summary>
    public sealed class UncoverBoard : MiniGameBoard
    {
        sealed class BundleView
        {
            public string Id;
            public RectTransform Rect;
            public MiniGamePiece Piece;
            public Vector2 Origin;
            public bool Moved;
        }

        sealed class TargetView
        {
            public MiniGameTarget Spec;
            public RectTransform Rect;
            public Button Button;
            public CanvasGroup Group;
            public RectTransform Rail;
            public Vector2 GuardCenter;
            public Vector2 GuardSize;
            public readonly List<BundleView> Blockers = new List<BundleView>();
            public bool Revealed;
            public bool Confirmed;
        }

        /// <summary>判定框在目标热区外再留的一圈边距（Body 局部像素）。</summary>
        const float GuardPadding = 44f;
        /// <summary>只把目标附近这一半径内的草束纳入判定框，远处无关草束不误伤。</summary>
        const float BlockerCaptureRadius = 340f;

        readonly List<BundleView> _bundles = new List<BundleView>();
        readonly List<TargetView> _targets = new List<TargetView>();
        readonly List<BundleView> _scratchBlockers = new List<BundleView>();

        protected override string FooterText { get { return Def!=null && Def.Id=="L05"?"拨开 ｜ 拖动薄粉 · 点击显露处":"拨开 ｜ 拖动障碍 · 点击显露处"; } }

        protected override void BuildBoard()
        {
            // 目标一开始就完全不透明、可渲染；只是因为创建顺序在障碍物之前，视觉上被盖住。
            for (var i = 0; i < Content.Targets.Length; i++)
            {
                var spec = Content.Targets[i];
                var rect = MiniGameUIKit.Panel(Body, "Target_" + spec.Id,
                    Color.clear, 16f, true);
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    BodyPoint(spec.Pos.x, spec.Pos.y), Vector2.one * Mathf.Max(120f, spec.Radius * 2f));

                // 灰羽与泥羽由绵羊章绘制，Q10 两处痕迹在底图里。独立白石放在草束下。
                if (!string.IsNullOrEmpty(spec.SpritePath))
                {
                    var art = MiniGameUIKit.SpriteArt(rect, "Evidence", spec.SpritePath, Color.white);
                    MiniGameUIKit.Place(art, Vector2.one * .5f, Vector2.one * .5f,
                        Vector2.zero, Vector2.one * (spec.Radius * 2f));
                }

                var group = rect.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 1f;
                group.blocksRaycasts = false;

                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = rect.GetComponent<Image>();
                button.interactable = false;
                if (DefId == "L03" || DefId == "L05") HoverArtwork(rect, Body.Find("羽枝") as RectTransform);
                var captured = i;
                button.onClick.AddListener(() => OnTargetClicked(captured));

                _targets.Add(new TargetView
                {
                    Spec = spec,
                    Rect = rect,
                    Button = button,
                    Group = group,
                    Rail = AddRailSlot(spec.Label, i, hiddenUntilFound: true),
                    GuardCenter = rect.anchoredPosition,
                });
            }

            // 障碍物：位置来自 Content.Segments（T2 借用它装草束的框）。建在目标之后 = 盖在目标上。
            for (var i = 0; i < Content.Segments.Length; i++)
            {
                var seg = Content.Segments[i];
                var centerArt = new Vector2(seg.Pos.x + seg.Size.x * 0.5f, seg.Pos.y + seg.Size.y * 0.5f);
                var home = BodyPoint(centerArt.x, centerArt.y);

                var rect = MiniGameUIKit.Panel(Body, "Bundle_" + seg.Id,
                    MiniGameTheme.Alpha(new Color(0.72f, 0.62f, 0.32f), 0.95f), 14f, true);
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), home, seg.Size);

                if (!string.IsNullOrEmpty(seg.SpritePath))
                    MiniGameUIKit.SetArtwork(rect, seg.SpritePath);

                var piece = AddPiece(seg.Id, rect, home);
                _bundles.Add(new BundleView
                {
                    Id = seg.Id,
                    Rect = rect,
                    Piece = piece,
                    Origin = home,
                });
            }

            // 判定框：以目标热区为核，扩展到能容纳初始压住它的每一束障碍。
            // 例如 Q12 的三束巢草横向铺开，中间那束才真正压在石头上，
            // 但文档要求三束都挪开，所以框必须把三束的初始位置都圈进去。
            for (var t = 0; t < _targets.Count; t++)
            {
                var target = _targets[t];
                var size = target.Rect.rect.size + Vector2.one * GuardPadding * 2f;
                for (var b = 0; b < _bundles.Count; b++)
                {
                    var bundle = _bundles[b];
                    if (Vector2.Distance(bundle.Rect.anchoredPosition, target.GuardCenter) >
                        BlockerCaptureRadius) continue;
                    var needX = Mathf.Abs(bundle.Rect.anchoredPosition.x - target.GuardCenter.x)
                                + bundle.Rect.rect.size.x * 0.5f + GuardPadding;
                    var needY = Mathf.Abs(bundle.Rect.anchoredPosition.y - target.GuardCenter.y)
                                + bundle.Rect.rect.size.y * 0.5f + GuardPadding;
                    size.x = Mathf.Max(size.x, needX * 2f);
                    size.y = Mathf.Max(size.y, needY * 2f);
                    target.Blockers.Add(bundle);
                }
                target.GuardSize = size;
            }

            Judge.Total = Mathf.Max(1, _targets.Count);
            RefreshCoverage();
        }

        // ---------------- 覆盖判定 ----------------

        /// <summary>两块矩形是否有真实重叠（边缘相切不算）。留 0.5px 容差挡住浮点噪声。</summary>
        static bool Overlaps(Vector2 centerA, Vector2 sizeA, Vector2 centerB, Vector2 sizeB)
        {
            var dx = Mathf.Abs(centerA.x - centerB.x) - (sizeA.x + sizeB.x) * 0.5f;
            var dy = Mathf.Abs(centerA.y - centerB.y) - (sizeA.y + sizeB.y) * 0.5f;
            return dx < -0.5f && dy < -0.5f;
        }

        /// <summary>当前仍压在该目标判定框里的障碍。</summary>
        List<BundleView> CurrentBlockers(TargetView target)
        {
            _scratchBlockers.Clear();
            for (var i = 0; i < _bundles.Count; i++)
            {
                var b = _bundles[i];
                if (b.Rect == null) continue;
                // 干扰草束不扩大判定框，但拖到羽毛上时也会重新遮挡证物。
                var guard = target.Blockers.Contains(b) ? target.GuardSize : target.Rect.rect.size;
                if (Overlaps(b.Rect.anchoredPosition, b.Rect.rect.size,
                        target.GuardCenter, guard))
                    _scratchBlockers.Add(b);
            }
            return _scratchBlockers;
        }

        /// <summary>
        /// 每帧按障碍**当前**位置重算：框里还剩任何一束，目标就不可点。
        /// 目标本身不淡入淡出——它一直画在下面，挪开上层自然就看见了。
        /// </summary>
        void RefreshCoverage()
        {
            for (var t = 0; t < _targets.Count; t++)
            {
                var target = _targets[t];
                if (target.Confirmed) continue;

                var clear = CurrentBlockers(target).Count == 0;
                if (target.Revealed == clear && target.Button.interactable == clear) continue;

                target.Revealed = clear;
                target.Group.alpha = 1f;
                target.Group.blocksRaycasts = clear;
                target.Button.interactable = clear;
                target.Rect.localScale = Vector3.one;
            }
        }

        protected override void TickBoard(float dt)
        {
            RefreshCoverage();
        }

        // ---------------- 交互 ----------------

        protected override void OnPieceClick(MiniGamePiece piece)
        {
            if (piece != null) piece.Handle.SyncTo(piece.DragOrigin);
        }

        protected override JudgeResult OnJudge()
        {
            // 挪障碍不计分：计分只发生在点击确认（§7.5）
            return JudgeResult.No("uncover-nudge");
        }

        void OnTargetClicked(int index)
        {
            if (InputLocked || index < 0 || index >= _targets.Count) return;
            var target = _targets[index];
            if (!target.Revealed || target.Confirmed || CurrentBlockers(target).Count != 0) return;

            target.Confirmed = true;
            target.Button.interactable = false;
            target.Group.blocksRaycasts = false;
            target.Group.alpha = 1f;
            target.Rect.localScale = Vector3.one;
            FlashHighlight(target.Rect, MiniGameTheme.Yellow, 3);
            var image = target.Rect.GetComponent<Image>();
            if (image != null) image.color = MiniGameTheme.Alpha(MiniGameTheme.Green, 0.2f);

            MarkRailDone(target);
            Judge.Advance();
            RefreshCoverage();
        }

        void MarkRailDone(TargetView target)
        {
            if (target.Rail == null) return;
            RevealRail(target.Rail);
            var label = target.Rail.GetComponentInChildren<TMP_Text>();
            if (label == null) return;
            label.text = "✓ " + target.Spec.Label;
            label.color = MiniGameTheme.DarkGreen;
        }

        BundleView FindBundle(string id)
        {
            for (var i = 0; i < _bundles.Count; i++)
                if (_bundles[i].Id == id) return _bundles[i];
            return null;
        }

        // ---------------- 提示 ----------------

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;

            // 二级：障碍和目标**同时**发光。此前只亮其中一个，玩家看不出「挪哪个、看哪里」。
            // ShowHighlight 在父类每次新建独立实例，多目标连调不会互相顶掉。
            for (var i = 0; i < _targets.Count; i++)
            {
                var target = _targets[i];
                if (target.Confirmed) continue;

                var blockers = CurrentBlockers(target);
                for (var b = 0; b < blockers.Count; b++)
                {
                    ShowHighlight(blockers[b].Rect, MiniGameTheme.Yellow, 3f);
                    ShowDragDirection(blockers[b].Rect);
                }
                ShowHighlight(target.Rect, MiniGameTheme.Blue, 3f);
                return;
            }
        }

        void ShowDragDirection(RectTransform obstacle)
        {
            // 初始障碍均可向左移出判定框。箭头画在草束上沿，不盖住目标。
            var anchor = MiniGameUIKit.Node(obstacle, "DragLeft");
            MiniGameUIKit.Place(anchor, new Vector2(.5f, 1f), Vector2.one * .5f,
                new Vector2(0f, -14f), Vector2.zero);
            ArrowStroke(anchor, Vector2.zero, 93f, 0f);
            ArrowStroke(anchor, new Vector2(-35, 10), 32f, 44f);
            ArrowStroke(anchor, new Vector2(-35, -10), 32f, -44f);
            StartCoroutine(HideArrow(anchor));
        }

        System.Collections.IEnumerator HideArrow(RectTransform anchor)
        {
            yield return new WaitForSecondsRealtime(3f);
            if (anchor != null) Destroy(anchor.gameObject);
        }

        static void ArrowStroke(RectTransform anchor, Vector2 center, float width, float angle)
        {
            var edge = MiniGameUIKit.Panel(anchor, "Edge", MiniGameTheme.Deep, 7f);
            MiniGameUIKit.Place(edge, Vector2.one * .5f, Vector2.one * .5f, center, new Vector2(width + 4, 14));
            edge.localRotation = Quaternion.Euler(0, 0, angle);
            var fill = MiniGameUIKit.Panel(edge, "Arrow", MiniGameTheme.Yellow, 5f);
            MiniGameUIKit.Place(fill, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(width, 9));
        }

        // ---------------- 进度 ----------------

        /// <summary>
        /// 存档记每个障碍的当前坐标。取消停放区后不能再用「是否已进停放区」反推位置，
        /// 所以把 x/y 直接写进 MaskBase64；旧存档的纯 id 形式仍兼容，回退到框外默认位。
        /// </summary>
        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(progress.MaskBase64)) return;

            var raw = MagnifierBoard.Csv(progress.MaskBase64);
            var parts = raw.Split('|');
            if (parts.Length > 0 && parts[0].Length > 0)
            {
                var tokens = parts[0].Split(',');
                for (var i = 0; i < tokens.Length; i++)
                {
                    string id;
                    Vector2? position;
                    if (!SavedPiecePosition.TryRead(tokens[i], out id, out position)) continue;
                    var bundle = FindBundle(id);
                    if (bundle == null) continue;
                    bundle.Piece.HomePos = position ?? new Vector2(130f + i * 52f, -80f);
                    bundle.Piece.Handle.SyncTo(bundle.Piece.HomePos);
                    bundle.Moved = (bundle.Rect.anchoredPosition - bundle.Origin).sqrMagnitude > 1f;
                }
            }
            if (parts.Length > 1 && parts[1].Length > 0)
            {
                var confirmed = parts[1].Split(',');
                for (var i = 0; i < confirmed.Length; i++)
                {
                    for (var t = 0; t < _targets.Count; t++)
                    {
                        if (_targets[t].Spec.Id != confirmed[i]) continue;
                        var target = _targets[t];
                        target.Revealed = true;
                        target.Confirmed = true;
                        target.Group.alpha = 1f;
                        target.Group.blocksRaycasts = false;
                        target.Button.interactable = false;
                        target.Rect.localScale = Vector3.one;
                        var image = target.Rect.GetComponent<Image>();
                        if (image != null) image.color = MiniGameTheme.Alpha(MiniGameTheme.Green, 0.2f);
                        MarkRailDone(target);
                        break;
                    }
                }
            }

            RefreshCoverage();
            // 以去重后的真实调查项恢复。旧进度里的陈旧计数不能单独触发提交。
            int count = 0;
            foreach (var item in _targets) if (item.Confirmed) count++;
            Judge.SetDone(count);
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            var bundles = new List<string>();
            for (var i = 0; i < _bundles.Count; i++)
            {
                var b = _bundles[i];
                var p = b.Rect != null ? b.Rect.anchoredPosition : b.Origin;
                bundles.Add(SavedPiecePosition.Encode(b.Id, p));
            }

            var confirmed = new List<string>();
            for (var i = 0; i < _targets.Count; i++)
                if (_targets[i].Confirmed) confirmed.Add(_targets[i].Spec.Id);

            progress.MaskBase64 = MagnifierBoard.Encode(
                string.Join(",", bundles.ToArray()) + "|" + string.Join(",", confirmed.ToArray()));
            return progress;
        }
    }
}
