using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    /// <summary>
    /// T6 镊取物证（§11）。Q03（3 根黄绒毛）/ Q16（1 撮兽毛，两步）。
    ///
    /// 手势与其它模板不同：**按下即夹、松手即放**，中间没有「夹着东西想一想」的缓冲（§11.2）。
    /// 空夹只在按下的那一帧判一次——按住不放把夹子移到目标上也不会夹起，
    /// 否则会出现「拖着找目标、路过自动夹住」的黏滞感。
    ///
    /// 两局的计数口径不一样，靠 Def.Mode 分流，不硬塞一套公式（§11.3）：
    /// Step（Q16）：夹起 1/2 → 放入 2/2，盘外松手退回 0/2；
    /// Count（Q03）：只有放入才计分，夹起不动计数。
    /// </summary>
    public sealed class TweezerBoard : MiniGameBoard
    {
        sealed class ItemView
        {
            public MiniGameTarget Spec;
            public RectTransform Rect;
            public MiniGamePiece Piece;
            public Vector2 Home;
            public bool Inside;
        }

        static readonly Vector2 ItemSize = new Vector2(96f, 72f);

        readonly List<ItemView> _items = new List<ItemView>();
        Rect _dish;
        Vector2 _dishCenter;
        string _dishId;

        RectTransform _tweezer;
        Sprite _openTool;
        Sprite _closedTool;
        Image _toolArt;
        RectTransform _dishRect;
        float _tweezerAngle;
        float _lastPointerX;
        bool _emptyShown;
        float _emptyUntil;
        ItemView _pausedGrip;

        JudgeMode Mode { get { return Def != null ? Def.Mode : JudgeMode.Discrete; } }
        protected override bool KeepOnEmpty { get { return false; } }

        protected override string FooterText
        {
            get
            {
                return Mode == JudgeMode.Step
                    ? "镊取 ｜ 按住夹起 · 松手放入"
                    : "镊取 ｜ 按住夹起 · 松手放入 · 放入才算";
            }
        }

        protected override void BuildBoard()
        {
            // 观察盘（§11.5）：虚线圆的感觉用低透明度圆角块近似
            if (Content.Slots.Length > 0)
            {
                var dish = Content.Slots[0];
                _dishId = dish.Id;
                _dish = new Rect(dish.Pos.x, -dish.Pos.y - dish.Size.y, dish.Size.x, dish.Size.y);
                _dishCenter = new Vector2(dish.Pos.x + dish.Size.x * 0.5f, -dish.Pos.y - dish.Size.y * 0.5f);

                var plate = MiniGameUIKit.SpriteArt(Body, "Dish", "MiniGameArt/T6_dish", Color.white);
                _dishRect = plate;
                MiniGameUIKit.Place(plate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    BodyPoint(dish.Pos.x, dish.Pos.y), dish.Size);
                var hint = MiniGameUIKit.Label(plate, "Hint", 22f, MiniGameTheme.Alpha(MiniGameTheme.Deep, 0.55f));
                MiniGameUIKit.Stretch(hint.rectTransform);
                hint.text = dish.Label;

                AddTarget(new DropTarget
                {
                    Id = dish.Id,
                    Shape = DropShape.Rect,
                    Center = _dishCenter,
                    // 擦到盘边外沿也算放入（§11.5 的宽容）
                    Rect = new Rect(_dish.xMin - 12f, _dish.yMin - 12f, _dish.width + 24f, _dish.height + 24f),
                });
            }

            for (var i = 0; i < Content.Targets.Length; i++)
            {
                var spec = Content.Targets[i];
                var home = BodyPoint(spec.Pos.x, spec.Pos.y);

                var rect = MiniGameUIKit.Panel(Body, "Item_" + spec.Id,
                    MiniGameTheme.Alpha(new Color(0.86f, 0.72f, 0.42f), 1f), 36f, true);
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), home, ItemSize);

                // 19 文档 §11.2「便于辨认轮廓」：有目标贴图就铺一张，
                // 只有放入观察区并松手后才放大（用户 2026-12-09 反馈）；无贴图用色块 + 文字占位。
                if (!string.IsNullOrEmpty(spec.SpritePath) && Resources.Load<Sprite>(spec.SpritePath) != null)
                {
                    var art = MiniGameUIKit.SpriteArt(rect, "Art", spec.SpritePath, Color.white);
                    MiniGameUIKit.Stretch(art);
                    rect.GetComponent<Image>().color = Color.clear;
                }
                else
                {
                    var label = MiniGameUIKit.Label(rect, "Text", 18f, MiniGameTheme.Deep);
                    MiniGameUIKit.Stretch(label.rectTransform);
                    label.text = spec.Label;
                }

                var piece = AddPiece(spec.Id, rect, home, null, 0.04f);
                piece.Handle.MaxTilt = 6f;          // 挂在镊尖上的 ±6° 摆动（§11.4）
                piece.Handle.TiltPerVelocity = 0.05f;
                piece.MinHitSize = 64f;

                _items.Add(new ItemView { Spec = spec, Rect = rect, Piece = piece, Home = home });
                AddRailSlot(spec.Label, i, hiddenUntilFound: true);
            }

            // 镊子：按住才出现，不是常驻光标（§11.4）
            _tweezer = MiniGameUIKit.SpriteArt(Body, "Tweezer", "MiniGameArt/SP_W_tweezers_Q03Q16", Color.white);
            _toolArt = _tweezer.GetComponent<Image>();
            _openTool = _toolArt.sprite;
            _closedTool = Resources.Load<Sprite>("MiniGameArt/W06_closed");
            // 锚定镊尖，图形不拦截鼠标，也不参与拾取或放下判定。
            MiniGameUIKit.Place(_tweezer, new Vector2(0f, 1f), new Vector2(.17f, .07f),
                Vector2.zero, new Vector2(100f, 150f));
            _tweezer.gameObject.SetActive(false);

            Judge.Total = Mode == JudgeMode.Step ? 2 : Mathf.Max(1, _items.Count);
            Judge.Mode = Mode;   // 基类默认给 Discrete，这里同步成 Def 的 Mode（Q03=Count / Q16=Step）
        }

        // ---------------- 手势 ----------------

        /// <summary>放入观察区松手后的检视放大倍数（19 文档 §11.2：便于辨认轮廓）。</summary>
        const float InspectScale = 1.9f;

        protected override void OnCarryBegin(Vector2 local)
        {
            _emptyShown = false;
            if (_pausedGrip != null && CarryingPiece != _pausedGrip.Piece)
                _pausedGrip.Piece.Handle.SyncTo(_pausedGrip.Home);
            _pausedGrip = null;
            // 续局后盘外松手仍应退回最初的物证位置。
            var item = CarryingPiece == null ? null : FindItem(CarryingPiece.Id);
            if (item != null) item.Piece.DragOrigin = item.Home;
            _toolArt.sprite = _closedTool;
            _tweezer.SetAsLastSibling();
            _tweezer.gameObject.SetActive(true);
            _tweezer.anchoredPosition = local;
            _lastPointerX = Input.mousePosition.x;

            // 夹着的时候保持原尺寸（只保留基类 1.04 的起手反馈）；放大必须等松手落入观察区。

            // Step 模式：夹起就是 1/2
            if (Mode == JudgeMode.Step) Judge.SetDone(1);
        }

        protected override void OnPieceClick(MiniGamePiece piece)
        {
            if (piece == null || piece.Placed) return;
            // 轻点也有一次夹起，但没有落盘，必须同时撤销第一步和夹持状态。
            piece.Handle.SyncTo(piece.DragOrigin);
            OnReject(null, piece.Handle);
        }

        static Vector2 ClampTo(Rect rect, Vector2 point)
        {
            return new Vector2(Mathf.Clamp(point.x, rect.xMin, rect.xMax),
                Mathf.Clamp(point.y, rect.yMin, rect.yMax));
        }

        Vector2 DishPoint(Vector2 release)
        {
            // 保留真实落点。与已放入的绒毛重合时才就近错开，绝不移动旧物件。
            var p = ClampTo(_dish, release);
            const float spacing = 78f;
            if (HasSpace(p, spacing)) return p;
            var best = p;
            var distance = float.PositiveInfinity;
            for (var i = 0; i < _items.Count; i++)
            {
                if (!_items[i].Inside) continue;
                for (var j = 0; j < 24; j++)
                {
                    float angle = j * Mathf.PI / 12f;
                    var point = _items[i].Home + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (spacing + 1f);
                    float d = (point - p).sqrMagnitude;
                    if (d >= distance || !_dish.Contains(point) || !HasSpace(point, spacing)) continue;
                    distance = d;
                    best = point;
                }
            }
            return best;
        }

        bool HasSpace(Vector2 point, float spacing)
        {
            for (var i = 0; i < _items.Count; i++)
                if (_items[i].Inside && (_items[i].Home - point).sqrMagnitude < spacing * spacing)
                    return false;
            return true;
        }

        void PlaceItem(ItemView item, Vector2 point)
        {
            item.Home = point;
            item.Inside = true;
            item.Piece.HomePos = point;
            item.Piece.Placed = true;
            item.Piece.Handle.SyncTo(point);
            PaintRail(item, true);
        }

        protected override bool OnDrop(DropTarget target, CarryHandle handle)
        {
            if (target == null || handle == null) return false;
            if (target.Id != _dishId) return false;

            var item = FindItem(handle.Id);
            if (item == null || item.Inside) return false;
            _pausedGrip = null;
            _tweezer.gameObject.SetActive(false);
            // 跟手缓动滞后于鼠标，以通过判定的松手点为准。
            PlaceItem(item, DishPoint(LastHandle == handle ? LastDropPoint : handle.LocalPosition));

            // 任务表单 5：Count 模式（Q03）不能在这里自己 Advance。
            // 基类 ReleaseCarry 在 OnDrop 返回 true → OnJudge() 返回 Pass 后还会 Judge.Advance() 一次，
            // 之前这里再 Advance 一次 = 每根绒毛算两根，导致放 2 根就 3/3 完成。
            // 现在 Count 模式只认基类那唯一一次推进；Step 模式（Q16）走两阶段 SetDone，不受影响。
            if (Mode == JudgeMode.Step) Judge.SetDone(2);

            // 落入观察盘并松手后才放大检视：基类紧接着会把 scale 补间回 1f，
            // 这里起一个协程在补间结束后再放大，保证「夹着时不放大、入盘后才放大」。
            StartCoroutine(KeepInspectScale(item.Rect));

            return true;
        }

        System.Collections.IEnumerator KeepInspectScale(RectTransform rect)
        {
            // 等基类的 PickScale→1f 补间跑完再覆盖，否则会被它拽回去。
            yield return new WaitForSecondsRealtime(MiniGameMotion.PickDuration + 0.02f);
            if (rect != null) rect.localScale = Vector3.one * InspectScale;
        }

        protected override void OnReject(DropTarget target, CarryHandle handle)
        {
            _pausedGrip = null;
            _tweezer.gameObject.SetActive(false);
            // 盘外松手：Step 模式退回 0/2；Count 模式该件作废、不计分（§11.3 / §11.5）
            if (Mode == JudgeMode.Step) Judge.SetDone(0);
            var item = FindItem(handle != null ? handle.Id : null);
            if (item != null)
            {
                item.Inside = false;
                item.Piece.Placed = false;
                PaintRail(item, false);
            }
        }

        protected override void TickBoard(float dt)
        {
            // 读档时鼠标没有按住。保留夹持画面，重新按住后才继续跟手。
            if (_pausedGrip != null) return;
            // 镊子跟随指针
            Vector2 local;
            var inside = MiniGameUIKit.TryGetLocalPoint(Body, Input.mousePosition, out local);
            if (inside)
            {
                _tweezer.anchoredPosition = local;
                var dx = Input.mousePosition.x - _lastPointerX;
                _lastPointerX = Input.mousePosition.x;
                var target = Mathf.Clamp(-dx * 0.6f, -6f, 6f);
                _tweezerAngle = Mathf.Lerp(_tweezerAngle, target, 0.2f);
                _tweezer.localEulerAngles = new Vector3(0f, 0f, _tweezerAngle);
            }

            // 空夹：按下那一帧没夹到东西 → 夹子出现 0.15s 后淡出，本次按住不再尝试（§11.4）
            if (Input.GetMouseButtonDown(0) && CarryingPiece == null && inside && !ItemUnder(local))
            {
                _toolArt.sprite = _openTool;
                _tweezer.gameObject.SetActive(true);
                _tweezer.anchoredPosition = local;
                _emptyShown = true;
                _emptyUntil = Time.unscaledTime + 0.15f;
            }

            if (_emptyShown && Time.unscaledTime >= _emptyUntil && CarryingPiece == null)
            {
                _emptyShown = false;
                _tweezer.gameObject.SetActive(false);
            }

            // 松手后夹子随即消失，直到下一次按下
            if (CarryingPiece == null && !Input.GetMouseButton(0) && !_emptyShown)
                _tweezer.gameObject.SetActive(false);
        }

        bool ItemUnder(Vector2 local)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (item.Piece.Placed) continue;
                if (Vector2.Distance(local, item.Piece.Rect.anchoredPosition) <= 70f) return true;
            }
            return false;
        }

        int PlacedCount()
        {
            var n = 0;
            for (var i = 0; i < _items.Count; i++)
                if (_items[i].Inside) n++;
            return n;
        }

        ItemView FindItem(string id)
        {
            for (var i = 0; i < _items.Count; i++)
                if (_items[i].Piece.Id == id) return _items[i];
            return null;
        }

        void PaintRail(ItemView item, bool done)
        {
            var index = _items.IndexOf(item);
            if (RailSlots == null || index < 0 || index >= RailSlots.childCount) return;
            if (done) RevealRail(RailSlots.GetChild(index) as RectTransform);
            var label = RailSlots.GetChild(index).GetComponentInChildren<TMP_Text>();
            if (label == null) return;
            label.text = done ? "✓ " + item.Spec.Label : item.Spec.Label;
            label.color = done ? MiniGameTheme.DarkGreen : MiniGameTheme.Grey;
        }

        protected override JudgeResult OnJudge()
        {
            // 能走到这里的落位已经过 OnDrop 校验
            return JudgeResult.Yes(LastHandle != null ? LastHandle.Id : null);
        }

        // ---------------- 提示 ----------------

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;

            // 分阶段给：没夹起就点亮目标，夹起了就点亮观察盘（§11.7）
            if (CarryingPiece != null || _pausedGrip != null)
            {
                ShowHighlight(_dishRect, MiniGameTheme.Blue, 3f, 10f);
                return;
            }

            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Inside) continue;
                ShowHighlight(_items[i].Rect, MiniGameTheme.Yellow, 3f);
                if (Mode == JudgeMode.Count) ShowHighlight(_dishRect, MiniGameTheme.Blue, 3f, 10f);
                return;
            }
        }

        // ---------------- 进度 ----------------

        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null) return;
            var parts = MagnifierBoard.Csv(progress.MaskBase64).Split('|');
            var ids = parts[0].Split(',');
            string id;
            Vector2? point;
            for (var i = 0; i < ids.Length; i++)
            {
                if (!SavedPiecePosition.TryRead(ids[i], out id, out point)) continue;
                var item = FindItem(id);
                if (item == null || item.Inside) continue;
                PlaceItem(item, point.HasValue ? ClampTo(_dish, point.Value) : DishPoint(_dishCenter));
                if (item.Rect != null) item.Rect.localScale = Vector3.one * InspectScale;
            }
            if (parts.Length > 1 && SavedPiecePosition.TryRead(parts[1], out id, out point) && point.HasValue)
            {
                var item = FindItem(id);
                if (item != null && !item.Inside)
                {
                    _pausedGrip = item;
                    var p = ClampTo(Body.rect, point.Value);
                    item.Piece.Handle.SyncTo(p);
                    _toolArt.sprite = _closedTool;
                    _tweezer.anchoredPosition = p;
                    _tweezer.gameObject.SetActive(true);
                }
            }
            int placed = PlacedCount();
            Judge.SetDone(Mode == JudgeMode.Step ? (placed > 0 ? 2 : _pausedGrip != null ? 1 : 0) : placed);
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            var ids = new List<string>();
            for (var i = 0; i < _items.Count; i++)
                if (_items[i].Inside) ids.Add(SavedPiecePosition.Encode(_items[i].Piece.Id, _items[i].Home));
            var held = CarryingPiece != null ? CarryingPiece : _pausedGrip?.Piece;
            string grip = held != null && !held.Placed ? SavedPiecePosition.Encode(held.Id, held.Rect.anchoredPosition) : "";
            progress.MaskBase64 = MagnifierBoard.Encode(string.Join(",", ids.ToArray()) + "|" + grip);
            return progress;
        }
    }
}
