using UnityEngine;

namespace EggRescue
{
    /// <summary>
    /// 玩家与地形草的交互驱动（2026-12-09 需求）。
    ///
    /// 项目现状：草不是 Terrain detail，而是 6 个 Tree Prototype（P_Grass_01/03_Summer_*），
    /// 共用 ANGRYMESH/Stylized Pack/Grass，以 GPU Instancing 绘制。给每株草挂 Collider 或
    /// Rigidbody 既不可行也没有必要，因此采用**材质顶点位移**：本脚本每帧把玩家脚底坐标、
    /// 移动方向、作用半径写进全局 Shader 参数，shader 在顶点阶段按世界距离把叶片径向推开，
    /// 叶尖权重取顶点色 R（根 0 / 尖 1），与原有风摆叠加互不影响。
    ///
    /// 草离开半径后 t 自然衰减为 0，无需记录「被压过的草」，也就没有恢复队列。
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class GrassInteractionDriver : MonoBehaviour
    {
        public static GrassInteractionDriver Instance { get; private set; }

        [Header("Push")]
        [SerializeField, Range(0.2f, 4f)] float pushRadius = 0.95f;
        [SerializeField, Range(0f, 1f)] float pushStrength = 0.26f;
        [SerializeField, Range(0f, 1f)] float directionBias = 0.2f;

        [Header("Follow")]
        [SerializeField, Range(1f, 30f)] float followSharpness = 14f;
        [SerializeField, Range(0f, 2f)] float stopSpeedEpsilon = 0.05f;

        Vector3 _center;
        Vector3 _moveDir = Vector3.forward;
        Vector3 _lastPlayerPos;
        bool _initialized;
        bool _active;

        public float PushRadius { get { return pushRadius; } }
        public float PushStrength { get { return pushStrength; } }
        public Vector3 PushCenter { get { return _center; } }
        public bool IsActive { get { return _active; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("GrassInteractionDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<GrassInteractionDriver>();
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
            WriteParams();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Shader.SetGlobalFloat("_GrassPushStrength", 0f);
            }
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null)
            {
                _active = false;
                Shader.SetGlobalFloat("_GrassPushStrength", 0f);
                return;
            }

            var pos = player.transform.position;
            if (!_initialized)
            {
                _initialized = true;
                _lastPlayerPos = pos;
                _center = pos;
            }

            var dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var velocity = (pos - _lastPlayerPos) / dt;
            _lastPlayerPos = pos;

            if (velocity.sqrMagnitude > stopSpeedEpsilon * stopSpeedEpsilon)
                _moveDir = velocity.normalized;

            // 跟随做一点平滑，避免 CharacterController 的逐帧抖动让草"闪烁"。
            var k = 1f - Mathf.Exp(-followSharpness * dt);
            _center = Vector3.Lerp(_center, pos, k);

            _active = true;
            WriteParams();
        }

        void WriteParams()
        {
            Shader.SetGlobalVector("_GrassPushCenter", _center);
            Shader.SetGlobalVector("_GrassPushDir", new Vector4(_moveDir.x, 0f, _moveDir.z, 0f));
            Shader.SetGlobalFloat("_GrassPushRadius", pushRadius);
            Shader.SetGlobalFloat("_GrassPushStrength", _active ? pushStrength : 0f);
            Shader.SetGlobalFloat("_GrassPushDirBias", directionBias);
        }

        void OnValidate()
        {
            if (Application.isPlaying) WriteParams();
        }
    }
}
