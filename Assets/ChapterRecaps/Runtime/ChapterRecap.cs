using System;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace EggRescue.Recaps
{
    /// <summary>One scene, one clip. Stop the local playhead exactly on each piece of evidence.</summary>
    [DisallowMultipleComponent]
    public sealed class ChapterRecap : MonoBehaviour
    {
        [Serializable]
        public sealed class Clue
        {
            [Min(0)] public float time;
            public RectTransform area;
            [Tooltip("星光离线索中心的偏移，单位为画布像素")]
            public Vector2 glint;
        }

        [Serializable]
        public sealed class Sound
        {
            [Min(0)] public float time;
            public AudioClip clip;
            [Range(0, 1)] public float volume = .5f;
        }

        [Header("镜头和停顿")]
        public AnimationClip film;
        public RectTransform stage;
        public Clue[] clues;
        [Header("交互提示")]
        public RectTransform spark;
        public RectTransform hand;
        public RectTransform repeat;
        [Header("声音")]
        public AudioSource speaker;
        public AudioClip click;
        public Sound[] sounds;
        [Header("单独播放用")]
        public Camera backdrop;
        public AudioListener listener;
        public UnityEvent onFinished = new UnityEvent();

        public event Action<ChapterRecap> Finished;
        public float Position { get; private set; }
        public bool IsFinished { get; private set; }
        internal bool Ready { get; private set; }
        public bool Hovering { get; private set; }
        public int Solved { get; private set; }
        public Clue Current => Solved < clues.Length ? clues[Solved] : null;
        public bool Waiting => Current != null && Position >= Current.time;

        // Optional A/B preview. Capture only this canvas's paper inks, never the masks or the host UI.
        public const string CrayonShader = "Windmill/Recaps/Crayon";
        Dictionary<Image, Material> savedInks;
        public bool OriginalColors => savedInks != null;

        public void SetOriginalColors(bool original)
        {
            if (original == OriginalColors || !Application.isPlaying) return;
            if (original)
            {
                savedInks = new Dictionary<Image, Material>();
                foreach (var image in GetComponentsInChildren<Image>(true))
                {
                    var material = image.material;
                    if (!material || !material.shader || material.shader.name != CrayonShader) continue;
                    savedInks.Add(image, material);
                    image.material = null;
                }
            }
            else
            {
                foreach (var pair in savedInks)
                    if (pair.Key) pair.Key.material = pair.Value;
                savedInks = null;
            }
        }

        PlayableGraph graph;
        AnimationClipPlayable strip;
        float idle;
        int nextSound;
        bool standalone;
        bool ownsCursor;
        CursorLockMode previousLock;
        bool previousVisible;

        void Awake()
        {
            // The backdrop never renders world objects. The host keeps its own camera and listener.
            standalone = SceneManager.sceneCount == 1;
            // Unity does not serialize ignoreListenerPause on an AudioSource.
            speaker.ignoreListenerPause = true;
            backdrop.enabled = !Array.Exists(Camera.allCameras, other => other != backdrop);
            listener.enabled = !Array.Exists(FindObjectsOfType<AudioListener>(),
                other => other != listener && other.isActiveAndEnabled);
        }

        void OnEnable()
        {
            if (!stage || !film || !speaker || !spark || !hand || !repeat ||
                clues == null || clues.Length == 0 || sounds == null ||
                Array.Exists(clues, clue => clue == null || !clue.area ||
                    clue.time < 0 || clue.time >= film.length))
            {
                Debug.LogWarning("[Recap] Incomplete scene: "+gameObject.scene.path);
                enabled = false;
                return;
            }
            previousLock = Cursor.lockState;
            previousVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ownsCursor = true;
            // Keep the controller for the Animation window only. The manual graph handles
            // both transform curves and discrete Image.sprite keys, including when paused.
            var projector = stage.GetComponent<Animator>();
            projector.runtimeAnimatorController = null;
            graph = PlayableGraph.Create(gameObject.name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            strip = AnimationClipPlayable.Create(graph, film);
            strip.SetSpeed(0);
            AnimationPlayableOutput.Create(graph, "Recap", projector).SetSourcePlayable(strip);
            graph.Play();
            Replay();
            Ready = true;
        }

        void OnDisable()
        {
            Ready = false;
            if (graph.IsValid()) graph.Destroy();
            if (!ownsCursor) return;
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisible;
            ownsCursor = false;
        }

        public void Replay()
        {
            if (!graph.IsValid()) return;
            speaker.Stop();
            IsFinished = false;
            Position = idle = 0;
            Solved = nextSound = 0;
            repeat.gameObject.SetActive(false);
            HidePrompt();
            DrawFrame();
        }

        void DrawFrame()
        {
            strip.SetTime(Position);
            graph.Evaluate(0);
        }

        void Update()
        {
            if (!Ready) return;
            var point = (Vector2)Input.mousePosition;
            bool down = Input.GetMouseButtonDown(0);
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                point = touch.position;
                down = touch.phase == TouchPhase.Began;
            }

            if (IsFinished)
            {
                if (standalone && down && RectTransformUtility.RectangleContainsScreenPoint(repeat, point))
                    Replay();
                return;
            }
            if (Waiting)
            {
                if (down && TryClick(point)) return;
                idle += Time.unscaledDeltaTime;
                ShowPrompt(point);
                return;
            }
            Advance(Mathf.Min(Time.unscaledDeltaTime, .1f));
            if (Waiting) ShowPrompt(point);
        }

        void Advance(float dt)
        {
            // No carry-over across stops, even if the application was suspended mid-shot.
            float stop = Current != null ? Current.time : film.length;
            Position = Mathf.Min(stop, Position + dt);
            DrawFrame();
            while (nextSound < sounds.Length && sounds[nextSound].time <= Position)
            {
                var sound = sounds[nextSound++];
                if (sound.clip) speaker.PlayOneShot(sound.clip, sound.volume);
            }

            if (Position >= film.length)
            {
                IsFinished = true;
                repeat.gameObject.SetActive(standalone);
                onFinished.Invoke();
                Finished?.Invoke(this);
            }
        }

        public bool TryClick(Vector2 screenPoint)
        {
            if (!isActiveAndEnabled || !Waiting || !Hit(screenPoint, true)) return false;
            Solved++;
            idle = 0;
            HidePrompt();
            if (click) speaker.PlayOneShot(click, .49f);
            // Show the first contact pose in the input frame, before the paper springs up.
            Advance(1f / 40f);
            return true;
        }

        bool Hit(Vector2 point, bool includeHand = false)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(stage, point) &&
                   (RectTransformUtility.RectangleContainsScreenPoint(Current.area, point) ||
                    RectTransformUtility.RectangleContainsScreenPoint(spark, point) ||
                    (includeHand && hand.gameObject.activeSelf &&
                        RectTransformUtility.RectangleContainsScreenPoint(hand, point)));
        }

        void HidePrompt()
        {
            Hovering = false;
            spark.gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
        }

        void ShowPrompt(Vector2 point)
        {
            var area = Current.area;
            Vector2 center = stage.InverseTransformPoint(area.TransformPoint(area.rect.center));
            spark.gameObject.SetActive(true);
            spark.anchoredPosition = center + Current.glint;
            bool hover = Hovering = Hit(point);
            float wave = Mathf.Sin(idle * 5f);
            spark.localScale = Vector3.one * ((hover ? 1.19f : .9f) + wave * .14f);
            spark.localRotation = Quaternion.Euler(0, 0, wave * 8f);

            // Point once, then leave the object clear. Repeat gently if the player waits.
            float tap = (idle - 2.6f) % 4.4f;
            bool show = !hover && tap >= 0 && tap < 1.55f;
            hand.gameObject.SetActive(show);
            if (!show) return;
            float pulse = Mathf.Pow(Mathf.Sin(tap * Mathf.PI * 2f), 2);
            hand.anchoredPosition = center + new Vector2(39, -55) + new Vector2(11, -17) * pulse;
            hand.localScale = Vector3.one * Mathf.SmoothStep(0, 1, Mathf.Min(tap, 1.55f - tap) * 7f);
        }
    }
}
