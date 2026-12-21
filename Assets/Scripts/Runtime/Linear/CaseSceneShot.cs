using UnityEngine;

namespace EggRescue
{
    // Both shots use scene anchors so moving the clearing does not move a camera
    // destination out from under its subject.
    internal static class CaseSceneShot
    {
        static ThirdPersonCamera follow;
        static float oldYaw, oldPitch;
        static bool wasEnabled, facingBridge;

        internal static void Begin(string target)
        {
            if (target != "bridge" && target != "pigeon") return;
            var cam = ThirdPersonCamera.Instance;
            if (!cam || !cam.enabled) return;
            Vector3 eye, look;
            if (target == "pigeon")
            {
                Transform eaves = null;
                foreach (var point in Object.FindObjectsOfType<Interactable>())
                    if (point.linearTarget == target) { eaves = point.transform; break; }
                if (!eaves) return;
                var scenery = eaves.GetComponent<ClearingStoryScenery>();
                var perch = scenery && scenery.visual ? scenery.visual.transform.position : eaves.position;
                eye = perch + eaves.rotation * new Vector3(-1.16f, .96f, -1.46f);
                look = perch + Vector3.up * .32f;
            }
            else
            {
                var board = Object.FindObjectOfType<CaseBridgeBoard>();
                var player = PlayerController.Instance;
                if (!board || !player) return;
                var across = board.transform.forward;
                eye = player.transform.position - across * 2.2f + Vector3.up * 1.8f + board.transform.right * .48f;
                look = board.transform.position + across * 15f + Vector3.up * 2.8f;
            }
            oldYaw = cam.Yaw; oldPitch = cam.Pitch;
            follow = cam; wasEnabled = cam.enabled; facingBridge = target == "bridge";
            // The checkpoint is committed while this frame is held. Save the far-bank
            // view as the orbit camera's heading, including if the player quits here.
            if (facingBridge) cam.SetView(Quaternion.LookRotation(look-eye).eulerAngles.y,8f);
            cam.enabled = false;
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
        }

        internal static void End()
        {
            if (!follow) return;
            var cam=follow; follow=null;
            float yaw=facingBridge?cam.transform.eulerAngles.y:oldYaw;
            cam.enabled=wasEnabled;
            cam.SetView(yaw,facingBridge?8f:oldPitch);
        }
    }
}
