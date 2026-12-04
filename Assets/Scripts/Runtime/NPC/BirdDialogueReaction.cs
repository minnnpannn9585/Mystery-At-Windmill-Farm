using System;
using UnityEngine;

namespace EggRescue
{
    [RequireComponent(typeof(Animator))]
    public sealed class BirdDialogueReaction : MonoBehaviour
    {
        public enum Role { Hen, Detective, Hatchling }
        [SerializeField] Role role;

        Animator animator;
        int currentReaction;
        static readonly int Sad = Animator.StringToHash("Sad");
        static readonly int Grateful = Animator.StringToHash("Grateful");
        static readonly int Scared = Animator.StringToHash("Scared");
        static readonly int Cute = Animator.StringToHash("Cute");
        static readonly int Idle = Animator.StringToHash("Base Layer.Idle");

        void Awake() => animator = GetComponent<Animator>();

        void OnEnable()
        {
            DialogueManager.LinePresented += OnLine;
            GameEvents.DialogueEnded += ReturnToIdle;
        }

        void OnDisable()
        {
            DialogueManager.LinePresented -= OnLine;
            GameEvents.DialogueEnded -= ReturnToIdle;
            if (animator != null && animator.isActiveAndEnabled) ReturnToIdle();
            currentReaction = 0;
        }

        void OnLine(string module, DialogueNode line, bool firstLine)
        {
            if (firstLine) ReturnToIdle();
            if(module=="linear_case") {
                if(line==null)return;
                var speaker=line.NpcName;
                if(role==Role.Detective) {
                    if(speaker=="豆豆" || speaker=="阿满" || speaker=="米粒" || speaker=="瓜子")PlayOnce(Scared);
                } else if(speaker=="淑芬")
                    PlayOnce(role==Role.Hatchling?Cute:LinearCase.Done("comicDone")?Grateful:Sad);
                return;
            }
            if (role == Role.Detective)
            {
                if (module == "xiaojiZTT_01_FROM_DOC") PlayOnce(Scared);
                return;
            }
            if (module != "shufang_01_FROM_DOC") return;

            if (role == Role.Hatchling)
            {
                PlayOnce(Cute);
                return;
            }
            // Reunion also has narration and player lines with no hen portrait.
            var reunion = line.DocTag != null && line.DocTag.StartsWith("NGPlus", StringComparison.Ordinal);
            if (reunion || line.NpcSprite == "团聚" || line.DocTag == "1-A#13" || line.DocTag == "2-A#17")
                PlayOnce(Grateful);
            else if (currentReaction == 0)
                PlayOnce(Sad);
        }

        void PlayOnce(int trigger)
        {
            if (trigger == currentReaction) return;
            if (currentReaction != 0) animator.ResetTrigger(currentReaction);
            currentReaction = trigger;
            animator.SetTrigger(trigger);
        }

        void ReturnToIdle()
        {
            if (currentReaction == 0) return;
            animator.ResetTrigger(currentReaction);
            currentReaction = 0;
            animator.CrossFadeInFixedTime(Idle, 0.15f);
        }
    }
}
