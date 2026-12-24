using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    /// <summary>
    /// T4 观察图拼合（§9）。只有 Q19 一局，但它有两段：拼图 → 选方向。
    ///
    /// 右栏待选块与答案格分别编号，主区格号始终对应画面顺序。
    /// 仅正确图块锁定并计分。六块拼合后仍须在现场指认方向。
    /// </summary>
    public sealed class JigsawBoard : MiniGameBoard
    {
        sealed class TileView
        {
            public int Index;
            public RectTransform Rect;
            public MiniGamePiece Piece;
            /// <summary>在线索集里的位置（RailSlots 局部坐标）。</summary>
            public Vector2 RailPos;
            public bool Locked;
        }

        sealed class CellView
        {
            public int Index;
            public RectTransform Rect;
            public Vector2 Center;
            public bool Filled;
            public TMP_Text RailLabel;
        }

        /// <summary>格间距。拼图要「块与块之间有缝」，缝同时也是对位不齐的容忍带。</summary>
        const float CellGap = 8f;

        /// <summary>主区四周留白：格子方阵在留白之内取最大。</summary>
        const float BoardPadding = 24f;

        /// <summary>线索集里图块的边长。两列塞进 124 宽的便签内卡，单格约 59，缩略图取 52。</summary>
        const float ThumbSide = 52f;

        const int RailColumns = 2;

        readonly List<TileView> _tiles = new List<TileView>();
        readonly List<CellView> _cells = new List<CellView>();
        // 固定打乱顺序，退出再进时，未拼图块仍在原来的槽位。
        static readonly int[] RailOrder = { 4, 2, 5, 1, 0, 3 };
        bool _phase2;
        RectTransform _choiceRoot;
        RectTransform _route;
        RectTransform _coopButton;
        TMP_Text _question;

        /// <summary>放入格子后的图块尺寸（= 一个格子的大小，铺满，不留边框）。</summary>
        Vector2 _tileFull = new Vector2(200f, 200f);

        protected override string FooterText { get { return _phase2 ? "沿足印判断方向" : "拼合 ｜ 从线索集拖出图块 · 放进正确位置"; } }

        /// <summary>这一局的右栏装的是待拼的素材，不叫「已发现」。</summary>
        protected override string RailTitle { get { return "线索集"; } }

        /// <summary>
        /// 图块的「家」在右栏，不在主区。基类那条弹回主区坐标的补间会把块送回画外，
        /// 所以关掉它，改在 OnReject 里自己挂回槽位。
        /// </summary>
        protected override bool ReturnHomeOnReject { get { return false; } }

        // ---------------- 构建 ----------------

        protected override void BuildBoard()
        {
            BuildCells();
            BuildTiles();
            Judge.Total = Mathf.Max(1, _cells.Count);
        }

        void BuildCells()
        {
            var n = Content.Slots.Length;
            if (n == 0) return;

            int cols, rows;
            float side;
            FitGrid(n, out cols, out rows, out side);
            _tileFull = new Vector2(side, side);

            var gridW = cols * side + (cols - 1) * CellGap;
            var gridH = rows * side + (rows - 1) * CellGap;
            var ox = (MiniGameTheme.Body.width - gridW) * 0.5f;
            var oy = (MiniGameTheme.Body.height - gridH) * 0.5f;

            for (var i = 0; i < n; i++)
            {
                var spec = Content.Slots[i];
                var col = i % cols;
                var row = i / cols;
                var x = ox + col * (side + CellGap);
                var y = oy + row * (side + CellGap);

                var rect = MiniGameUIKit.Panel(Body, "Cell_" + spec.Id,
                    MiniGameTheme.Alpha(MiniGameTheme.Deep, 0.10f), 6f, true);
                MiniGameUIKit.SetArtwork(rect, "MiniGameArt/T4-C_9s", true);
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    BodyPoint(x, y), new Vector2(side, side));

                var center = BodyPoint(x + side * 0.5f, y + side * 0.5f);
                AddTarget(new DropTarget
                {
                    Id = spec.Id,
                    Shape = DropShape.GridCell,
                    Center = center,
                    Rect = new Rect(x, -y - side, side, side),
                    PredictRatio = 0.35f,
                });

                var mark = MiniGameUIKit.Label(rect, "Num", 24f, MiniGameTheme.Alpha(MiniGameTheme.Deep, 0.28f));
                MiniGameUIKit.Stretch(mark.rectTransform);
                mark.text = (i + 1).ToString();

                // 答案方位只在落位后显示，未放置的图块由纹路来辨认。
                var slot = AddRailSlot("", RailIndex(i), RailColumns);
                var railText = slot != null ? slot.GetComponentInChildren<TMP_Text>() : null;
                if (railText != null)
                {
                    railText.alignment = TextAlignmentOptions.Center;
                    railText.fontSize = 14f;
                    MiniGameUIKit.Place(railText.rectTransform, Vector2.one * .5f, Vector2.one * .5f,
                        Vector2.zero, slot.sizeDelta - Vector2.one * 4f);
                }

                _cells.Add(new CellView
                {
                    Index = i,
                    Rect = rect,
                    Center = center,
                    RailLabel = railText,
                });
            }
        }

        /// <summary>
        /// 在主区里找一个「格子尽量大、且是正方形」的行列组合。
        /// 正方形是硬要求：拼图块的真实素材是照片，非正方格子会把照片压扁，
        /// 而线索集里的缩略图是按同一比例缩的，压扁就对不上。
        /// </summary>
        void FitGrid(int n, out int cols, out int rows, out float side)
        {
            var w = MiniGameTheme.Body.width - BoardPadding * 2f;
            var h = MiniGameTheme.Body.height - BoardPadding * 2f;

            cols = n;
            rows = 1;
            side = 0f;
            var best = float.MinValue;

            for (var c = 1; c <= n; c++)
            {
                var r = (n + c - 1) / c;
                var sx = (w - CellGap * (c - 1)) / c;
                var sy = (h - CellGap * (r - 1)) / r;
                var s = Mathf.Min(sx, sy);
                if (s <= 0f) continue;

                // 空格子要扣分：同样大的情况下，优先能刚好排满的组合
                var score = s - (c * r - n) * 20f;
                if (score <= best) continue;

                best = score;
                cols = c;
                rows = r;
            }

            // best 里混进了扣分项，最后按选中的组合重算一次真实边长
            side = Mathf.Min((w - CellGap * (cols - 1)) / cols,
                (h - CellGap * (rows - 1)) / rows);
            side = Mathf.Max(48f, Mathf.Floor(side));
        }

        int RailIndex(int tileIndex)
        {
            return Content.Slots.Length == RailOrder.Length ? RailOrder[tileIndex] : tileIndex;
        }

        void BuildTiles()
        {
            // 块数跟着格子走：一个格子必须正好有一块，少一块这局就拼不完
            var n = _cells.Count;
            if (n == 0) return;

            var slotSize = RailSlotSize(RailColumns);
            var thumb = new Vector2(ThumbSide, ThumbSide);

            for (var i = 0; i < n; i++)
            {
                var topLeft = RailSlotTopLeft(RailIndex(i), RailColumns);
                var railPos = topLeft + new Vector2(slotSize.x, -slotSize.y) * .5f;

                var rect = MiniGameUIKit.Panel(RailSlots, "Tile_" + i, MiniGameTheme.Yellow, 6f, true);
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), railPos, thumb);

                MiniGameUIKit.SetArtwork(rect, "MiniGameArt/M08_piece" + (i + 1));

                var piece = AddPiece("t" + i, rect, railPos);   // 起手就在槽里
                piece.MinHitSize = 64f;

                _tiles.Add(new TileView
                {
                    Index = i,
                    Rect = rect,
                    Piece = piece,
                    RailPos = railPos,
                });
            }
        }

        // ---------------- 起手：从线索集把块抽出来 ----------------

        /// <summary>指针落在主区或右栏都算合法起点（右栏里才有待拼的块）。</summary>
        protected override bool TryPickupPoint(out Vector2 local)
        {
            if (_phase2) { local = Vector2.zero; return false; }
            return PointerInBodyOrRail(out local);
        }

        /// <summary>
        /// 主区 ∪ 右栏，返回的坐标**一律是 Body 局部**。
        ///
        /// 之前栏内分支直接返回 `RailSlots` 的局部坐标，却被当作主区坐标去钳制——
        /// 栏坐标只有 0~259 × 0~−380，落到主区里就是左上角那一块，
        /// 所以图块一抓起来就跑去了主区角上，要等指针进主区才开始跟手。
        /// </summary>
        bool PointerInBodyOrRail(out Vector2 local)
        {
            if (TryBodyPointer(out local)) return true;

            Vector2 rail;
            if (!MiniGameUIKit.ScreenToLocal(RailSlots, Input.mousePosition, out rail)) return false;
            if (RailSlots == null || !RailSlots.rect.Contains(rail)) return false;
            return MiniGameUIKit.ScreenToLocal(Body, Input.mousePosition, out local);
        }

        protected override bool TryBeginCarry(Vector2 bodyLocal)
        {
            if (_phase2) return false;
            Vector2 railLocal;
            if (!MiniGameUIKit.TryGetLocalPoint(RailSlots, Input.mousePosition, out railLocal)) return false;
            for (var i = _tiles.Count - 1; i >= 0; i--)
            {
                var tile = _tiles[i];
                if (tile.Locked || tile.Rect.parent != RailSlots || !HitTest(tile.Piece, railLocal)) continue;
                DragToBody(tile);
                BeginCarry(tile.Piece, bodyLocal);
                return true;
            }
            return false;
        }

        /// <summary>把块从线索集挂到主区，并放大成格子大小——「抽出来」这个动作得看得见。</summary>
        void DragToBody(TileView tile)
        {
            var rect = tile.Rect;
            var world = rect.position;
            rect.SetParent(Body, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = _tileFull;
            rect.localScale = Vector3.one;
            rect.position = world;
            tile.Piece.Handle.Area = Body;
            tile.Piece.Handle.SmoothTime = MiniGameMotion.FollowSmoothTimeJigsaw;
        }

        /// <summary>挂回线索集的原槽位。</summary>
        void DragToRail(TileView tile)
        {
            var rect = tile.Rect;
            rect.SetParent(RailSlots, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(ThumbSide, ThumbSide);
            rect.anchoredPosition = tile.RailPos;
            rect.localScale = Vector3.one;
            rect.localEulerAngles = Vector3.zero;
            tile.Piece.HomePos = tile.RailPos;
            tile.Piece.Handle.Area = RailSlots;
            tile.Piece.Handle.SyncTo(tile.RailPos);
        }

        // ---------------- 落位 ----------------

        protected override bool OnDrop(DropTarget target, CarryHandle handle)
        {
            if (_phase2 || target == null || handle == null) return false;
            var index = CellIndexOf(target.Id);
            var tile = FindTile(handle.Id);
            return tile != null && !tile.Locked && tile.Index == index && !_cells[index].Filled;
        }

        protected override JudgeResult OnJudge()
        {
            if (!OnDrop(LastTarget, LastHandle)) return JudgeResult.No("jigsaw-mismatch");
            LockTile(FindTile(LastHandle.Id));
            return JudgeResult.Yes(LastTarget.Id);
        }

        void LockTile(TileView tile)
        {
            if (tile.Locked) return;
            var cell = _cells[tile.Index];
            if (tile.Rect.parent != Body) DragToBody(tile);
            tile.Locked = true;
            cell.Filled = true;
            tile.Piece.HomePos = cell.Center;
            tile.Piece.Placed = true;
            tile.Piece.Handle.SyncTo(cell.Center);
            tile.Rect.GetComponent<Image>().raycastTarget = false;
            if (cell.RailLabel == null) return;
            cell.RailLabel.text = "✓\n" + Content.Slots[cell.Index].Label;
            cell.RailLabel.color = MiniGameTheme.DarkGreen;
        }

        protected override void OnPieceClick(MiniGamePiece piece)
        {
            if (piece == null) return;
            var tile = FindTile(piece.Id);
            if (tile != null && !tile.Locked) DragToRail(tile);
        }

        protected override void OnReject(DropTarget target, CarryHandle handle)
        {
            if (handle == null) return;
            var tile = FindTile(handle.Id);
            if (tile == null || tile.Locked) return;
            DragToRail(tile);
            if (target != null) FlashHighlight(tile.Rect, MiniGameTheme.Orange, 2);
        }

        int CellIndexOf(string id)
        {
            for (var i = 0; i < _cells.Count; i++)
                if (Content.Slots[i].Id == id) return i;
            return -1;
        }

        TileView FindTile(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (var i = 0; i < _tiles.Count; i++)
                if (_tiles[i].Piece.Id == id) return _tiles[i];
            return null;
        }

        // ---------------- 第二阶段：方向选择 ----------------

        protected override void OnJudgeCompleted(JudgeStep step)
        {
            if (IsFinished || _phase2) return;
            _phase2 = true;
            SetTransition(true);
            StartCoroutine(PhaseTwoRoutine());
        }

        // 全景中最近的一枚脚印沿用六块原图，原图 789×526，按 30% 放入透视场景。
        // 将它与刚拼好的图案对准后再拉远，缩放轴始终落在同一枚鞋印上。
        static readonly Vector2 PrintCenter = new Vector2(645f, -540f);
        const float PrintWidth = 789f * .30f;

        System.Collections.IEnumerator PhaseTwoRoutine()
        {
            yield return new WaitForSecondsRealtime(.5f);
            CreateRoute();
            var image = _route.GetComponent<Image>();
            var center = BodyPoint(MiniGameTheme.Body.width * .5f, MiniGameTheme.Body.height * .5f);
            var startScale = _tileFull.x * 3f / PrintWidth;
            const float duration = 2.8f;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                var close = Mathf.SmoothStep(0f, 1f, t / .38f);
                for (var i = 0; i < _tiles.Count; i++)
                {
                    var cell = _cells[i].Center;
                    var joined = center + (cell - center) * (_tileFull.x / (_tileFull.x + CellGap));
                    _tiles[i].Rect.anchoredPosition = Vector2.Lerp(cell, joined, close);
                }
                var opacity = Mathf.SmoothStep(0f, 1f, (t - .3f) / .52f);
                image.color = new Color(1f, 1f, 1f, opacity);
                var travel = Mathf.SmoothStep(0f, 1f, (t - .8f) / (duration - .8f));
                var zoom = Mathf.Pow(startScale, 1f - travel);
                _route.localScale = new Vector3(zoom, zoom, 1f);
                // 平移与缩放同步，画框下缘全程在图内。
                _route.anchoredPosition = Vector2.Lerp(PrintCenter, center, (zoom - 1f) / (startScale - 1f));
                yield return null;
            }
            BuildChoice();
            SetTransition(false);
        }

        void CreateRoute()
        {
            if (_choiceRoot != null) return;
            _choiceRoot = MiniGameUIKit.Node(Root, "Choice");
            MiniGameUIKit.PlaceArtFit(_choiceRoot, MiniGameTheme.Body, MiniGameLayout.BodyArea);
            // 路图只占插画框，层级始终位于退出确认和重听面板下方。
            _choiceRoot.SetSiblingIndex(Body.GetSiblingIndex() + 1);
            _choiceRoot.gameObject.AddComponent<RectMask2D>();
            _route = MiniGameUIKit.SpriteArt(_choiceRoot, "Route", "MiniGameArt/T4_route", Color.white);
            var size = MiniGameTheme.Body.size;
            var pivot = new Vector2(PrintCenter.x / size.x, 1f + PrintCenter.y / size.y);
            MiniGameUIKit.Place(_route, Vector2.up, pivot, PrintCenter, size);
        }

        void BuildChoice()
        {
            if (_coopButton != null) return;
            _phase2 = true;
            CreateRoute();
            _route.anchoredPosition = PrintCenter;
            _route.localScale = Vector3.one;
            _route.GetComponent<Image>().color = Color.white;
            Body.gameObject.SetActive(false);
            if (FooterLabel != null) FooterLabel.text = MiniGameText.T(FooterText);

            var panel = MiniGameUIKit.Panel(_choiceRoot, "Question",
                MiniGameTheme.Alpha(MiniGameTheme.Cream, .93f), 20f);
            MiniGameUIKit.Place(panel, Vector2.up, Vector2.one * .5f,
                BodyPoint(MiniGameTheme.Body.width * .5f, 55f), new Vector2(470f, 68f));
            _question = MiniGameUIKit.Label(panel, "Ask", 27f, MiniGameTheme.Deep);
            MiniGameUIKit.Stretch(_question.rectTransform);
            _question.text = MiniGameText.T("脚印朝哪边走？");

            // 两个路标齐底，避开鸡舍门口的小鸡、桥面和最后一段足印。
            MakeDirection("往红顶屋", BodyPoint(220f, 552f), false);
            _coopButton = MakeDirection("往鸡舍", BodyPoint(1065f, 552f), true);
        }

        RectTransform MakeDirection(string caption, Vector2 center, bool correct)
        {
            var card = MiniGameUIKit.Btn(_choiceRoot, "Dir_" + caption, MiniGameText.T(caption),
                MiniGameTheme.Cream, MiniGameTheme.Deep, 25f, 15f);
            var rect = (RectTransform)card.transform;
            MiniGameUIKit.Place(rect, Vector2.up, Vector2.one * .5f, center, new Vector2(284f, 76f));
            var tip = MiniGameUIKit.Panel(rect, "Pointer", MiniGameTheme.Cream, 0f);
            MiniGameUIKit.Place(tip, new Vector2(.5f, 1f), Vector2.one * .5f,
                new Vector2(0f, -4f), Vector2.one * 28f);
            tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tip.SetAsFirstSibling();

            card.onClick.AddListener(() =>
            {
                if (InputLocked || !Judge.IsComplete) return;
                if (correct) MarkComplete();
                else
                {
                    _question.text = MiniGameText.T("再沿足印看一次");
                    FlashHighlight(rect, MiniGameTheme.Orange, 2);
                }
            });
            return rect;
        }

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;
            if (_phase2)
            {
                if (_coopButton != null) ShowHighlight(_coopButton, MiniGameTheme.Yellow, 3f);
                return;
            }
            for (var i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i].Locked) continue;
                ShowHighlight(_tiles[i].Rect, MiniGameTheme.Yellow, 3f);
                ShowHighlight(_cells[i].Rect, MiniGameTheme.Blue, 3f);
                return;
            }
        }

        // ---------------- 进度 ----------------

        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(progress.MaskBase64)) return;

            // 旧档可能在同一格叠了多块。只恢复唯一的正确配对，错块留在线索集。
            // “|1”代表正在选方向，绝不等于答对。先恢复阶段，再发出计数回调。
            var raw = MagnifierBoard.Csv(progress.MaskBase64);
            var pairs = raw.Split('|')[0].Split(',');
            foreach (var pair in pairs)
            {
                var kv = pair.Split('>');
                int tile, cell;
                if (kv.Length != 2 || !int.TryParse(kv[0], out tile) || !int.TryParse(kv[1], out cell)) continue;
                if (tile == cell && tile >= 0 && tile < _tiles.Count) LockTile(_tiles[tile]);
            }
            var count = _tiles.FindAll(tile => tile.Locked).Count;
            if (count == Judge.Total) BuildChoice();
            Judge.SetDone(count);
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            var pairs = new List<string>();
            for (var i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                if (tile.Locked) pairs.Add(tile.Index + ">" + tile.Index);
            }
            progress.MaskBase64 = MagnifierBoard.Encode(
                string.Join(",", pairs.ToArray()) + "|" + (_phase2 ? "1" : "0"));
            return progress;
        }
    }
}
