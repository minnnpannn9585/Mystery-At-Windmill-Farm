using UnityEngine;
namespace EggRescue
{
    // Keep the movable target alive when a prop is taken so its journal and dialogue
    // still use the same logical location after a save/load.
    public sealed class ClearingStoryScenery : MonoBehaviour
    {
        public GameObject visual;
        public string revealAfter;
        public string hideAfter;
        [Tooltip("Optional quiet call, played once when the player approaches the eaves.")]
        public AudioClip nearbyCall;
        AudioSource voice;
        bool withinEarshot;
        float lastCall = -20f;

        void Update()
        {
            if (!nearbyCall || !PlayerController.Instance || GameEvents.InputLocked) return;
            float d = (transform.position - PlayerController.Instance.transform.position).sqrMagnitude;
            if (d > 49f) { withinEarshot=false; return; }
            if (d > 25f || withinEarshot) return;
            withinEarshot=true;
            if (Time.time - lastCall < 12f) return;
            if (!voice)
            {
                voice=gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;
                voice.spatialBlend=.85f;
                voice.rolloffMode=AudioRolloffMode.Linear;
                voice.minDistance=2f;
                voice.maxDistance=8f;
                voice.volume=.34f;
            }
            lastCall=Time.time;
            voice.PlayOneShot(nearbyCall);
        }

        void LateUpdate()
        {
            if (!visual) return;
            bool visible = (string.IsNullOrEmpty(revealAfter) || LinearCase.Done(revealAfter))
                && (string.IsNullOrEmpty(hideAfter) || !LinearCase.Done(hideAfter));
            if (visible != visual.activeSelf) visual.SetActive(visible);
        }
    }
}
