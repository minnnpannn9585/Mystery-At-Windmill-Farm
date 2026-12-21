using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue
{
    // Position after the investigation card has followed the camera.
    [DefaultExecutionOrder(210), DisallowMultipleComponent]
    public sealed class TowerLeapPrompt : MonoBehaviour
    {
        WorldInteractionPrompt _interaction;
        Canvas _canvas;
        RectTransform _card;
        TMP_Text _key, _action;
        bool _requested;

        public void Show(bool visible) => _requested = visible;

        void LateUpdate()
        {
            if (!_requested || GameEvents.InputLocked || LinearCase.Busy)
            {
                Hide();
                return;
            }

            if (_canvas == null) Build();
            if (!_canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(true);
            bool english = GameLocale.IsEnglish;
            string action = english ? "Leap of Faith" : "信仰之跃";
            if (_action.text != action)
            {
                _key.text = english ? "SPACE" : "空格";
                _action.text = action;
                _card.sizeDelta = new Vector2(Mathf.Ceil(_action.GetPreferredValues(action).x) + 124f, 56f);
            }

            var safe = Screen.safeArea;
            float scale = _canvas.scaleFactor;
            var center = new Vector2(safe.center.x, safe.yMin + safe.height * 0.13f);
            var other = _interaction != null ? _interaction.Card : null;
            if (other != null && other.gameObject.activeInHierarchy)
            {
                // The clue beside the opening can project onto the same patch of screen.
                var half = (_card.sizeDelta * 0.5f + Vector2.one * 14f) * scale;
                var bounds = new Rect((Vector2)other.position + other.rect.min * scale, other.rect.size * scale);
                if (bounds.Overlaps(new Rect(center - half, half * 2f)))
                    center.y = bounds.yMin - 2f * half.y >= safe.yMin
                        ? bounds.yMin - half.y : bounds.yMax + half.y;
            }
            _card.position = center;
        }

        void Build()
        {
            if (PlayerController.Instance != null)
                _interaction = PlayerController.Instance.GetComponent<WorldInteractionPrompt>();
            var root = new GameObject("TowerLeapPromptCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 9;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _card = Panel("TowerLeap", root.transform, Vector2.zero, false);
            var cap = Panel("Keycap", _card, new Vector2(80f, 38f), true);
            cap.anchorMin = cap.anchorMax = new Vector2(0f, 0.5f);
            cap.anchoredPosition = new Vector2(50f, 1f);
            var font = UiFontCatalog.Load();
            _key = WorldInteractionPrompt.Label("Key", cap, font, 20f, HudPaperStyle.Ink);
            _key.fontStyle = FontStyles.Bold;
            _key.alignment = TextAlignmentOptions.Center;
            _action = WorldInteractionPrompt.Label("Action", _card, font, 24f, HudPaperStyle.Ink);
            _action.alignment = TextAlignmentOptions.Center;
            _action.enableWordWrapping = false;
            _action.rectTransform.offsetMin = new Vector2(102f, 0f);
            _action.rectTransform.offsetMax = new Vector2(-16f, 0f);
        }

        static RectTransform Panel(string name, Transform parent, Vector2 size, bool key)
        {
            var rect = WorldInteractionPrompt.Rect(name, parent, size);
            var image = rect.gameObject.AddComponent<Image>();
            HudPaperStyle.Apply(image, key);
            image.raycastTarget = false;
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
            shadow.effectDistance = new Vector2(0f, key ? -2f : -3f);
            return rect;
        }

        void Hide()
        {
            if (_canvas != null && _canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            _requested = false;
            Hide();
        }

        void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }
    }
}
