using System.Collections.Generic;
using UnityEngine;

namespace EggRescue
{
    /// <summary>
    /// 音乐场的执行端。常驻对象，负责把「当前生效的音乐场」平滑映射到 BGM 声源：
    /// 室内 → 增益降到 2/3；水下 → 低通闷响；离开 → 恢复原样。
    ///
    /// 只改 BGM 声源自身的 volume / AudioLowPassFilter，从不写 AudioListener.volume，
    /// 因此全局音效设置始终是最终总闸（用户 2026-12-09 口径）。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MusicZoneDirector : MonoBehaviour
    {
        public static MusicZoneDirector Instance { get; private set; }

        public const float OpenCutoffHz = 22000f;
        const float OpenResonance = 1f;

        readonly List<MusicZone> _active = new List<MusicZone>();

        AudioSource _bgm;
        AudioLowPassFilter _filter;
        float _baseVolume = 1f;

        float _fromScale = 1f;
        float _toScale = 1f;
        float _fromCutoff = OpenCutoffHz;
        float _toCutoff = OpenCutoffHz;
        float _fromResonance = OpenResonance;
        float _toResonance = OpenResonance;
        float _progress = 1f;
        float _fade = 1.2f;

        public float CurrentVolumeScale { get { return _toScale; } }
        public float CurrentCutoffHz { get { return _toCutoff; } }
        public float SmoothedVolumeScale { get { return _currentScale; } }
        public float SmoothedCutoffHz { get { return _currentCutoff; } }
        public int ActiveZoneCount { get { return _active.Count; } }
        public MusicZone CurrentZone { get { return _active.Count > 0 ? _active[_active.Count - 1] : null; } }

        float _currentScale = 1f;
        float _currentCutoff = OpenCutoffHz;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("MusicZoneDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicZoneDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Attach(BackgroundMusic.CurrentSource);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Attach(AudioSource source)
        {
            _bgm = source;
            if (_bgm == null) return;
            _baseVolume = _bgm.volume;
            _filter = _bgm.GetComponent<AudioLowPassFilter>();
            if (_filter == null) _filter = _bgm.gameObject.AddComponent<AudioLowPassFilter>();
            _filter.enabled = true;
            _filter.cutoffFrequency = OpenCutoffHz;
            _filter.lowpassResonanceQ = OpenResonance;
        }

        public static void Enter(MusicZone zone)
        {
            if (Instance != null) Instance.EnterInternal(zone);
        }

        public static void Exit(MusicZone zone)
        {
            if (Instance != null) Instance.ExitInternal(zone);
        }

        void EnterInternal(MusicZone zone)
        {
            if (zone == null || _active.Contains(zone)) return;
            _active.Add(zone);
            Retarget();
        }

        void ExitInternal(MusicZone zone)
        {
            if (zone == null || !_active.Remove(zone)) return;
            Retarget();
        }

        /// <summary>供调试 / 测试一键清空，不改动持久对象。</summary>
        public static void ClearAll()
        {
            if (Instance != null) Instance.ClearInternal();
        }

        void ClearInternal()
        {
            _active.Clear();
            Retarget();
        }

        void Retarget()
        {
            var zone = CurrentZone;
            if (zone == null)
            {
                _toScale = 1f;
                _toCutoff = OpenCutoffHz;
                _toResonance = OpenResonance;
                _fade = 1.2f;
            }
            else
            {
                _fade = zone.FadeSeconds;
                if (zone.Kind == MusicZone.ZoneKind.Indoor)
                {
                    _toScale = zone.IndoorVolumeScale;
                    _toCutoff = OpenCutoffHz;
                    _toResonance = OpenResonance;
                }
                else
                {
                    _toScale = 1f;
                    _toCutoff = zone.UnderwaterCutoffHz;
                    _toResonance = zone.UnderwaterResonance;
                }
            }

            // 从「当前实际听感」继续过渡，避免中途切区时音量跳变。
            _fromScale = _currentScale;
            _fromCutoff = _currentCutoff;
            _fromResonance = _filter != null ? _filter.lowpassResonanceQ : OpenResonance;
            _progress = 0f;
        }

        void Update()
        {
            var src = BackgroundMusic.CurrentSource;
            if (src != _bgm) Attach(src);
            if (_bgm == null) return;

            if (_progress < 1f)
            {
                _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / Mathf.Max(0.05f, _fade));
                var t = _progress * _progress * (3f - 2f * _progress); // smoothstep
                _currentScale = Mathf.Lerp(_fromScale, _toScale, t);
                _currentCutoff = Mathf.Lerp(_fromCutoff, _toCutoff, t);
                _bgm.volume = _baseVolume * _currentScale;

                if (_filter != null)
                {
                    _filter.cutoffFrequency = _currentCutoff;
                    _filter.lowpassResonanceQ = Mathf.Lerp(_fromResonance, _toResonance, t);
                }
            }
        }
    }
}
