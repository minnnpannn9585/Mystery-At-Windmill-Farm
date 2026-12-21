using UnityEngine;

namespace EggRescue
{
    // The component sits at the outer edge of the boards. Both markers are at foot height.
    [DefaultExecutionOrder(110)]
    public sealed class CrowTowerLeap : MonoBehaviour
    {
        [SerializeField] Transform hay;
        [SerializeField] Transform looseStraw;
        [SerializeField] AudioClip wind, rustle;

        const float RunUp = .43f, Flight = 1.94f, Settle = 1.03f;
        const float ExitYaw = 39f;
        static readonly Quaternion ExitHeading = Quaternion.Euler(0f, ExitYaw, 0f);
        static CrowTowerLeap _tower;
        public static bool IsPlaying => _tower && _tower._player;

        TowerLeapPrompt _prompt;
        PlayerController _player;
        CharacterController _body;
        Animator _animator;
        Transform _left, _right;
        Camera _camera;
        ThirdPersonCamera _follow;
        AudioSource _audio;
        Transform[] _wisps;
        Vector3 _start, _edge, _end, _hayOrigin, _leftScale, _rightScale;
        Quaternion _startRotation, _heading;
        float _elapsed, _fov, _startYaw, _startPitch;
        bool _launched, _landed;

        void OnEnable() => _tower = this;

        void OnDisable()
        {
            if (_player) Finish(false);
            if (_prompt) _prompt.Show(false);
            if (_tower == this) _tower = null;
        }

        bool AtOpening(PlayerController player)
        {
            if (!player || !hay || !player.OnFoot || GameEvents.InputLocked || LinearCase.Busy) return false;
            var d = player.transform.position - transform.position;
            return d.x >= -.25f && d.x < 1.73f && Mathf.Abs(d.y - .5f) < .33f && Mathf.Abs(d.z) < .78f;
        }

        internal static bool TryJump(PlayerController player)
        {
            if (!_tower || !_tower.AtOpening(player)) return false;
            var camera = Camera.main;
            if (!camera || !camera.TryGetComponent(out ThirdPersonCamera follow) || !follow.enabled) return false;
            _tower.Begin(player, camera, follow);
            return true;
        }

        internal static void Cancel(PlayerController player)
        {
            if (IsPlaying && _tower._player == player) _tower.Finish(false);
        }

        void Begin(PlayerController player, Camera camera, ThirdPersonCamera follow)
        {
            _player = player;
            _body = player.GetComponent<CharacterController>();
            _animator = player.GetComponentInChildren<Animator>();
            _camera = camera;
            _fov = camera.fieldOfView;
            _follow = follow;
            _startYaw = follow.Yaw;
            _startPitch = follow.Pitch;
            _start = player.transform.position;
            _startRotation = player.transform.rotation;
            var footOffset = Vector3.up * (_start.y - _body.bounds.min.y);
            _edge = transform.position + footOffset;
            _hayOrigin = hay.position;
            _end = _hayOrigin + footOffset;
            _heading = Quaternion.LookRotation(Vector3.ProjectOnPlane(_end - _edge, Vector3.up));
            _elapsed = 0f;
            _launched = _landed = false;
            if (_prompt) _prompt.Show(false);
            _body.enabled = false;
            _follow.enabled = false;
            if (!_audio)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
            }
            if (_animator)
            {
                var trunk = _animator.transform.Find("Duck_rigged/Root/Body");
                _left = trunk ? trunk.Find("Wing.L") : null;
                _right = trunk ? trunk.Find("Wing.R") : null;
                if (_left) _leftScale = _left.localScale;
                if (_right) _rightScale = _right.localScale;
                _animator.SetFloat("Speed", Vector3.Distance(_edge, _start) > .38f ? 2f : 0f);
            }
        }

