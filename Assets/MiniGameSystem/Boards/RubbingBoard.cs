using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    /// <summary>
    /// T5 痕迹拓印（§10）。只有 Q17 一局，但它是唯一「判定面积、不判定笔画」的模板。
    ///
    /// 三个决定都照文档来，不做「更好」的改动：
    /// ① 判定是**覆盖率 ≥ 80%**，玩家怎么涂、涂几笔、来回多少次都不管（§10.2）；
    /// ② 分母只算该段的揭露区，不算整张纸，否则三段共用纸面会永远到不了 80%；
    /// ③ 遮罩覆盖处**即时转深蓝**，不是「完成才整段亮」——每一笔都要有回报，这正是敢定 80% 的原因（§10.3）。
    ///
    /// 遮罩存成 PNG 塞进存档（MaskBase64），所以退出重进时笔触位置、粗细、走向与退出前完全一致（§10.7）。
    /// </summary>
    public sealed class RubbingBoard : MiniGameBoard
    {
        const int MaskSize = 128;
        // 《任务表单》2026-12-11 第 8 项：拓印范围增加 150%。
        // 28 × (1 + 150%) = 70；笔刷变宽后仍是「只判覆盖率、不判笔画」。
        const float BrushRadius = 70f;      // 1920 设计空间（§10.3）
        const float Threshold = 0.80f;
        const float SampleInterval = 0.1f;  // 覆盖率 0.1s 采样一次

        sealed class SegmentView
        {
            public MiniGameSegment Spec;
            public Rect Rect;           // Body 局部坐标
            public RectTransform HintArea;
            public RectTransform Rail;
            public bool Done;
        }

        readonly List<SegmentView> _segments = new List<SegmentView>();
        Texture2D _tex;
        Color32[] _pixels;
        bool[] _painted;
        int[] _count;

        RectTransform _chalk;
        Vector2 _lastPaint;
        bool _hasLastPaint;
        float _sampleTimer;

        protected override string FooterText { get { return "炭条 ｜ 按住拖动 · 覆盖痕迹"; } }

        void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
        }

        protected override void BuildBoard()
        {
            var n = Mathf.Max(1, Content.Segments.Length);
            _tex = new Texture2D(MaskSize, MaskSize * n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "RubbingMask",
            };
            _pixels = new Color32[MaskSize * MaskSize * n];
            _painted = new bool[MaskSize * MaskSize * n];
            _count = new int[n];
            for (var i = 0; i < _pixels.Length; i++) _pixels[i] = new Color32(0, 0, 0, 0);
            _tex.SetPixels32(_pixels);
            _tex.Apply(false);

            // 树皮与一整张贴纸在同一幅底画中，三道爪印只各有一层墨痕。
            var sheet = MiniGameUIKit.Node(Body, "RubbingPaper");
            var paperBounds = new Rect();
            for (var i = 0; i < Content.Segments.Length; i++)
            {
                var spec = Content.Segments[i];
                var rect = new Rect(spec.Pos.x, -spec.Pos.y - spec.Size.y, spec.Size.x, spec.Size.y);

                var art = "MiniGameArt/T5-0" + (i + 1);
                if (i == 0) paperBounds = rect;
                else
                {
                    paperBounds.min = Vector2.Min(paperBounds.min, rect.min);
                    paperBounds.max = Vector2.Max(paperBounds.max, rect.max);
                }

                // 采样和存档仍使用原始三段遮罩。用其 alpha 裁切本段的显影图。
                var go = new GameObject("Reveal_" + spec.Id, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                go.transform.SetParent(Body, false);
                var reveal = (RectTransform)go.transform;
                MiniGameUIKit.Place(reveal, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    BodyPoint(spec.Pos.x, spec.Pos.y), spec.Size);

                var raw = go.GetComponent<RawImage>();
                raw.texture = _tex;
                raw.raycastTarget = false;
                // 取像素中心，避免双线性采样串到邻段。
                raw.uvRect = new Rect(0f, (i * MaskSize + .5f) / _tex.height, 1f, (MaskSize - 1f) / _tex.height);
                var mask = go.AddComponent<Mask>();
                mask.showMaskGraphic = false;
                var ink = MiniGameUIKit.SpriteArt(reveal, "Ink", art + "_reveal", Color.white);
                MiniGameUIKit.Stretch(ink);

                // 提示不能挂在 Mask 下，未拓印的区域会把提示一起裁掉。
                var hintArea = MiniGameUIKit.Node(Body, "Trace_" + spec.Id);
                MiniGameUIKit.Place(hintArea, new Vector2(0f, 1f), Vector2.one * .5f, rect.center, rect.size);
                _segments.Add(new SegmentView
                {
                    Spec = spec,
                    Rect = rect,
                    HintArea = hintArea,
                    Rail = AddRailSlot(spec.Label, i),
                });
            }
            MiniGameUIKit.Place(sheet, new Vector2(0, 1), Vector2.one * .5f, paperBounds.center, paperBounds.size);
            Hover(sheet, () => !Judge.IsComplete, scale: false);

            // 炭条光标：进主区就跟手，按下才出墨（§10.3 / §10.5）
            // 光标挂在 Body 下、锚点用左上：位置读的是 Body 局部坐标，挂 Root 下会差一个 Body 偏移
            _chalk = MiniGameUIKit.SpriteArt(Body, "Chalk", "MiniGameArt/W03_charcoal", Color.white);
            MiniGameUIKit.Place(_chalk, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(BrushRadius * 2f, BrushRadius * 2f));
            _chalk.gameObject.SetActive(false);
            HoverArtwork(sheet, _chalk);

            Judge.Total = Mathf.Max(1, _segments.Count);
        }

        // ---------------- 涂 ----------------

        protected override void TickBoard(float dt)
        {
            Vector2 local;
            var inside = MiniGameUIKit.TryGetLocalPoint(Body, Input.mousePosition, out local);

            PositionChalk(inside, local);

            if (inside && Input.GetMouseButton(0))
            {
                if (_hasLastPaint) Stamp(_lastPaint, local);
                else Stamp(local, local);
                _lastPaint = local;
                _hasLastPaint = true;
                Flush();
            }
            else
            {
                _hasLastPaint = false;
            }

            _sampleTimer += dt;
            if (_sampleTimer < SampleInterval) return;
            _sampleTimer = 0f;
            SampleCoverage();
        }

        void PositionChalk(bool inside, Vector2 local)
        {
            if (_chalk == null) return;
            _chalk.gameObject.SetActive(inside);
            if (inside) _chalk.anchoredPosition = local;
        }

        /// <summary>胶囊形笔刷：连接上一帧与这一帧，避免快速拖动留下断续圆点（§10.3）。</summary>
        void Stamp(Vector2 from, Vector2 to)
        {
            for (var i = 0; i < _segments.Count; i++)
            {
                var seg = _segments[i];
                if (!seg.Rect.Overlaps(new Rect(
                        Mathf.Min(from.x, to.x) - BrushRadius, Mathf.Min(from.y, to.y) - BrushRadius,
                        Mathf.Abs(to.x - from.x) + BrushRadius * 2f, Mathf.Abs(to.y - from.y) + BrushRadius * 2f)))
                    continue;

                PaintSegment(i, seg, from, to);
            }
        }

        void PaintSegment(int index, SegmentView seg, Vector2 from, Vector2 to)
        {
            var band = index * MaskSize * MaskSize;

            // 128×128 遮罩映到 968×148 的长纸带。只用遮罩坐标筛候选，
            // 实际着墨按画面坐标量距离，否则笔刷在纵向会被压成约 11 像素。
            var step = seg.Rect.size / MaskSize;
            var min = Vector2.Min(from, to) - Vector2.one * BrushRadius - seg.Rect.min;
            var max = Vector2.Max(from, to) + Vector2.one * BrushRadius - seg.Rect.min;
            var minX = Mathf.Max(0, Mathf.FloorToInt(min.x / step.x));
            var maxX = Mathf.Min(MaskSize - 1, Mathf.FloorToInt(max.x / step.x));
            var minY = Mathf.Max(0, Mathf.FloorToInt(min.y / step.y));
            var maxY = Mathf.Min(MaskSize - 1, Mathf.FloorToInt(max.y / step.y));

            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var slot = band + y * MaskSize + x;
                    if (_painted[slot]) continue;
                    var p = seg.Rect.min + new Vector2((x + .5f) * step.x, (y + .5f) * step.y);
                    if (DistanceToSegment(p, from, to) > BrushRadius) continue;

                    _painted[slot] = true;
                    _count[index]++;
                    _pixels[slot] = new Color32(0x19, 0x4D, 0x65, 255);
                }
            }
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var len = ab.sqrMagnitude;
            if (len < 0.0001f) return Vector2.Distance(p, a);
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len);
            return Vector2.Distance(p, a + ab * t);
        }

        void Flush()
        {
            if (_tex == null) return;
            _tex.SetPixels32(_pixels);
            _tex.Apply(false);
        }

        void SampleCoverage()
        {
            var total = MaskSize * MaskSize;
            for (var i = 0; i < _segments.Count; i++)
            {
                var seg = _segments[i];
                if (seg.Done) continue;
                if (_count[i] / (float)total < Threshold) continue;

                seg.Done = true;
                if (seg.Rail != null)
                {
                    var label = seg.Rail.GetComponentInChildren<TMP_Text>();
                    if (label != null)
                    {
                        label.color = MiniGameTheme.Deep;   // 右栏只在这一刻变一次（§10.4）
                        label.alpha = 1f;
                    }
                }
                FlashHighlight(seg.HintArea, MiniGameTheme.Yellow, 2);
                Judge.Advance();
            }
        }

        protected override JudgeResult OnJudge()
        {
            // T5 没有落位：进度由覆盖率轮询直接写入 Judge
            return JudgeResult.No("rubbing-uses-coverage");
        }

        // ---------------- 提示 ----------------

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;
            for (var i = 0; i < _segments.Count; i++)
            {
                if (_segments[i].Done) continue;
                ShowHighlight(_segments[i].HintArea, MiniGameTheme.Blue, 3f, 4f);
            }
        }

        // ---------------- 进度：遮罩整张存 PNG ----------------

        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(progress.MaskBase64)) return;
            byte[] png;
            try { png = System.Convert.FromBase64String(progress.MaskBase64); }
            catch { return; }
            if (png == null || png.Length == 0) return;

            var saved = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!saved.LoadImage(png) || saved.width != _tex.width || saved.height != _tex.height) return;
                _pixels = saved.GetPixels32();
            }
            finally { Destroy(saved); }

            System.Array.Clear(_painted, 0, _painted.Length);
            var total = MaskSize * MaskSize;
            int completed = 0;
            for (var i = 0; i < _segments.Count; i++)
            {
                var band = i * total;
                var count = 0;
                for (var p = 0; p < total; p++)
                {
                    if (_pixels[band + p].a < 128) continue;
                    _painted[band + p] = true;
                    count++;
                }
                _count[i] = count;
                var done = count / (float)total >= Threshold;
                _segments[i].Done = done;
                if (done) completed++;
                if (done && _segments[i].Rail != null)
                {
                    var label = _segments[i].Rail.GetComponentInChildren<TMP_Text>();
                    if (label != null)
                    {
                        label.color = MiniGameTheme.Deep;
                        label.alpha = 1f;
                    }
                }
            }
            Flush();
            // 避免正好在两次 0.1 秒采样之间退出，图层已完成却永远少一分。
            Judge.SetDone(completed);
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            try
            {
                var png = _tex.EncodeToPNG();
                progress.MaskBase64 = System.Convert.ToBase64String(png);
            }
            catch
            {
                progress.MaskBase64 = null;
            }
            return progress;
        }
    }
}
