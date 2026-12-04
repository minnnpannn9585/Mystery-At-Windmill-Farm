using TMPro;
using UnityEngine;

namespace EggRescue
{
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] float rayDistance = 3.5f;
        [SerializeField] LayerMask mask = ~0;
        [SerializeField] TMP_Text promptText;

        Interactable _current;
        WorldInteractionPrompt _worldPrompt;

        // Keep older scene/prefab bindings compatible, but retire their bottom-screen label.
        public void SetPromptLabel(TMP_Text label)
        {
            if (promptText != null) promptText.gameObject.SetActive(false);
            promptText = label;
            if (promptText != null) promptText.gameObject.SetActive(false);
        }

        void Awake()
        {
            SetPromptLabel(promptText);
            _worldPrompt = GetComponent<WorldInteractionPrompt>();
            if (_worldPrompt == null) _worldPrompt = gameObject.AddComponent<WorldInteractionPrompt>();
        }

        void OnDisable()
        {
            SetCurrent(null);
        }

        void Update()
        {
            if (GameEvents.InputLocked)
            {
                SetCurrent(null);
                return;
            }

            var camera = Camera.main;
            var hit = RaycastInteractable(camera);
            // When a witness stands on their own evidence (the frog and E12),
            // an incidental greeting must not absorb every press aimed at the clue.
            if (hit == null || (LinearCase.Active && !LinearCase.HasAction(hit.linearTarget)))
            {
                var nearby = ProximityInteractable(camera);
                if (hit == null || (nearby != null && LinearCase.HasAction(nearby.linearTarget))) hit = nearby;
            }
            SetCurrent(hit);

            if (_current != null && Input.GetKeyDown(KeyCode.E))
                _current.Interact();
        }

        Interactable RaycastInteractable(Camera camera)
        {
            var ray = camera != null
                ? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : new Ray(transform.position + Vector3.up, transform.forward);
            var hits = Physics.RaycastAll(ray, rayDistance, mask, QueryTriggerInteraction.Collide);
            Interactable best = null;
            var bestDist = float.MaxValue;
            bool bestAction = false;
            for (var i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (col.GetComponentInParent<PlayerController>() != null) continue;
                var interactable = col.GetComponentInParent<Interactable>();
                if (interactable == null || !interactable.InteractionEnabled) continue;
                if (Vector3.Distance(transform.position, hits[i].point) > interactable.MaxDistance) continue;
                bool action = LinearCase.Active && LinearCase.HasAction(interactable.linearTarget);
                if ((bestAction && !action) || (bestAction == action && hits[i].distance >= bestDist)) continue;
                bestAction = action;
                bestDist = hits[i].distance;
                best = interactable;
            }
            return best;
        }

        Interactable ProximityInteractable(Camera camera)
        {
            var origin = transform.position + Vector3.up * 0.9f;
            var cols = Physics.OverlapSphere(origin, rayDistance, mask, QueryTriggerInteraction.Collide);
            Interactable best = null;
            var bestScore = float.MaxValue;
            bool bestAction = false;
            var cam = camera != null ? camera.transform : transform;
            for (var i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null) continue;
                if (col.GetComponentInParent<PlayerController>() != null) continue;
                var interactable = col.GetComponentInParent<Interactable>();
                if (interactable == null || !interactable.InteractionEnabled) continue;
                var to = interactable.transform.position - origin;
                var dist = to.magnitude;
                if (dist > interactable.MaxDistance) continue;
                var dir = dist > 0.01f ? to / dist : cam.forward;
                if (Vector3.Dot(cam.forward, dir) < 0.25f) continue;
                bool action = LinearCase.Active && LinearCase.HasAction(interactable.linearTarget);
                if ((bestAction && !action) || (bestAction == action && dist >= bestScore)) continue;
                bestAction = action;
                bestScore = dist;
                best = interactable;
            }
            return best;
        }

        void SetCurrent(Interactable next)
        {
            _current = next;
            if (promptText != null) promptText.gameObject.SetActive(false);
            if (_worldPrompt != null) _worldPrompt.SetTarget(next);
        }
    }
}