        void LateUpdate()
        {
            if (!_player)
            {
                var show = AtOpening(PlayerController.Instance);
                if (show && !_prompt) _prompt = gameObject.AddComponent<TowerLeapPrompt>();
                if (_prompt) _prompt.Show(show);
                return;
            }
            if (!_camera || !_follow || !hay) { Finish(false); return; }
            _elapsed += Time.deltaTime;
            float air = _elapsed - RunUp;
            float impact = air - Flight;
            if (impact >= Settle) { Finish(true); return; }

            if (air < 0f)
            {
                float run = Ease(0f, .34f, _elapsed);
                float anticipation = Ease(.24f, RunUp, _elapsed);
                var p = Vector3.Lerp(_start, _edge, run);
                p.y = Mathf.Lerp(_start.y, _edge.y, Ease(0f, .16f, _elapsed)) - .082f * anticipation;
                var yaw = Quaternion.Slerp(_startRotation, _heading, run);
                _player.transform.SetPositionAndRotation(p, yaw * Quaternion.Euler(13f * anticipation, 0f, 0f));
            }
            else if (impact < 0f) Fly(air / Flight);
            else Land(impact);

            FrameShot(air, impact);
        }

        void Fly(float t)
        {
            if (!_launched)
            {
                _launched = true;
                if (wind) _audio.PlayOneShot(wind);
                if (_animator)
                {
                    _animator.SetBool("Grounded", false);
                    _animator.SetTrigger("Jump");
                }
            }

            // Stretch the apex, then accelerate through the descent without slowing the world.
            float brake = Mathf.InverseLerp(.68f, 1f, t);
            float u = t * (.64f + .36f * t) + .71f * brake * brake * (1f - t);
            var p = Vector3.Lerp(_edge, _end, u);
            p.y += 21.7f * u * (1f - u) - .082f * (1f - Ease(0f, .08f, t));
            p.x -= 3.1f * u * (1f - u);
            float pitch = Mathf.Lerp(13f, -14f, Ease(0f, .13f, t)) + 68f * Ease(.14f, .73f, t)
                - 46f * Ease(.85f, 1f, t);
            _player.transform.SetPositionAndRotation(p, _heading * Quaternion.Euler(pitch, 0f, -9f * Mathf.Sin(t * Mathf.PI * 2f)));
            float spread = Ease(.03f, .27f, t) * (1f - Ease(.91f, 1f, t));
            var lift = _player.transform.up * (.16f + .32f * Mathf.Sin(t * 15f)) - _player.transform.forward * .1f;
            Spread(_left, _leftScale, lift - _player.transform.right, spread);
            Spread(_right, _rightScale, lift + _player.transform.right, spread);
        }

        static void Spread(Transform wing, Vector3 scale, Vector3 outward, float amount)
        {
            if (!wing || wing.childCount == 0) return;
            scale.y *= 1f + .32f * amount;
            wing.localScale = scale;
            var axis = wing.GetChild(0).position - wing.position;
            var extend = Quaternion.FromToRotation(axis, outward);
            wing.rotation = Quaternion.Slerp(Quaternion.identity, extend, amount) * wing.rotation;
        }

        void Land(float t)
        {
            if (!_landed)
            {
                _landed = true;
                if (rustle) _audio.PlayOneShot(rustle);
                Stand();
                if (looseStraw && _wisps == null)
                {
                    _wisps = new Transform[8];
                    _wisps[0] = looseStraw;
                    for (int i = 1; i < _wisps.Length; ++i)
                        _wisps[i] = Instantiate(looseStraw, looseStraw.parent);
                }
            }
            float sink = Mathf.Sin(16f * t) * Mathf.Exp(-6f * t) * (1f - Ease(.36f, .62f, t));
            hay.position = _hayOrigin - Vector3.up * (.14f * sink);
            var turn = Quaternion.Slerp(_heading, ExitHeading, Ease(.25f, .86f, t));
            _player.transform.SetPositionAndRotation(_end - Vector3.up * (.43f * sink),
                turn * Quaternion.Euler(8f * (1f - Ease(0f, .21f, t)) + 10f * sink, 0f, 0f));
            if (_wisps == null) return;
            for (int i = 0; i < _wisps.Length; ++i)
            {
                float u = Mathf.Clamp01(t / (.59f + .095f * (i * 3 % 5)));
                var tuft = _wisps[i];
                tuft.gameObject.SetActive(u < 1f);
                var angle = Quaternion.Euler(0f, i * 137.5f, 0f);
                tuft.position = _hayOrigin + angle * Vector3.forward * (.26f + (.63f + i * .07f) * u)
                    + Vector3.up * ((2.1f + .51f * (i % 4)) * u * (1f - u));
                tuft.rotation = angle * Quaternion.Euler(45f + 250f * u, 0f, i * 73f + u * 97f);
                tuft.localScale = Vector3.one * ((.55f + .08f * (i % 4)) * (1f - Ease(.63f, 1f, u)));
            }
        }

