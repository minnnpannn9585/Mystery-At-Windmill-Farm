using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.Boards
{
    /// <summary>
    /// T3 翻转查验（§8）。Q12（白石双面）/ Q02（炭块）/ Q15（碗）/ Q18（桶）。
    ///
    /// 物件分别沿自己的观察轴翻转。只有到达稳定观察角度的可见目标能拦截点击。
    /// </summary>
    public sealed class RotateBoard : MiniGameBoard
    {
        sealed class FaceView
        {
            public MiniGameFace Spec;
            public Image Skin;
        }

        sealed class TargetView
        {
            public MiniGameTarget Spec;
            public string FaceId;
            public RectTransform Rect;
            public Button Button;
            public CanvasGroup Group;
            public RectTransform Rail;
            public bool Confirmed;
            /// <summary>多物体模式：该目标属于哪个 FlipObjectView。</summary>
            public FlipObjectView Owner;
        }

        /// <summary>多物体翻转框架里的一个运行期物件实例（§8.10）。</summary>
        sealed class FlipObjectView
        {
            public MiniGameFlipObject Spec;
            public RectTransform Rect;
            public RectTransform FaceFront;
            public RectTransform FaceBack;
            public RectTransform Edge;
            public float Angle;
            public bool QuarterTurn { get { return Spec.Id == "charcoal"; } }
            public float Stop { get { return QuarterTurn ? 90f : 180f; } }
            public bool ShowingBack { get { return Angle > Stop * .5f; } }
            public bool IsDecoy { get { return Spec != null && Spec.IsDecoy; } }
        }

        static readonly Vector2 ObjectSize = new Vector2(460f, 400f);
        static readonly Vector2 Half = Vector2.one * .5f;

        readonly List<TargetView> _targets = new List<TargetView>();
        readonly List<FaceView> _faces = new List<FaceView>();

        // ---- 多物体模式（Q02 等）----
        readonly List<FlipObjectView> _objects = new List<FlipObjectView>();
        bool UseMulti { get { return Content != null && Content.FlipObjects != null && Content.FlipObjects.Length > 0; } }

        // 二级提示的临时视觉：W-04 弧形箭头（原型用 "↻" 占位）+ 每个未点物件各自的高亮框。
        // 箭头只淡入淡出不响应点击（美术文档 §5.4 选项 C）；已确认目标不参与、不高亮。
        readonly List<TargetHighlight> _hintHighlights = new List<TargetHighlight>();
        readonly List<GameObject> _hintArrows = new List<GameObject>();
        Coroutine _hintArrowRoutine;

        RectTransform _object;
        float _angle;
        bool _pressed;
        bool _dragging;
        bool _settling;
        Vector2 _pressPoint;
        float _startAngle;
        FlipObjectView _activeFlip;
        readonly List<RaycastResult> _hits = new List<RaycastResult>();

        bool Vertical { get { return DefId == "Q15"; } }
        float Stop { get { return Vertical ? 55f : 180f; } }
        bool ShowingBack { get { return _angle > Stop * .5f; } }
        bool Turning { get { return _dragging || _settling; } }
        Vector2 ObjectCenter { get { return BodyPoint(MiniGameTheme.Body.width * .5f, MiniGameTheme.Body.height * .5f - 20f); } }

        // 保留无背面资源的旧内容回退路径。
        const string BlankFaceResource = "MiniGameArt/SP_BlankView";

        protected override string FooterText { get { return Vertical ? "翻转 ｜ 上下拖动 · 点击细节" : "翻转 ｜ 左右拖动 · 点击细节"; } }

        protected override void BuildBoard()
        {
            if (UseMulti) { BuildMultiBoard(); return; }
            BuildSingleBoard();
        }

        void BuildSingleBoard()
        {
            _object = MiniGameUIKit.Panel(Body, "Object", Color.clear, 0f, true);
            MiniGameUIKit.Place(_object, Vector2.up, Half, ObjectCenter, ObjectSize);
            Hover(_object, () => !Turning);

            RectTransform front, back;
            if (DefId == "Q12B")
                front = MiniGameUIKit.Panel(_object, "FaceFront", Color.clear, 0f);
            else if (!string.IsNullOrEmpty(Content.ObjectSpritePath) &&
                Resources.Load<Sprite>(Content.ObjectSpritePath) != null)
                front = MiniGameUIKit.SpriteArt(_object, "FaceFront", Content.ObjectSpritePath, Color.white);
            else
                front = MiniGameUIKit.Panel(_object, "FaceFront", MiniGameTheme.Cream, 20f);
            back = MiniGameUIKit.SpriteArt(_object, "FaceBack",
                Content.ObjectBackSpritePath ?? BlankFaceResource, Color.white);
            front.pivot = back.pivot = Half;
            MiniGameUIKit.Stretch(front);
            MiniGameUIKit.Stretch(back);

            if (Def.Id == "Q12B")
            {
                // 正面沿用拨草时的整颗爱心石，背面才在镜像素石上绘制鬼脸。
                back.localScale = new Vector3(-1f, 1f, 1f);
                StoneSketchDrawing.Draw(back, true);
            }
            _faces.Add(new FaceView { Spec = FaceOf(false), Skin = front.GetComponent<Image>() });
            _faces.Add(new FaceView { Spec = FaceOf(true), Skin = back.GetComponent<Image>() });

            BuildTargets();
            ApplyAngle(0f, true);
            if (DefId == "Q12B") PrepareStoneShot(front);

            Judge.Total = Mathf.Max(1, _targets.Count);
        }

        // 接上拨草阶段的最后一帧，镜头始终以石头为焦点，纸框和外部 UI 保持原位。
        RectTransform _nest;
        Vector2 _stoneStart;

        void PrepareStoneShot(RectTransform front)
        {
            var first = MiniGameContents.For("Q12").Targets[0];
            _stoneStart = BodyPoint(first.Pos.x, first.Pos.y);
            // 220×220 的原图等比放大两倍后，石头轮廓与 460×400 的背面相合。
            var heart = MiniGameUIKit.SpriteArt(front, "PaintedHeart", first.SpritePath, Color.white);
            MiniGameUIKit.Place(heart, Half, Half, Vector2.zero, Vector2.one * (first.Radius * 4f));
            Body.gameObject.AddComponent<RectMask2D>();
            _nest = Body.Find("BodyBackdrop") as RectTransform;
            if (_nest != null)
            {
                var size = MiniGameTheme.Body.size;
                var pivot = new Vector2(_stoneStart.x / size.x, 1f + _stoneStart.y / size.y);
                MiniGameUIKit.Place(_nest, Vector2.up, pivot, _stoneStart, size);
            }
            SetStoneShot(0f);
        }

        void SetStoneShot(float t)
        {
            var focus = Vector2.Lerp(_stoneStart, ObjectCenter, t);
            var zoom = Mathf.Lerp(1f, 2f, t);
            _object.anchoredPosition = focus;
            _object.localScale = new Vector3(zoom * .5f, zoom * .5f, 1f);
            if (_nest == null) return;
            _nest.anchoredPosition = focus;
            _nest.localScale = new Vector3(zoom, zoom, 1f);
        }

        protected override IEnumerator Intro()
        {
            if (DefId != "Q12B") yield break;
            // 退出后继续双面查验时，直接回到上次的观察面。
            if (Judge.Done == 0 && !ShowingBack)
            {
                const float duration = 1.25f;
                for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
                {
                    SetStoneShot(Mathf.SmoothStep(0f, 1f, t / duration));
                    yield return null;
                }
            }
            SetStoneShot(1f);
            ApplyAngle(_angle, true);
        }

        // ================= 多物体翻转框架（§8.10）=================
        // 每个 FlipObject 是独立可翻转物件；按 SortOrder 决定前后遮挡；
        // 干扰物（IsDecoy）不可翻、不可点。目标归属物件，只有「所属面朝前 且 未被遮挡」才可确认。

        void BuildMultiBoard()
        {
            // 先按层级排序建对象：SortOrder 小的先建（在下层），大的后建（盖在上面）
            var specs = new MiniGameFlipObject[Content.FlipObjects.Length];
            System.Array.Copy(Content.FlipObjects, specs, specs.Length);
            System.Array.Sort(specs, (a, b) => a.SortOrder.CompareTo(b.SortOrder));

            for (var i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                var view = BuildFlipObject(spec);
                _objects.Add(view);
            }

            BuildMultiTargets();
            for (var i = 0; i < _objects.Count; i++) ApplyObjectAngle(_objects[i], 0f);
            // 建板后立刻按初始面刷新目标可点态：目标都挂在背面、物件正面朝上，
            // 所以两处黄圈开局必须隐藏、不可点、不拦截射线（否则既显示黄圈又挡住翻转拖拽）。
            RefreshMultiTargets();

            Judge.Total = Mathf.Max(1, _targets.Count);
        }

        FlipObjectView BuildFlipObject(MiniGameFlipObject spec)
        {
            var view = new FlipObjectView { Spec = spec };

            var rect = MiniGameUIKit.Panel(Body, "Flip_" + spec.Id, Color.clear, 0f, !spec.IsDecoy);
            // 坐标系必须和单物体路径一致：Body 的子节点以左上角为锚 (0,1)，
            // position 用 BodyPoint(美术坐标) = (x, -y)。之前误用 anchor=(0.5,0.5)
            // 把每个物件又多推了半个 Body，导致全部挤到右下角。
            MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                BodyPoint(spec.Pos.x, spec.Pos.y), spec.Size);
            rect.SetAsLastSibling(); // 后建的在上层（SortOrder 已排序）
            view.Rect = rect;
            if (spec.Flippable && !spec.IsDecoy) Hover(rect, () => !Turning);

            if (!string.IsNullOrEmpty(spec.SpritePath))
            {
                var artF = MiniGameUIKit.SpriteArt(rect, "FaceFront", spec.SpritePath, Color.white);
                MiniGameUIKit.Stretch(artF);
                view.FaceFront = artF;
                var artB = MiniGameUIKit.SpriteArt(rect, "FaceBack",
                    spec.BackSpritePath ?? BlankFaceResource, Color.white);
                MiniGameUIKit.Stretch(artB);
                view.FaceBack = artB;
            }
            else
            {
                var front = DrawFlipFace(rect, "FaceFront", spec, false);
                var back = DrawFlipFace(rect, "FaceBack", spec, true);
                view.FaceFront = front;
                view.FaceBack = back;
            }

            // 厚度条：翻转临界角出现，维持实心感（§8.3）
            var edge = MiniGameUIKit.Panel(rect, "Edge", MiniGameTheme.Deep, 0f);
            MiniGameUIKit.Place(edge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(3f, spec.Size.y));
            edge.gameObject.SetActive(false);
            view.Edge = edge;

            return view;
        }

        /// <summary>
        /// 无贴图时的最简占位：矩形 = 圆角矩形，椭圆 = 大圆角矩形。
        /// 不画碎叶、不旋转、不自创配色——美术文档有 spritePath 后直接换真图（§8.11）。
        /// </summary>
        RectTransform DrawFlipFace(RectTransform parent, string name, MiniGameFlipObject spec, bool back)
        {
            // 任务表单 4：背面不再用 Alpha(Deep,0.28) 的半透明「透视」效果。
            // 无正式素材时统一用不透明的纸白占位块，等第二视角概念图到位再替换。
            var c = back ? MiniGameTheme.Cream : spec.Color;
            var radius = spec.Shape == FlipShape.Rect ? 20f : 999f;
            var panel = MiniGameUIKit.Panel(parent, name, c, radius);
            MiniGameUIKit.Stretch(panel);
            return panel;
        }

        void BuildMultiTargets()
        {
            for (var i = 0; i < Content.Targets.Length; i++)
            {
                var spec = Content.Targets[i];
                var owner = FindObjectOwningTarget(spec.Id);
                var face = FaceContaining(spec.Id);

                var rect = MiniGameUIKit.Panel(Body, "Target_" + spec.Id,
                    Color.clear, 12f, true);
                // 与物件同样用左上锚 (0,1)，不能再偏移半个 Body
                MiniGameUIKit.Place(rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    BodyPoint(spec.Pos.x, spec.Pos.y), Vector2.one * Mathf.Min(spec.Radius * 2f, owner?.Spec.Size.y ?? 110f));
                rect.SetAsLastSibling();

                var group = rect.gameObject.AddComponent<CanvasGroup>();
                var button = rect.gameObject.AddComponent<Button>();
                HoverArtwork(rect, owner?.Rect);
                button.targetGraphic = rect.GetComponent<Image>();
                var captured = i;
                button.onClick.AddListener(() => OnTargetClicked(captured));

                _targets.Add(new TargetView
                {
                    Spec = spec,
                    FaceId = face != null ? face.Id : null,
                    Rect = rect,
                    Button = button,
                    Group = group,
                    Rail = AddRailSlot(spec.Label, i, hiddenUntilFound: true),
                    Owner = owner,
                });
            }
        }

        FlipObjectView FindObjectOwningTarget(string targetId)
        {
            for (var i = 0; i < _objects.Count; i++)
            {
                var faces = _objects[i].Spec.Faces;
                for (var j = 0; j < faces.Length; j++)
                {
                    var ids = faces[j].TargetIds;
                    for (var k = 0; k < ids.Length; k++)
                        if (ids[k] == targetId) return _objects[i];
                }
            }
            return null;
        }

        /// <summary>
        /// 是否有更高层的物件声明遮挡了 owner 的目标（多物体重叠关系，框架保留能力）。
        /// 约定：遮挡者 blocker 停在「正面」时盖住下层 owner 的目标，翻到背面则让开。
        /// Q02（v2.12）两件可交互物各自独立、互不遮挡，OccludesObjectId 全为空 —— 本函数恒返回 false。
        /// 该能力保留给将来确有层叠遮挡需求的局使用（如旧版的遮挡草叶方案）。
        /// </summary>
        bool IsTargetOccludedByOther(FlipObjectView owner)
        {
            if (owner == null) return false;
            for (var i = 0; i < _objects.Count; i++)
            {
                var blocker = _objects[i];
                if (blocker == owner || blocker.Spec.IsDecoy) continue;
                if (blocker.Spec.OccludesObjectId != owner.Spec.Id) continue;
                if (blocker.Spec.SortOrder <= owner.Spec.SortOrder) continue;
                if (!blocker.ShowingBack) return true;   // 遮挡者正面朝上 = 仍盖着
            }
            return false;
        }

        /// <summary>
        /// 多物体目标当前是否可确认：所属物件翻到目标所在面 且 未被更高层物件遮挡。
        /// 注意这里不能复用单物体的 IsFaceUp（它读全局 _angle），必须读目标所属物件自己的 Angle。
        /// </summary>
        bool CanConfirmMulti(TargetView t)
        {
            if (t.Confirmed || t.Owner == null) return false;
            // 目标所在面：从所属物件的 Faces 里找
            var face = FindFaceInObject(t.Owner, t.Spec.Id);
            if (face != null && face.Back != t.Owner.ShowingBack) return false;
            // 遮挡只作用于「被遮物件当前朝上的那一面」的目标（框架保留能力）。
            // Q02（v2.12）两物件互不遮挡、OccludesObjectId 全空，此判断恒不改变结果。
            if (face != null && face.Back && IsTargetOccludedByOther(t.Owner)) return false;
            return true;
        }

        MiniGameFace FindFaceInObject(FlipObjectView owner, string targetId)
        {
            var faces = owner.Spec.Faces;
            for (var i = 0; i < faces.Length; i++)
            {
                var ids = faces[i].TargetIds;
                for (var j = 0; j < ids.Length; j++)
                    if (ids[j] == targetId) return faces[i];
            }
            return null;
        }

        void ApplyObjectAngle(FlipObjectView v, float angle)
        {
            if (v == null || v.Rect == null) return;
            v.Angle = Mathf.Clamp(angle, 0f, v.Stop);
            var rad = v.Angle * Mathf.Deg2Rad;
            if (v.QuarterTurn)
            {
                // 炭条是实体。侧面投影逐渐缩短，端面从右端向中心展开。
                // 父矩形同时就是拿取热区，停在 90° 时由 460×150 收为 150×150。
                var diameter = v.Spec.Size.y;
                var side = Mathf.Max(0f, v.Spec.Size.x * Mathf.Cos(rad));
                var tip = diameter * Mathf.Sin(rad);
                var width = Mathf.Lerp(diameter, v.Spec.Size.x, Mathf.Max(0f, Mathf.Cos(rad)));
                v.Rect.sizeDelta = new Vector2(width, diameter);
                MiniGameUIKit.Place(v.FaceFront, Half, Half, new Vector2((side - width) * .5f, 0f),
                    new Vector2(side, diameter));
                MiniGameUIKit.Place(v.FaceBack, Half, Half, new Vector2((width - tip) * .5f, 0f),
                    new Vector2(tip, diameter));
                v.FaceFront.gameObject.SetActive(side > .05f);
                v.FaceBack.gameObject.SetActive(tip > .05f);
                return;
            }
            // 叶背图已按 180° 绘制，叶尖与叶柄均在对应的另一侧。
            v.Rect.localScale = new Vector3(Mathf.Max(.12f, Mathf.Abs(Mathf.Cos(rad))), 1f, 1f);
            v.Edge.gameObject.SetActive(!v.IsDecoy && Mathf.Abs(v.Angle - 90f) < 14f);
            v.FaceFront.gameObject.SetActive(!v.ShowingBack);
            v.FaceBack.gameObject.SetActive(v.ShowingBack);
        }

        MiniGameFace FaceOf(bool back)
        {
            for (var i = 0; i < Content.Faces.Length; i++)
                if (Content.Faces[i].Back == back) return Content.Faces[i];
            return null;
        }

        bool ReadyToInspect(TargetView target)
        {
            if (Turning || target.Confirmed) return false;
            if (UseMulti)
            {
                var owner = target.Owner;
                return owner != null && AtStop(owner.Angle, owner.Stop) && CanConfirmMulti(target);
            }
            if (!AtStop(_angle, Stop) || !IsFaceUp(target.FaceId)) return false;
            if (target.Spec.Id == "ghost" || target.Spec.Id == "bowl_dregs")
                return _targets[0].Confirmed;
            return true;
        }

        static bool AtStop(float angle, float stop)
        {
            return Mathf.Approximately(angle, 0f) || Mathf.Approximately(angle, stop);
        }

        void BuildTargets()
        {
            for (var i = 0; i < Content.Targets.Length; i++)
            {
                var spec = Content.Targets[i];
                var face = FaceContaining(spec.Id);

                // 目标坐标是主区美术坐标，物件中心固定在主区中心 —— 换成物件内局部坐标
                var local = BodyPoint(spec.Pos.x, spec.Pos.y) - ObjectCenter;
                var size = spec.Radius * 2f;
                var rect = MiniGameUIKit.Panel(_object, "Target_" + spec.Id, Color.clear, 12f, true);
                MiniGameUIKit.Place(rect, Half, Half, local, Vector2.one * size);

                var group = rect.gameObject.AddComponent<CanvasGroup>();
                var button = rect.gameObject.AddComponent<Button>();
                HoverArtwork(rect, _object);
                button.targetGraphic = rect.GetComponent<Image>();
                var captured = i;
                button.onClick.AddListener(() => OnTargetClicked(captured));

                _targets.Add(new TargetView
                {
                    Spec = spec,
                    FaceId = face != null ? face.Id : null,
                    Rect = rect,
                    Button = button,
                    Group = group,
                    Rail = AddRailSlot(spec.Label, i, hiddenUntilFound: true),
                });
            }
        }

        MiniGameFace FaceContaining(string targetId)
        {
            for (var i = 0; i < Content.Faces.Length; i++)
            {
                var ids = Content.Faces[i].TargetIds;
                for (var j = 0; j < ids.Length; j++)
                    if (ids[j] == targetId) return Content.Faces[i];
            }
            return null;
        }

        // ---------------- 拖动与角度 ----------------

        protected override void TickBoard(float dt)
        {
            if (_settling) return;
            if (!_pressed)
            {
                if (!Input.GetMouseButtonDown(0) || !TryPickObject()) return;
                _pressed = true;
                _pressPoint = Input.mousePosition;
                _startAngle = UseMulti ? _activeFlip.Angle : _angle;
                return;
            }

            var pointer = (Vector2)Input.mousePosition;
            if (!_dragging && (pointer - _pressPoint).sqrMagnitude >= 8f * 8f)
            {
                _dragging = true;
                HideHighlight();
                ClearHintVisuals();
                RefreshMultiTargets();
            }
            if (_dragging)
            {
                Vector2 start, current;
                if (MiniGameUIKit.ScreenToLocal(Body, _pressPoint, out start) &&
                    MiniGameUIKit.ScreenToLocal(Body, pointer, out current))
                {
                    var distance = Vertical ? current.y - start.y : current.x - start.x;
                    var limit = UseMulti ? _activeFlip.Stop : Stop;
                    // 水平转轴可从两侧翻，碗则向上倾斜、向下放回。
                    var travel = UseMulti ? _activeFlip.Spec.Size.x * .5f : 240f;
                    if (!Vertical) distance = Mathf.Abs(distance) * (_startAngle > 0f ? -1f : 1f);
                    var angle = Mathf.Clamp(_startAngle + limit * distance / travel, 0f, limit);
                    if (UseMulti) ApplyObjectAngle(_activeFlip, angle);
                    else ApplyAngle(angle, false);
                }
            }
            if (Input.GetMouseButton(0)) return;
            _pressed = false;
            if (_dragging)
            {
                _dragging = false;
                StartCoroutine(SnapRoutine(_activeFlip));
            }
            _activeFlip = null;
        }

        // 使用与 Button 完全相同的第一条射线结果。按住可见线索也能开始拖动；
        // 超过点击阈值才关闭该线索的射线，避免误把点击判为拖动或反过来。
        bool TryPickObject()
        {
            var events = EventSystem.current;
            if (events == null) return false;
            events.RaycastAll(new PointerEventData(events) { position = Input.mousePosition }, _hits);
            if (_hits.Count == 0) return false;
            var hit = _hits[0].gameObject.transform;
            if (!UseMulti) return hit.IsChildOf(_object);

            _activeFlip = null;
            foreach (var t in _targets)
                if (hit.IsChildOf(t.Rect)) { _activeFlip = t.Owner; break; }
            if (_activeFlip == null)
                foreach (var obj in _objects)
                    if (hit.IsChildOf(obj.Rect)) { _activeFlip = obj; break; }
            return _activeFlip != null && _activeFlip.Spec.Flippable && !_activeFlip.IsDecoy;
        }

        IEnumerator SnapRoutine(FlipObjectView obj)
        {
            _settling = true;
            var from = obj != null ? obj.Angle : _angle;
            var stop = obj != null ? obj.Stop : Stop;
            var to = from > stop * .5f ? stop : 0f;
            const float duration = .18f;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                var angle = Mathf.Lerp(from, to, SpringReturn.EaseOutCubic(t / duration));
                if (obj != null) ApplyObjectAngle(obj, angle);
                else ApplyAngle(angle, false);
                yield return null;
            }
            _settling = false;
            if (obj != null)
            {
                ApplyObjectAngle(obj, to);
                RefreshMultiTargets();
            }
            else ApplyAngle(to, true);
        }

        // 单面和多件共用同一套显隐与点击条件。仅关闭透明度不会阻止 uGUI 拦截射线。
        void RefreshMultiTargets()
        {
            foreach (var t in _targets)
            {
                var ready = ReadyToInspect(t);
                t.Group.alpha = ready ? 1f : 0f;
                SetClickable(t, ready);
            }
        }

        static void SetClickable(TargetView t, bool ready)
        {
            t.Group.blocksRaycasts = ready;
            t.Button.interactable = ready;
            t.Button.targetGraphic.raycastTarget = ready;
        }

        void ApplyAngle(float angle, bool immediate)
        {
            _angle = Mathf.Clamp(angle, 0f, Stop);
            var fraction = _angle / Stop;
            var atEdge = Mathf.Sin(fraction * Mathf.PI);
            // 碗不经过侧立状态。石头与桶在半转时仍保持有厚度的实心轮廓。
            var minWidth = DefId == "Q12B" ? .72f : .55f;
            var width = Vertical ? 1f : Mathf.Lerp(1f, minWidth, atEdge * atEdge);
            var height = Vertical ? 1f - .08f * atEdge : 1f;
            _object.localScale = new Vector3(width, height, 1f);
            var blend = Vertical ? Mathf.SmoothStep(0f, 1f, (fraction - .25f) * 2f)
                                 : (ShowingBack ? 1f : 0f);
            foreach (var face in _faces)
            {
                var back = face.Spec != null && face.Spec.Back;
                var opacity = back ? blend : 1f - blend;
                face.Skin.enabled = opacity > 0f;
                if (Vertical) face.Skin.color = new Color(1f, 1f, 1f, opacity);
                if (DefId == "Q12B") face.Skin.gameObject.SetActive(opacity > 0f);
            }
            RefreshMultiTargets();
        }

        bool IsFaceUp(string faceId)
        {
            if (string.IsNullOrEmpty(faceId)) return true;
            var face = FindFace(faceId);
            if (face == null) return true;
            return face.Back == ShowingBack;
        }

        MiniGameFace FindFace(string id)
        {
            for (var i = 0; i < Content.Faces.Length; i++)
                if (Content.Faces[i].Id == id) return Content.Faces[i];
            return null;
        }

        // ---------------- 判定 ----------------

        void OnTargetClicked(int index)
        {
            if (index < 0 || index >= _targets.Count) return;
            var target = _targets[index];
            // 多物体：必须面朝前且未被遮挡；单物体：只看面
            if (InputLocked || !ReadyToInspect(target)) return;
            // EventSystem 可能在本帧 TickBoard 之前派发松手事件。
            if (_pressed && ((Vector2)Input.mousePosition - _pressPoint).sqrMagnitude >= 8f * 8f) return;
            ClearHintVisuals();
            HideHighlight();
            SetClickable(target, false);

            target.Confirmed = true;
            FlashHighlight(target.Rect, MiniGameTheme.Yellow, 3);
            var image = target.Rect.GetComponent<Image>();
            if (image != null) image.color = MiniGameTheme.Alpha(MiniGameTheme.Green, 0.2f);

            if (target.Rail != null)
            {
                RevealRail(target.Rail);
                var label = target.Rail.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = "✓ " + target.Spec.Label;
                    label.color = MiniGameTheme.DarkGreen;
                }
            }

            Judge.Advance();
        }

        protected override JudgeResult OnJudge()
        {
            // 与 T1 同理：T3 的判定在点击里，没有落位这一步
            return JudgeResult.No("rotate-uses-click");
        }

        // ---------------- 提示 ----------------

        protected override void ApplyHint(int level, string text)
        {
            if (level < 2) return;
            if (Turning) return;
            if (UseMulti) { ApplyHintMulti(); return; }
            ClearHintVisuals();
            for (var i = 0; i < _targets.Count; i++)
            {
                var t = _targets[i];
                if (t.Confirmed) continue;
                if (ReadyToInspect(t))
                {
                    ShowHighlight(t.Rect, MiniGameTheme.Yellow, 3f);
                    return;
                }
                // 目标在另一面：点亮物件本体，提示「得翻过去」
                ShowHighlight(_object, MiniGameTheme.Blue, 3f);
                var arrow = SpawnHintArrow(_object.anchoredPosition + new Vector2(0f, -257f), "Object");
                if (Vertical) arrow.localRotation = Quaternion.Euler(0f, 0f, ShowingBack ? 90f : -90f);
                _hintArrowRoutine = StartCoroutine(FadeHintArrowsRoutine());
                return;
            }
        }

        /// <summary>
        /// 多物体二级提示（W-04 选项 C）：只做视觉，不改文字。
        /// 逐个未确认目标：其所属物件若还没翻到目标面 → 在该物件上方渐显弧形箭头 + 高亮该物件；
        /// 两个物件都还没点、都还没翻 → 两个一起出现箭头、一起高亮。
        /// **已点过的目标整个跳过**（不高亮、不给箭头）；已翻到目标面但还没点的，只高亮物件不再给箭头。
        /// 箭头不响应点击（raycastTarget=false），淡入 1.5s 停留后淡出，不占可拖区域。
        /// </summary>
        void ApplyHintMulti()
        {
            ClearHintVisuals();

            var hintedOwners = new HashSet<FlipObjectView>();
            for (var i = 0; i < _targets.Count; i++)
            {
                var t = _targets[i];
                if (t.Confirmed) continue;                 // 已点过：不参与提示
                var owner = t.Owner;
                if (owner == null || owner.Rect == null) continue;
                if (!hintedOwners.Add(owner)) continue;     // 同一物件挂多目标时只处理一次

                var face = FindFaceInObject(owner, t.Spec.Id);
                var faceIsFront = face == null || face.Back == owner.ShowingBack; // 目标面是否已经朝前

                // 每个物件一个独立高亮实例：支持两件一起高亮（单个 _activeHighlight 做不到）。
                var hl = NewHighlight("HintHL_" + owner.Spec.Id);
                hl.Show(ReadyToInspect(t) ? t.Rect : owner.Rect, MiniGameTheme.Yellow, 3f, 8f);
                _hintHighlights.Add(hl);

                // 未翻到目标面才给箭头；已翻好只高亮线索点。
                if (!faceIsFront)
                    SpawnHintArrow(owner.Rect.anchoredPosition + new Vector2(0f, owner.Rect.rect.height * .5f + 48f), owner.Spec.Id);
            }

            if (_hintArrows.Count > 0)
                _hintArrowRoutine = StartCoroutine(FadeHintArrowsRoutine());
        }

        /// <summary>W-04 翻转箭头：直接用美术文档概念图 FlipArrow_W04（墨蓝弧形箭头、透明底）。
        /// 不接收点击；只在二级提示时淡入淡出（§5.4 选项 C）。资源缺失时回落 "↻" 文字占位。</summary>
        const string FlipArrowResource = "MiniGameArt/FlipArrow_W04";

        RectTransform SpawnHintArrow(Vector2 position, string id)
        {
            RectTransform arrowRect;
            var sprite = Resources.Load<Sprite>(FlipArrowResource);
            if (sprite != null)
            {
                arrowRect = MiniGameUIKit.SpriteArt(Body, "HintArrow_" + id,
                    FlipArrowResource, Color.white);
            }
            else
            {
                var label = MiniGameUIKit.Label(Body, "HintArrow_" + id, 64f,
                    MiniGameTheme.Deep, TextAlignmentOptions.Center);
                label.text = "↻";
                label.raycastTarget = false;
                arrowRect = label.rectTransform;
            }
            var group = arrowRect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            MiniGameUIKit.Place(arrowRect, Vector2.up, Half, position, Vector2.one * 96f);
            arrowRect.SetAsLastSibling();
            _hintArrows.Add(arrowRect.gameObject);
            return arrowRect;
        }

        /// <summary>箭头淡入 0.35s → 停留 1.5s → 淡出 0.4s（W-04 选项 C）。</summary>
        System.Collections.IEnumerator FadeHintArrowsRoutine()
        {
            var groups = new CanvasGroup[_hintArrows.Count];
            for (var i = 0; i < _hintArrows.Count; i++)
                groups[i] = _hintArrows[i].GetComponent<CanvasGroup>();

            const float fadeIn = 0.35f, hold = 1.5f, fadeOut = 0.4f;
            var t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                SetArrowAlpha(groups, Mathf.Clamp01(t / fadeIn));
                yield return null;
            }
            SetArrowAlpha(groups, 1f);
            yield return new WaitForSecondsRealtime(hold);
            t = 0f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                SetArrowAlpha(groups, 1f - Mathf.Clamp01(t / fadeOut));
                yield return null;
            }
            SetArrowAlpha(groups, 0f);
        }

        static void SetArrowAlpha(CanvasGroup[] groups, float a)
        {
            for (var i = 0; i < groups.Length; i++)
                if (groups[i] != null) groups[i].alpha = a;
        }

        /// <summary>清掉上一次二级提示留下的箭头与额外高亮，避免重复点击累积。</summary>
        void ClearHintVisuals()
        {
            if (_hintArrowRoutine != null) { StopCoroutine(_hintArrowRoutine); _hintArrowRoutine = null; }
            for (var i = 0; i < _hintArrows.Count; i++)
                if (_hintArrows[i] != null) Destroy(_hintArrows[i]);
            _hintArrows.Clear();
            for (var i = 0; i < _hintHighlights.Count; i++)
                if (_hintHighlights[i] != null) _hintHighlights[i].Hide();
            _hintHighlights.Clear();
        }

        // ---------------- 进度 ----------------

        protected override void ApplyProgress(MiniGameProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(progress.MaskBase64)) return;

            // 单物体 "ids|angle"；多物体 "ids|a0,a1,..."（按 _objects 顺序）
            var raw = MagnifierBoard.Csv(progress.MaskBase64);
            var parts = raw.Split('|');
            var angles = parts.Length > 1 ? parts[1].Split(',') : new string[0];

            if (UseMulti)
            {
                for (var i = 0; i < _objects.Count && i < angles.Length; i++)
                {
                    float a;
                    if (float.TryParse(angles[i], out a))
                    {
                        var obj = _objects[i];
                        ApplyObjectAngle(obj, a > obj.Stop * .5f ? obj.Stop : 0f);
                    }
                }
            }
            else if (angles.Length > 0)
            {
                float angle;
                if (float.TryParse(angles[0], out angle)) ApplyAngle(angle > Stop * .5f ? Stop : 0f, true);
            }

            if (parts.Length > 0 && parts[0].Length > 0)
            {
                var ids = parts[0].Split(',');
                for (var i = 0; i < ids.Length; i++) RestoreConfirmed(ids[i]);
            }

            // 以去重后的真实调查项恢复。旧进度里的陈旧计数不能单独触发提交。
            int count = 0;
            foreach (var item in _targets) if (item.Confirmed) count++;
            Judge.SetDone(count);
            RefreshMultiTargets();
            if (DefId == "Q12B") SetStoneShot(Judge.Done > 0 || ShowingBack ? 1f : 0f);
        }

        void RestoreConfirmed(string id)
        {
            for (var t = 0; t < _targets.Count; t++)
            {
                if (_targets[t].Spec.Id != id) continue;
                var target = _targets[t];
                target.Confirmed = true;
                var image = target.Rect.GetComponent<Image>();
                if (image != null) image.color = MiniGameTheme.Alpha(MiniGameTheme.Green, 0.2f);
                if (target.Rail != null)
                {
                    RevealRail(target.Rail);
                    var label = target.Rail.GetComponentInChildren<TMP_Text>();
                    if (label != null)
                    {
                        label.text = "✓ " + target.Spec.Label;
                        label.color = MiniGameTheme.DarkGreen;
                    }
                }
                break;
            }
        }

        public override MiniGameProgress CaptureProgress()
        {
            var progress = NewProgress();
            var ids = new List<string>();
            for (var i = 0; i < _targets.Count; i++)
                if (_targets[i].Confirmed) ids.Add(_targets[i].Spec.Id);

            string angles;
            if (UseMulti)
            {
                var parts = new List<string>();
                for (var i = 0; i < _objects.Count; i++)
                    parts.Add((_objects[i].ShowingBack ? _objects[i].Stop : 0f).ToString());
                angles = string.Join(",", parts.ToArray());
            }
            else angles = (ShowingBack ? Stop : 0f).ToString();

            progress.MaskBase64 = MagnifierBoard.Encode(string.Join(",", ids.ToArray()) + "|" + angles);
            return progress;
        }
    }
}
