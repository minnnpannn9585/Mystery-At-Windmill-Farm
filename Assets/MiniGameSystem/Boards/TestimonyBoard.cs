using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    /// <summary>
    /// T7 证词归位（§12）。六局里用得最多的模板：Q01 / Q04 / Q05 / Q07 / Q08 / Q13。
    ///
    /// 判定比整数，不做语义理解：卡自带 SlotId，槽的 Id 与之一致就是对的（§12.4）。
    /// 排序题（Q07）只是把槽名换成「第一段 / 第二段 / 第三段」，判定同一条路，不写第二套。
    /// 干扰卡 SlotId 为空，拖进任何槽都弹回（§12.5）；一槽多卡由槽的 Capacity 决定。
    /// </summary>
    public sealed class TestimonyBoard : MiniGameBoard
    {
        sealed class SlotView
        {
            public MiniGameSlot Spec;
            public RectTransform Rect;
            public TMP_Text Name;
            public TMP_Text Mark;
            public RectTransform Rail;   // 右栏「已发现」对应槽：任务表单 3，完成时要同步点亮
            public TMP_Text RailLabel;
            public readonly List<string> Cards = new List<string>();
            public bool Full { get { return Cards.Count >= Mathf.Max(1, Spec.Capacity); } }
        }

        static readonly Vector2 CardSize = new Vector2(320f, 240f);
        const float CardRowY = 460f;               // 平铺时的卡片中心 y（美术坐标，y 向下）
        /// <summary>卡片横向铺排的可用宽度 = Body 全宽，别自己先留一刀边距。</summary>
        const float CardLayoutWidth = 1285f;
        /// <summary>平铺时允许的最大正间隙：2 张卡不要被推到纸的两头。</summary>
        const float MaxCardGap = 240f;
        /// <summary>
        /// 平铺时允许的最小间隙（负值 = 交叠）。5 张卡需要 -78.75 就能铺满全宽，
        /// 所以必须放得到 -96；只有连这个值都不够（6 张起）才切换到堆叠。
        /// </summary>
        const float MinCardGap = -96f;
        /// <summary>堆叠时卡心的最大步长。按可用宽度反推，避免又挤成中间一小撮。</summary>
        const float MaxStackStep = 140f;
        const float MinStackStep = 24f;
        const float StackCenterX = 642f;           // 堆叠中心 x（Body 内容坐标）
        const float StackCenterY = 468f;           // 堆叠中心 y

        // T7 待放置框：半透明黑底 + 白字。填充/完成态只在黑底上轻轻染色，
        // 不再用奶白/便签色盖住背景图（用户 2026-12-09 反馈）。
        static readonly Color EmptySlotColor = new Color(0f, 0f, 0f, 0.66f);
        static readonly Color FilledSlotColor = new Color(0.14f, 0.11f, 0.02f, 0.68f);
        static readonly Color DoneSlotColor = new Color(0.02f, 0.16f, 0.08f, 0.68f);

        readonly List<SlotView> _slots = new List<SlotView>();
        readonly Dictionary<string, RectTransform> _cardRect = new Dictionary<string, RectTransform>();
        readonly Dictionary<string, string> _slotOf = new Dictionary<string, string>();

        // ---------- 桌面堆叠（概念图：错落白卡 + 投影 + 悬浮置顶） ----------
        readonly List<RectTransform> _stackCards = new List<RectTransform>();
        readonly Dictionary<RectTransform, string> _rectToId = new Dictionary<RectTransform, string>();
        readonly Dictionary<string, float> _baseAngle = new Dictionary<string, float>();
        readonly Dictionary<string, Vector2> _basePos = new Dictionary<string, Vector2>();
        RectTransform _hoverCard;
        float _hoverT;
        int _stackBaseSibling = -1;
        int _debugSerial;
        MiniGameCard[] _originalCards;
        bool _stacked;

        /// <summary>当前卡数（Debug 菜单读它显示状态）。</summary>
        public int CardCount { get { return _stackCards.Count; } }

        /// <summary>当前是否处于错落堆叠（Debug 菜单文案与测试共用同一份判定）。</summary>
        public bool IsStacked { get { return _stacked; } }

        /// <summary>把 total 张卡平铺铺满全宽时所需的间隙。</summary>
        static float FlatGap(int total)
        {
            return total > 1 ? (CardLayoutWidth - total * CardSize.x) / (total - 1) : 0f;
        }

        /// <summary>
        /// 只有「铺满全宽所需的间隙比 MinCardGap 还小」才堆叠 ——
        /// 5 张需要 -78.75，大于 -96，所以继续平铺；6 张需要 -127，才收成堆叠。
        /// 阈值从卡数改成由几何推导，不再出现「一到 5 张就啪地缩成一团」。
        /// </summary>
        static bool ShouldStack(int total)
        {
            return total > 1 && FlatGap(total) < MinCardGap;
        }

        protected override string FooterText { get { return "归位 ｜ 拖动要点 · 放入对应位置"; } }

        /// <summary>T7 错误卡用柔和的渐入回位，不用弹性弹跳。</summary>
        protected override bool RejectUsesFade { get { return true; } }

        /// <summary>先闪红、闪烁完整播完才开始回位——严格「先闪后回」。</summary>
        protected override float RejectReturnDelay { get { return RejectFlashDuration(2); } }

        // ---------------- 建板 ----------------

        protected override void BuildBoard()
        {
            for (var i = 0; i < Content.Slots.Length; i++)
            {
                var spec = Content.Slots[i];
                // 待放置框改半透明黑：框内文字用纯白保证可读，同时尽量把背景图让给玩家看。
                var rect = MiniGameUIKit.Panel(Body, "Slot_" + spec.Id,
                    EmptySlotColor, 12f, true);
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    BodyPoint(spec.Pos.x, spec.Pos.y), spec.Size);

                // 九宫格只绘制框线，中心继续用各归位状态的深色底。
                var border = MiniGameUIKit.SpriteArt(rect, "Border", "MiniGameArt/T7-S_9s", Color.white);
                MiniGameUIKit.Stretch(border);
                var frame = border.GetComponent<Image>();
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;

                var name = MiniGameUIKit.Label(rect, "Name", 22f, Color.white);
                MiniGameUIKit.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -12f), new Vector2(spec.Size.x - 90f, 36f));
                name.enableAutoSizing = true;
                name.fontSizeMin = 15;
                name.fontSizeMax = 22;
                name.text = spec.Label;

                var mark = MiniGameUIKit.Label(rect, "Mark", 30f, MiniGameTheme.Yellow);
                MiniGameUIKit.Place(mark.rectTransform, Vector2.one, Vector2.one,
                    new Vector2(-12f, -12f), new Vector2(34f, 36f));
                mark.text = "";

                AddTarget(new DropTarget
                {
                    Id = spec.Id,
                    Shape = DropShape.Slot,
                    Center = BodyPoint(spec.Pos.x + spec.Size.x * 0.5f, spec.Pos.y + spec.Size.y * 0.5f),
                    Rect = ArtRect(spec.Pos, spec.Size),
                });

                var rail = AddRailSlot(spec.Label, i);
                var slotView = new SlotView
                {
                    Spec = spec,
                    Rect = rect,
                    Name = name,
                    Mark = mark,
                    Rail = rail,
                    RailLabel = rail != null ? rail.GetComponentInChildren<TMP_Text>() : null,
                };
                if (rail != null) rail.name = "Rail_" + spec.Id;
                _slots.Add(slotView);
            }

            BuildCards();

            // 判定总数 = 有效卡张数（不含干扰卡），不是槽数——一槽多卡时槽数会少一个
            Judge.Total = Mathf.Max(1, CountRealCards());
        }

        void BuildCards()
        {
            var cards = Content.Cards;
            // Debug 菜单会改写 Content.Cards，先留一份原始引用，退出本局时还原，避免污染下一局
            _originalCards = cards != null ? (MiniGameCard[])cards.Clone() : null;
            var n = cards != null ? cards.Length : 0;
            if (n == 0) return;

            _stacked = ShouldStack(n);
            // 仅打乱桌面座次。原始卡序用于 Q07 的首缺提示，不能在注册表上洗牌。
            var seats = new int[n];
            for (var i = 0; i < n; i++) seats[i] = i;
            if (n > 1 && !string.IsNullOrEmpty(DefId) && DefId.StartsWith("Q"))
            {
                for (var i = n - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    int swap = seats[j];
                    seats[j] = seats[i];
                    seats[i] = swap;
                }
                // 避免抽到原序。Q13 的前两卡同槽，仅互换这两卡也等于原序。
                bool ordered = true;
                for (var i = 0; i < n; i++)
                    if (cards[seats[i]].SlotId != cards[i].SlotId) { ordered = false; break; }
                if (ordered)
                {
                    int swap = seats[0];
                    seats[0] = seats[n - 1];
                    seats[n - 1] = swap;
                }
            }
            for (var i = 0; i < n; i++) CreateCard(cards[i], seats[i], n);
            if (_stackCards.Count > 0) _stackBaseSibling = _stackCards[0].GetSiblingIndex();
        }

        /// <summary>建一张卡：投影在最底层，卡面图标 / 文字在上；位置与角度走堆叠布局。</summary>
        void CreateCard(MiniGameCard card, int index, int total)
        {
            var rect = MiniGameUIKit.Panel(Body, "Card_" + card.Id, Color.clear, 0f, true);
            const string paper = "MiniGameArt/M13_card";
            var shadow = MiniGameUIKit.SpriteArt(rect, "Shadow", paper, new Color(0f, 0f, 0f, .22f));
            MiniGameUIKit.Stretch(shadow);
            shadow.anchoredPosition = new Vector2(8f, -10f);
            var face = MiniGameUIKit.SpriteArt(rect, "Paper", paper, Color.white);
            MiniGameUIKit.Stretch(face);

            // 图标位：有正式卡面图标（T7-01~18）就铺 sprite，否则退回黄色色块占位。
            RectTransform icon;
            if (!string.IsNullOrEmpty(card.IconPath) && Resources.Load<Sprite>(card.IconPath) != null)
            {
                icon = MiniGameUIKit.SpriteArt(rect, "Icon", card.IconPath, Color.white);
                MiniGameUIKit.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 46f), new Vector2(96f, 96f));
                if (DefId == "Q07")
                {
                    // 三张蛙证词只显示下半部的水波，隐藏原图上按顺序递增的刻痕。
                    var waves = icon.GetComponent<Image>();
                    waves.type = Image.Type.Filled;
                    waves.fillMethod = Image.FillMethod.Vertical;
                    waves.fillOrigin = (int)Image.OriginVertical.Bottom;
                    waves.fillAmount = .45f;
                    icon.anchoredPosition += Vector2.up * 22f;
                }
            }
            else
            {
                icon = MiniGameUIKit.Panel(rect, "Icon", MiniGameTheme.Alpha(MiniGameTheme.Yellow, 0.85f), 10f);
                MiniGameUIKit.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 46f), new Vector2(96f, 96f));
            }

            var text = MiniGameUIKit.Paragraph(rect, "Text", 22f, MiniGameTheme.Deep,
                TextAlignmentOptions.Center);
            MiniGameUIKit.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(CardSize.x - 32f, 96f));
            text.enableAutoSizing = true;
            text.fontSizeMax = 22f;
            text.fontSizeMin = 14f;
            text.text = card.Text;

            var center = CardSlotPosition(index, total);
            MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), center, CardSize);
            var angle = BaseAngle(index, total);
            rect.localEulerAngles = new Vector3(0f, 0f, angle);
            _baseAngle[card.Id] = angle;
            _basePos[card.Id] = center;

            AddPiece(card.Id, rect, center);
            _cardRect[card.Id] = rect;
            _rectToId[rect] = card.Id;
            _stackCards.Add(rect);
        }

        /// <summary>
        /// 第 index 张卡的位置。自适应策略（用户口径）：
        ///   · 平铺时用 Body 全宽，间隙按卡数连续收缩，5 张仍铺满整片主区；
        ///   · 只有所需间隙小于 MinCardGap（6 张起）才切成错落堆叠；
        ///   · 堆叠也按可用宽度反推步长，绝不缩回中间一小撮。
        /// </summary>
        Vector2 CardSlotPosition(int index, int total)
        {
            if (!_stacked)
            {
                var gap = Mathf.Clamp(FlatGap(total), MinCardGap, MaxCardGap);
                var row = total * CardSize.x + (total - 1) * gap;
                var startX = (MiniGameTheme.Body.width - row) * 0.5f;
                var cx = startX + index * (CardSize.x + gap) + CardSize.x * 0.5f;
                return BodyPoint(cx, CardRowY);
            }

            // 卡心可用跨度 = 全宽 - 一张卡宽；按卡数均分，再钳到 [24, 140]。
            // 7 张时 step≈140、中心跨度 840，整片卡宽约 1160，仍能看清卡面。
            var centerSpan = Mathf.Max(0f, CardLayoutWidth - CardSize.x);
            var step = Mathf.Clamp(centerSpan / Mathf.Max(1, total - 1), MinStackStep, MaxStackStep);
            var dx = (index - (total - 1) * 0.5f) * step;
            var jitterX = Noise(index, 3, -5f, 5f);
            var jitterY = Noise(index, 7, -3f, 6f);
            return BodyPoint(StackCenterX + dx + jitterX, StackCenterY + index * 2.5f + jitterY);
        }

        /// <summary>确定性伪随机：同一组卡每次重排得到同样的错落，便于回归测试。</summary>
        static float Noise(int index, int seed, float min, float max)
        {
            var v = Mathf.PerlinNoise(index * 2.71f + seed * 11.3f, seed * 5.17f + 0.37f);
            return Mathf.Lerp(min, max, v);
        }

        float BaseAngle(int index, int total)
        {
            // 平铺时卡要整齐摆放，随机错乱只在堆叠局出现。
            return _stacked ? Noise(index, total + 17, -7f, 7f) : 0f;
        }

        static Rect ArtRect(Vector2 pos, Vector2 size)
        {
            return new Rect(pos.x, -pos.y - size.y, size.x, size.y);
        }

        int CountRealCards()
        {
            var n = 0;
            for (var i = 0; i < Content.Cards.Length; i++)
                if (!string.IsNullOrEmpty(Content.Cards[i].SlotId)) n++;
            return n;
        }

        // ---------------- 堆叠的悬浮置顶 / 离开动画 ----------------

        protected override void TickBoard(float dt)
        {
            // 只有堆叠局、Play 态、手里没拿东西时才做悬浮；其余情况收掉悬浮态
            if (!_stacked || State != MiniGameState.Play || CarryingPiece != null)
            {
                ClearHover();
                return;
            }

            Vector2 local;
            // 不要求指针在 Body 内：桌面摆件可能已经拖到纸外，移回去也要能悬浮
            if (!MiniGameUIKit.ScreenToLocal(Body, Input.mousePosition, out local))
            {
                ClearHover();
                return;
            }

            // 从最上层往下找（渲染层级 = sibling index），命中第一张未归位的卡
            RectTransform hit = null;
            for (var i = Body.childCount - 1; i >= 0; i--)
            {
                var r = Body.GetChild(i) as RectTransform;
                if (r == null || !_rectToId.ContainsKey(r)) continue;
                var piece = FindPiece(_rectToId[r]);
                if (piece == null || piece.Placed || piece.Returning) continue;
                if (r.rect.Contains(local - r.anchoredPosition)) { hit = r; break; }
            }

            if (hit != _hoverCard) SetHover(hit);
            AnimateHover(dt);
        }

        void SetHover(RectTransform next)
        {
            if (_hoverCard != null)
            {
                RestoreCardLook(_hoverCard);
                RestoreStackOrder();
            }
            _hoverCard = next;
            _hoverT = 0f;
            // 鼠标移到哪张，哪张就绘制到最上层（离开时按创建顺序还原）
            if (next != null) next.SetAsLastSibling();
        }

        void ClearHover()
        {
            if (_hoverCard != null) SetHover(null);
        }

        void RestoreCardLook(RectTransform rect)
        {
            if (rect == null) return;
            rect.localScale = Vector3.one;
            string id;
            if (_rectToId.TryGetValue(rect, out id) && _baseAngle.ContainsKey(id))
                rect.localEulerAngles = new Vector3(0f, 0f, _baseAngle[id]);
        }

        void RestoreStackOrder()
        {
            if (_stackBaseSibling < 0) return;
            for (var i = 0; i < _stackCards.Count; i++)
            {
                var r = _stackCards[i];
                var index = _stackBaseSibling + i;
                if (r != null && r.parent == Body && index < Body.childCount)
                    r.SetSiblingIndex(index);
            }
        }

        void AnimateHover(float dt)
        {
            // 其他卡缓慢回到各自的基准角度 / 缩放
            for (var i = 0; i < _stackCards.Count; i++)
            {
                var r = _stackCards[i];
                if (r == null || r == _hoverCard) continue;
                string id;
                if (!_rectToId.TryGetValue(r, out id) || !_baseAngle.ContainsKey(id)) continue;
                r.localScale = Vector3.one * Mathf.MoveTowards(r.localScale.x, 1f, dt * 6f);
                var a = Mathf.MoveTowardsAngle(r.localEulerAngles.z, _baseAngle[id], dt * 120f);
                r.localEulerAngles = new Vector3(0f, 0f, a);
            }

            if (_hoverCard == null) return;
            _hoverT = Mathf.Clamp01(_hoverT + dt / 0.12f);
            var e = 1f - (1f - _hoverT) * (1f - _hoverT);
            _hoverCard.localScale = Vector3.one * Mathf.Lerp(1f, 1.075f, e);
            string hoverId;
            if (_rectToId.TryGetValue(_hoverCard, out hoverId) && _baseAngle.ContainsKey(hoverId))
            {
                // 悬浮时轻微旋转抖动，像手指碰了一下纸卡
                var wobble = Mathf.Sin(Time.unscaledTime * 17f) * 1.9f * e;
                _hoverCard.localEulerAngles = new Vector3(0f, 0f, _baseAngle[hoverId] + wobble);
            }
        }

        // ---------------- Debug：增减卡片（编辑器菜单调用） ----------------

        /// <summary>加一张混淆卡（无归属槽），并整体重排堆叠。</summary>
        public void DebugAddCard()
        {
            if (Content == null) return;
            ClearHover();
            _debugSerial++;
            var card = new MiniGameCard("dbg" + _debugSerial,
                "混淆线索 " + _debugSerial, null);
            var list = new List<MiniGameCard>(Content.Cards ?? new MiniGameCard[0]);
            list.Add(card);
            Content.Cards = list.ToArray();

            var total = list.Count;
            _stacked = ShouldStack(total);
            CreateCard(card, total - 1, total);
            ReflowStack();
        }

        /// <summary>删掉最后一张卡，并整体重排堆叠。至少保留 1 张。</summary>
        public void DebugRemoveCard()
        {
            if (Content == null || Content.Cards == null || Content.Cards.Length <= 1) return;
            if (_stackCards.Count <= 1) return;
            ClearHover();

            var last = Content.Cards[Content.Cards.Length - 1];
            var rect = RectOf(last.Id);
            if (rect != null)
            {
                _rectToId.Remove(rect);
                _stackCards.Remove(rect);
                Destroy(rect.gameObject);
            }
            _cardRect.Remove(last.Id);
            _baseAngle.Remove(last.Id);
            _basePos.Remove(last.Id);

            var piece = FindPiece(last.Id);
            if (piece != null) Pieces.Remove(piece);
            string placedSlot;
            if (_slotOf.TryGetValue(last.Id, out placedSlot))
            {
                var slot = FindSlot(placedSlot);
                if (slot != null) slot.Cards.Remove(last.Id);
                _slotOf.Remove(last.Id);
            }

            var list = new List<MiniGameCard>(Content.Cards);
            list.RemoveAt(list.Count - 1);
            Content.Cards = list.ToArray();
            _stacked = ShouldStack(list.Count);
            ReflowStack();
        }

        /// <summary>按新的卡数重新计算每张未归位卡的位置 / 角度。</summary>
        void ReflowStack()
        {
            var n = _stackCards.Count;
            for (var i = 0; i < n; i++)
            {
                var r = _stackCards[i];
                string id;
                if (r == null || !_rectToId.TryGetValue(r, out id)) continue;
                var piece = FindPiece(id);
                if (piece == null || piece.Placed) continue;

                var pos = CardSlotPosition(i, n);
                var angle = BaseAngle(i, n);
                _basePos[id] = pos;
                _baseAngle[id] = angle;
                piece.HomePos = pos;
                piece.Handle.SyncTo(pos);
                r.anchoredPosition = pos;
                r.localEulerAngles = new Vector3(0f, 0f, angle);
                r.localScale = Vector3.one;
            }
        }

        void OnDestroy()
        {
            // Debug 改的是注册表里那份 Content，出局时还原，下一局还是原始卡序
            if (_originalCards != null && Content != null) Content.Cards = _originalCards;
        }

        // ---------------- 交互 ----------------

        protected override void OnPieceClick(MiniGamePiece piece)
        {
            // 点击查看不应把整张卡片吸到指针上。
            if (piece != null) piece.Handle.SyncTo(piece.DragOrigin);
        }

        protected override bool OnDrop(DropTarget target, CarryHandle handle)
        {
            var card = Content.Card(handle != null ? handle.Id : null);
            if (card == null || target == null) return false;

            var rect = RectOf(card.Id);

            // 干扰卡：没有归属槽，拖到哪都弹回（§12.5）。不要求玩家主动丢弃。
            if (string.IsNullOrEmpty(card.SlotId))
            {
                if (rect != null) FlashHighlight(rect, MiniGameTheme.Orange, 2, restoreOnEnd: true);
                return false;
            }

            // 放错槽：闪红后复原 + 渐入回原位（§12.3）
            if (card.SlotId != target.Id)
            {
                if (rect != null) FlashHighlight(rect, MiniGameTheme.Orange, 2, restoreOnEnd: true);
                return false;
            }

            var slot = FindSlot(target.Id);
            if (slot == null) return false;

            // A confirmed statement is filed once. Q13 accepts two different
            // cards for the same event. Single-card slots retain their capacity.
            if (slot.Full || _slotOf.ContainsKey(card.Id))
            {
                if (rect != null) FlashHighlight(rect, MiniGameTheme.Orange, 2, restoreOnEnd: true);
                return false;
            }

            slot.Cards.Add(card.Id);
            _slotOf[card.Id] = slot.Spec.Id;
            PaintSlot(slot);

            FileCard(FindPiece(card.Id), slot);
            return true;
        }

        void FileCard(MiniGamePiece piece, SlotView slot)
        {
            if (piece == null) return;
            int seats = Mathf.Max(1, slot.Spec.Capacity);
            float span = slot.Spec.Size.x / seats;
            const float header = 48f;
            var home = BodyPoint(slot.Spec.Pos.x + span * (slot.Cards.Count - .5f),
                slot.Spec.Pos.y + (slot.Spec.Size.y + header) * .5f);
            piece.HomePos = home;
            piece.Handle.SyncTo(home);
            piece.Placed = true;
            // 缩成槽标题下的短卡，保留证词、勾选与双卡槽的两张独立卡面。
            float width = Mathf.Min(CardSize.x, span - 16f);
            float height = slot.Spec.Size.y - header - 18f;
            piece.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            piece.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            var icon = piece.Rect.Find("Icon") as RectTransform;
            if (icon) MiniGameUIKit.Place(icon, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
                new Vector2(0, DefId == "Q07" ? 4f : -9f), Vector2.one * 43f);
            var label = piece.Rect.Find("Text") as RectTransform;
            if (label) MiniGameUIKit.Place(label, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(0, 11f), new Vector2(width - 24f, height - 64f));
        }

        protected override JudgeResult OnJudge()
        {
            // 能走到这里的落位已经过了 OnDrop 的校验，直接算一步
            return JudgeResult.Yes(LastHandle != null ? LastHandle.Id : null);
        }

        MiniGamePiece FindPiece(string id)
        {
            for (var i = 0; i < Pieces.Count; i++)
                if (Pieces[i] != null && Pieces[i].Id == id) return Pieces[i];
            return null;
        }

        RectTransform RectOf(string cardId)
        {
            RectTransform rect;
            return _cardRect.TryGetValue(cardId, out rect) ? rect : null;
        }

        SlotView FindSlot(string id)
        {
            for (var i = 0; i < _slots.Count; i++)
                if (_slots[i].Spec.Id == id) return _slots[i];
            return null;
        }

        void PaintSlot(SlotView slot)
        {
            if (slot == null) return;
            var filled = slot.Cards.Count > 0;
            var done = slot.Full;
            // 黑底框内文字一律纯白，才不会被背景压掉可读性。
            slot.Name.color = Color.white;
            slot.Mark.text = done ? "✓" : "";
            slot.Mark.color = done ? MiniGameTheme.Green : MiniGameTheme.Yellow;
            var slotColor = done ? DoneSlotColor : filled ? FilledSlotColor : EmptySlotColor;
            if (slot.Rect != null)
            {
                // 槽位是梯形 TrapezoidGraphic（非 Image），按 Graphic 基类染色才能生效。
                var graphic = slot.Rect.GetComponent<UnityEngine.UI.Graphic>();
                if (graphic != null) graphic.color = slotColor;
            }
            // 任务表单 3：右栏「已发现」对应槽必须与主区槽同步点亮。
            // 右栏在便签上，沿用便签色系；只有主区待放置框改黑透明白字。
            if (slot.Rail != null)
            {
                var baseColor = Color.Lerp(
                    MiniGameTheme.NoteColor(Def != null ? Def.Template : MiniGameTemplate.Debug),
                    MiniGameTheme.Cream, 0.42f);
                var railColor = done
                    ? Color.Lerp(baseColor, MiniGameTheme.Green, 0.42f)
                    : filled
                        ? Color.Lerp(baseColor, MiniGameTheme.Yellow, 0.34f)
                        : baseColor;
                var railGraphic = slot.Rail.GetComponent<UnityEngine.UI.Graphic>();
                if (railGraphic != null) railGraphic.color = railColor;
                if (slot.RailLabel != null)
                {
                    slot.RailLabel.text = done ? "✓ " + slot.Spec.Label : slot.Spec.Label;
                    slot.RailLabel.color = done ? MiniGameTheme.Deep : MiniGameTheme.Grey;
                }
            }
        }

        // ---------------- 提示 ----------------

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;

            // 二级先给本局指定线索，已归位后才按原序补缺。Q07 始终提示首缺。
            string preferred = null;
            switch (DefId)
            {
                case "Q01": preferred = "this_morning"; break;
                case "Q04": preferred = "public"; break;
                case "Q05": preferred = "pond_frog"; break;
                case "Q08": preferred = "barn_roof"; break;
                case "Q13": preferred = "last_night"; break;
            }
            MiniGameCard next = null;
            for (var i = 0; i < Content.Cards.Length; i++)
            {
                var card = Content.Cards[i];
                if (string.IsNullOrEmpty(card.SlotId) || _slotOf.ContainsKey(card.Id)) continue;
                if (next == null || card.Id == preferred) next = card;
                if (card.Id == preferred) break;
            }
            if (next == null) return;
            ShowHighlight(RectOf(next.Id), MiniGameTheme.Yellow, 3f);
            var slot = FindSlot(next.SlotId);
            if (slot != null) ShowHighlight(slot.Rect, MiniGameTheme.Blue, 3f);
        }

        // ---------------- 进度 ----------------

        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(progress.MaskBase64)) return;
            // 旧档只有归位信息。新档在竖线后保存尚未入槽的桌面卡位。
            var parts = MagnifierBoard.Csv(progress.MaskBase64).Split('|');
            var pairs = parts[0].Split(';');
            for (var i = 0; i < pairs.Length; i++)
            {
                if (string.IsNullOrEmpty(pairs[i])) continue;
                var kv = pairs[i].Split('>');
                if (kv.Length != 2) continue;
                var slot = FindSlot(kv[1]);
                var piece = FindPiece(kv[0]);
                var spec = Content.Card(kv[0]);
                if (slot == null || piece == null || spec == null || spec.SlotId != kv[1] ||
                    slot.Full || _slotOf.ContainsKey(kv[0])) continue;

                slot.Cards.Add(kv[0]);
                _slotOf[kv[0]] = slot.Spec.Id;
                PaintSlot(slot);

                FileCard(piece, slot);
            }
            // 调试时增删卡片会改变整排间距。只有同一副卡才可复用桌面坐标。
            var positions = parts.Length > 1 ? parts[1].Split(';') : System.Array.Empty<string>();
            if (positions.Length + _slotOf.Count == Pieces.Count)
            {
                foreach (string token in positions)
                {
                    string id;
                    Vector2? point;
                    if (!SavedPiecePosition.TryRead(token, out id, out point) || !point.HasValue) continue;
                    var piece = FindPiece(id);
                    if (piece == null || piece.Placed) continue;
                    _basePos[id] = point.Value;
                    piece.HomePos = point.Value;
                    piece.Handle.SyncTo(point.Value);
                }
            }
            // Recover the number of distinct filed statements, including older saves.
            Judge.SetDone(_slotOf.Count);
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            var sb = new System.Text.StringBuilder();
            foreach (var slot in _slots)
            {
                foreach (string id in slot.Cards)
                {
                    if (sb.Length > 0) sb.Append(';');
                    sb.Append(id).Append('>').Append(slot.Spec.Id);
                }
            }
            var free = new List<string>();
            foreach (var piece in Pieces)
            {
                if (piece == null || piece.Placed || piece.Rect == null) continue;
                var point = piece.Returning || piece == CarryingPiece ? piece.DragOrigin : piece.Rect.anchoredPosition;
                free.Add(SavedPiecePosition.Encode(piece.Id, point));
            }
            if (free.Count > 0) sb.Append('|').Append(string.Join(";", free.ToArray()));
            progress.MaskBase64 = MagnifierBoard.Encode(sb.ToString());
            return progress;
        }
    }
}
