using UnityEngine;

namespace EggRescue.Recaps
{
    /// <summary>Small, independent paper movements on an unkeyed child of the shot.</summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class RecapIdle : MonoBehaviour
    {
        [Min(.1f)] public float period = 3;
        public float phase;
        public Vector2 drift;
        public float tilt;
        public float breath;
        [Tooltip("持续转动的层，每秒角度")]
        public float spin;
        [Tooltip("只在对应线索等待点击时轻轻抬起这张剪片")]
        public RectTransform clue;

        RectTransform layer;
        Vector2 origin;
        Quaternion rotation;
        Vector3 scale;
        ChapterRecap player;
        float clock;
        float lift;

        void Awake()
        {
            Capture();
            if (clue) player = GetComponentInParent<ChapterRecap>();
        }

        void Capture()
        {
            layer = (RectTransform)transform;
            origin = layer.anchoredPosition;
            rotation = layer.localRotation;
            scale = layer.localScale;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            clock += dt;
            bool focus = player && player.Waiting && player.Current.area == clue;
            float target = focus ? (player.Hovering ? 1 : .44f) : 0;
            lift = Mathf.MoveTowards(lift, target, dt * (focus ? 6f : 18f));
            Sample(clock, lift);
        }

        // Moving the paper from its original pose keeps the edges from creeping as time passes.
        internal void Sample(float seconds, float focus)
        {
            if (!layer) Capture();
            float u = seconds * (2 * Mathf.PI / Mathf.Max(.1f, period)) + phase;
            float wave = Mathf.Sin(u);
            float lag = Mathf.Sin(u - .55f);
            float beat = focus * (.68f + .32f * Mathf.Sin(seconds * 5.6f + phase));
            if (drift != Vector2.zero || clue)
                layer.anchoredPosition = origin + new Vector2(drift.x * Mathf.Cos(u), drift.y * wave + beat * 8);
            if (tilt != 0 || spin != 0 || clue)
                layer.localRotation = rotation * Quaternion.Euler(0, 0,
                    spin * seconds + tilt * (.84f * lag + .16f * Mathf.Sin(2 * u)) + focus * wave * 2.8f);
            if (breath != 0 || clue)
            {
                float rise = 1 + .045f * beat;
                layer.localScale = new Vector3(scale.x * (rise - breath * wave * .4f),
                    scale.y * (rise + breath * wave), scale.z);
            }
        }
    }
}