        void FrameShot(float air, float impact)
        {
            var focus = _player.transform.position;
            Vector3 pos;
            float fov;
            if (air < .93f)
            {
                // Start on the crow and the ledge, arcing out to the duck's profile.
                float arc = Ease(-.36f, 1.15f, air);
                var offset = Vector3.Lerp(new Vector3(-2.1f, .44f, 2.42f), new Vector3(-.67f, -.31f, 2.88f), arc);
                pos = focus + offset;
                focus += Vector3.right * Mathf.Lerp(.25f, -.14f, arc);
                fov = Mathf.Lerp(43f, 37f, arc);
            }
            else if (impact < -.25f)
            {
                // Follow over the shoulder. Keep the landing visible below the wings.
                float drop = Ease(.93f, Flight - .25f, air);
                pos = focus + Vector3.Lerp(new Vector3(.33f, 2.56f, -.74f), new Vector3(-.18f, 3.1f, -.94f), drop);
                focus += Vector3.forward * Mathf.Lerp(.14f, -.13f, drop);
                fov = Mathf.Lerp(52f, 60f, drop);
            }
            else
            {
                // Let the duck drop into a steadier view of the straw.
                float height = Mathf.Max(0f, focus.y - _end.y);
                pos = _end + new Vector3(-2.55f, 1.12f + height * .57f, 1.46f);
                float shake = Mathf.Max(0f, impact);
                pos.y -= .09f * Mathf.Sin(26f * shake) * Mathf.Exp(-8f * shake);
                focus = Vector3.Lerp(_end, focus, impact < 0f ? .84f : .4f);
                fov = 44f + 3.2f * height;
            }
            if (impact > .19f)
            {
                // Orbit toward the open lane and blend to the collision-tested gameplay camera.
                float blend = Ease(.19f, Settle, impact);
                _follow.SetView(ExitYaw, 16f);
                var view = _camera.transform;
                var arm = view.position - _end;
                // Pass inside the mossy boulder at the back of the haystack.
                pos = Vector3.Lerp(pos, view.position, blend);
                focus = Vector3.Lerp(focus, view.position + view.forward * arm.magnitude, blend);
                fov = Mathf.Lerp(fov, _fov, blend);
            }
            _camera.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
            _camera.fieldOfView = fov;
        }

        void Stand()
        {
            if (_left) _left.localScale = _leftScale;
            if (_right) _right.localScale = _rightScale;
            if (!_animator) return;
            _animator.ResetTrigger("Jump");
            _animator.SetFloat("Speed", 0f);
            _animator.SetBool("Grounded", true);
        }

        void Finish(bool completed)
        {
            if (hay) hay.position = _hayOrigin;
            if (_wisps != null)
                foreach (var tuft in _wisps) if (tuft) tuft.gameObject.SetActive(false);
            if (_audio && !completed) _audio.Stop();
            Stand();
            if (_player) _player.transform.SetPositionAndRotation(completed ? _end : _start, completed ? ExitHeading : _startRotation);
            if (_body) _body.enabled = true;
            if (_camera) _camera.fieldOfView = _fov;
            if (_follow)
            {
                _follow.enabled = true;
                if (completed) _follow.SetView(ExitYaw, 16f);
                else _follow.SetView(_startYaw, _startPitch);
            }
            _player = null;
        }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
    }
}
