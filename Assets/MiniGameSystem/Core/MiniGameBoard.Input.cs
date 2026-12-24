using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame
{
    public abstract partial class MiniGameBoard
    {
        CanvasGroup _input;
        bool _transition;
        bool _waitForRelease;
        static bool Pressed => Input.GetMouseButton(0) || Input.GetMouseButton(1) ||
            Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1);

        void RefreshInput()
        {
            // 在镜头移动期间按下的鼠标，即使停镜后才抬起，也不能算作按钮点击。
            if (_input == null) return;
            if (!_transition && !IsFinished && State == MiniGameState.Play && Pressed && !_waitForRelease)
                StartCoroutine(WaitForRelease());
            _input.interactable = !InputLocked;
        }

        System.Collections.IEnumerator WaitForRelease()
        {
            _waitForRelease = true;
            while (Pressed) yield return null;
            _waitForRelease = false;
            _input.interactable = !InputLocked;
        }

        internal bool InputLocked => IsFinished || _transition || _waitForRelease ||
            (State != MiniGameState.Play && State != MiniGameState.Feedback);
        bool ModalOpen => (_confirm != null && _confirm.gameObject.activeSelf) ||
            (_replay != null && _replay.IsOpen);

        protected void SetTransition(bool active)
        {
            _transition = active;
            if (active) { ResetHover(); HideHighlight(); }
            else RegisterButtons();
            RefreshInput();
        }

        sealed class HoverArea
        {
            public RectTransform Rect;
            public Func<bool> Available;
            public bool Scale;
            public MiniGamePiece Piece;
            public HoverArea ScaleWith;
            public Button Button;
            public Vector3 Original;
            public float Weight;

            public bool Contains(Vector2 screen)
            {
                if (Rect == null || !Rect.gameObject.activeInHierarchy ||
                    (Button != null && (!Button.isActiveAndEnabled || !Button.IsInteractable())) ||
                    (Available != null && !Available())) return false;
                if (Piece == null) return RectTransformUtility.RectangleContainsScreenPoint(Rect, screen);
                if (Piece.Placed || Piece.Returning || Piece.Handle.Active) return false;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, null, out var local))
                    return false;
                // 按下时会取消悬停动画。按未放大的矩形测试，不接受仅动画扩出的边缘。
                local *= 1f + .035f * Weight;
                var size = Vector2.Max(Rect.rect.size, Vector2.one * Piece.MinHitSize);
                return new Rect(Rect.rect.center - size * .5f, size).Contains(local);
            }

            public void Ease(float weight)
            {
                if (!Scale || Rect == null || Weight == weight) return;
                if (Weight == 0f) Original = Rect.localScale;
                // 翻转和拿起动画一旦接管变换，立即让出缩放权。
                else if (Rect.localScale != Original * (1f + .035f * Weight)) { Weight = 0f; return; }
                Weight = weight;
                Rect.localScale = Original * (1f + .035f * Weight);
            }
        }

        readonly List<HoverArea> _areas = new List<HoverArea>();
        HoverArea _over;
        TargetHighlight _outline;

        HoverArea Area(RectTransform rect)
        {
            foreach (var item in _areas) if (item.Rect == rect) return item;
            var area = new HoverArea { Rect = rect, Scale = true };
            _areas.Add(area);
            return area;
        }

        protected void Hover(RectTransform rect, Func<bool> available = null, bool scale = true)
        {
            if (rect == null) return;
            var area = Area(rect);
            area.Available = available;
            area.Scale = scale;
        }

        // 透明热点画出真实范围，缩放对应的可见物件，切换同物件上的多个热点时不叠加倍率。
        protected void HoverArtwork(RectTransform hotspot, RectTransform artwork)
        {
            if (hotspot == null || artwork == null || hotspot == artwork) return;
            var area = Area(hotspot);
            var visual = _areas.Find(a => a.Rect == artwork);
            if (visual == null)
            {
                visual = Area(artwork);
                visual.Available = () => false;
            }
            area.ScaleWith = visual;
        }

        void RegisterPiece(MiniGamePiece piece) { Area(piece.Rect).Piece = piece; }
        void RegisterButtons()
        {
            foreach (var button in Root.GetComponentsInChildren<Button>(true))
                Area((RectTransform)button.transform).Button = button;
        }

        bool OverControl()
        {
            foreach (var area in _areas)
                if (area.Button != null && !area.Rect.IsChildOf(Body) && area.Contains(Input.mousePosition)) return true;
            return false;
        }

        void ResetHover()
        {
            _over = null;
            if (_outline != null) _outline.Hide();
            foreach (var area in _areas) area.Ease(0f);
        }

        void LateUpdate()
        {
            if (InputLocked || CarryingPiece != null || Input.GetMouseButton(0))
            {
                if (_over != null) ResetHover();
                return;
            }
            UpdateHover(Input.mousePosition);
        }

        void UpdateHover(Vector2 screen)
        {
            HoverArea next = null;
            var modal = ModalOpen;
            for (int i = _areas.Count - 1; i >= 0; --i)
            {
                var area = _areas[i];
                if (area.Rect == null) { _areas.RemoveAt(i); continue; }
                if (!area.Contains(screen)) continue;
                if (modal && _confirm.gameObject.activeSelf && !area.Rect.IsChildOf(_confirm)) continue;
                if (modal && _replay != null && _replay.IsOpen && !area.Rect.IsChildOf(Root.GetChild(Root.childCount - 1))) continue;
                // 同层重叠的卡片或草束按实际绘制顺序选中最上面一个。
                if (next == null || (area.Rect.parent == next.Rect.parent &&
                    area.Rect.GetSiblingIndex() > next.Rect.GetSiblingIndex())) next = area;
            }
            if (_over != next)
            {
                _over = next;
                if (_outline != null) _outline.Hide();
                if (next != null)
                {
                    if (_outline == null) _outline = TargetHighlight.Create(Root, "HoverOutline");
                    _outline.Show(next.Rect, new Color32(255, 210, 15, 255), margin: 4f, pulse: false);
                    if (next.Piece != null)
                    {
                        var pad = Vector2.Max(Vector2.zero, Vector2.one * next.Piece.MinHitSize - next.Rect.rect.size) * .5f;
                        var box = (RectTransform)_outline.transform;
                        box.offsetMin -= pad;
                        box.offsetMax += pad;
                    }
                }
            }
            var visual = next?.ScaleWith ?? next;
            var k = 1f - Mathf.Exp(-19f * Time.unscaledDeltaTime);
            foreach (var area in _areas)
            {
                float w = Mathf.Lerp(area.Weight, area == visual ? 1f : 0f, k);
                area.Ease(w < .001f ? 0f : w > .999f ? 1f : w);
            }
        }
    }
}
