using UnityEngine;

namespace EggRescue
{
    /// <summary>
    /// 可自由摆放的音乐场：一个纯 Trigger 长方体，进入后按类型处理当前 BGM，离开后渐变恢复。
    ///
    /// 约定（用户 2026-12-09 需求）：
    /// · 室内 —— BGM 逐渐降到原音量的 2/3，只改声源增益，不碰 AudioListener.volume，
    ///   所以「全局音效设置」依旧是最终总闸，玩家听感只是变轻。
    /// · 水下 —— 在 BGM 声源上挂低通滤波并压低截止频率，做常规水下闷响。
    /// · 除 Overlap 外不产生任何碰撞，不要 Rigidbody。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    [AddComponentMenu("EggRescue/Audio/Music Zone")]
    public sealed class MusicZone : MonoBehaviour
    {
        public enum ZoneKind
        {
            Indoor,
            Underwater
        }

        [SerializeField] ZoneKind kind = ZoneKind.Indoor;

        [Header("Indoor")]
        [SerializeField, Range(0.05f, 1f)] float indoorVolumeScale = 2f / 3f;

        [Header("Underwater")]
        [SerializeField, Range(200f, 20000f)] float underwaterCutoffHz = 700f;
        [SerializeField, Range(0.1f, 10f)] float underwaterResonance = 1.2f;

        [Header("Transition")]
        [SerializeField, Range(0.05f, 10f)] float fadeSeconds = 1.2f;

        public ZoneKind Kind { get { return kind; } }
        public float IndoorVolumeScale { get { return indoorVolumeScale; } }
        public float UnderwaterCutoffHz { get { return underwaterCutoffHz; } }
        public float UnderwaterResonance { get { return underwaterResonance; } }
        public float FadeSeconds { get { return fadeSeconds; } }

        BoxCollider _trigger;

        void Awake()
        {
            _trigger = GetComponent<BoxCollider>();
            if (_trigger == null) _trigger = gameObject.AddComponent<BoxCollider>();
            _trigger.isTrigger = true;
        }

        void Reset()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            if (box.size == Vector3.one) box.size = new Vector3(4f, 3f, 4f);
        }

        void OnValidate()
        {
            var box = GetComponent<BoxCollider>();
            if (box != null && !box.isTrigger) box.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (IsPlayer(other)) MusicZoneDirector.Enter(this);
        }

        void OnTriggerExit(Collider other)
        {
            if (IsPlayer(other)) MusicZoneDirector.Exit(this);
        }

        static bool IsPlayer(Collider other)
        {
            if (other == null) return false;
            if (other.CompareTag("Player")) return true;
            return other.GetComponentInParent<EggRescue.PlayerController>() != null;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = kind == ZoneKind.Indoor
                ? new Color(0.25f, 0.55f, 1f, 0.35f)
                : new Color(0.15f, 0.85f, 0.95f, 0.35f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = kind == ZoneKind.Indoor
                ? new Color(0.35f, 0.65f, 1f, 0.9f)
                : new Color(0.25f, 0.95f, 1f, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
#endif
    }
}
