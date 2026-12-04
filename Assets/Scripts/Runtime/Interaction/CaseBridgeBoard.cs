using UnityEngine;
namespace EggRescue
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CaseBridgeBoard : MonoBehaviour
    {
        // CharacterControllers can already occupy the planks when restored. Check
        // the player's feet directly, including on that first frame after restore.
        BoxCollider board;
        void Awake() { board = GetComponent<BoxCollider>(); }
        void LateUpdate()
        {
            var player = PlayerController.Instance;
            if (!player || !LinearCase.Active || LinearCase.Busy || GameEvents.InputLocked) return;
            var p = transform.InverseTransformPoint(player.transform.position) - board.center;
            Vector3 half = board.size * .5f;
            if (Mathf.Abs(p.x)>half.x || Mathf.Abs(p.z)>half.z || Mathf.Abs(p.y)>half.y) return;
            if (!string.IsNullOrEmpty(LinearCase.Prompt("bridge"))) LinearCase.Interact("bridge");
        }
    }
}
