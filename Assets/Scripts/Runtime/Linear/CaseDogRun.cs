using System;
using System.Collections.Generic;
using UnityEngine;

namespace EggRescue
{
    // A temporary, non-interactive performance using the existing yellow dog's model.
    // Its authored poses and dialogue anchors stay put. The FBX has no walking clip.
    internal sealed class CaseDogRun : MonoBehaviour
    {
        sealed class Skin
        {
            public Mesh copy;
            public Vector3[] original, body, output;
            public Matrix4x4 bodyToMesh;
        }
        readonly List<Skin> skins = new List<Skin>();
        Vector3[] path;
        int next;
        float phase, velocity;
        bool arriving;
        Action finish;
        public bool Moving { get { return path != null && next < path.Length; } }

        public static CaseDogRun Create(GameObject model, Vector3 start)
        {
            if (!model) return null;
            var go = new GameObject("大黄 · 循迹途中");
            go.transform.position = start;
            var run = go.AddComponent<CaseDogRun>();
            // Reuse just the visual prefab. No NPC, clue, currency or dialogue hook
            // is attached to the traveller. Preserve the imported mesh scale.
            var clone = Instantiate(model, go.transform);
            clone.name = "大黄";
            clone.transform.localPosition = Vector3.zero;
            clone.transform.rotation = model.transform.rotation;
            clone.transform.localScale = model.transform.lossyScale;
            clone.SetActive(true);
            foreach(var c in clone.GetComponentsInChildren<Collider>(true)) c.enabled=false;

            // Align the mesh's nose with the moving root's +Z, independent of the
            // artist's FBX axes or the barn dog's placed rotation.
            foreach(var r in clone.GetComponentsInChildren<Renderer>())
                if(r.name == "dognose")
                {
                    var face=Vector3.ProjectOnPlane(r.bounds.center - start,Vector3.up);
                    if(face.sqrMagnitude>.001f)
                        clone.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(face))*clone.transform.rotation;
                    break;
                }
            foreach(var f in clone.GetComponentsInChildren<MeshFilter>())
            {
                var source=f.sharedMesh;
                if(!source || !source.isReadable) continue;
                var copy=Instantiate(source);
                copy.name=source.name+" (trot)";
                copy.MarkDynamic();
                f.sharedMesh=copy;
                var points=source.vertices;
                var relative=go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var s=new Skin{ copy=copy, original=points, body=new Vector3[points.Length],
                    output=new Vector3[points.Length], bodyToMesh=relative.inverse };
                for(int i=0;i<points.Length;i++)s.body[i]=relative.MultiplyPoint3x4(points[i]);
                run.skins.Add(s);
            }
            return run;
        }

        public void Depart(Vector3 nearBank)
        {
            SetRoute(new[]{new Vector3(-31f,-3.4f,-15f),new Vector3(-31f,-3.2f,-9f),
                new Vector3(-30f,-3.2f,-5f),new Vector3(-27.4f,-3.4f,-.55f),
                nearBank + new Vector3(1.2f,-.65f,-2.1f),nearBank},false,null);
        }

        public void Cross(Transform nearBank, Vector3 destination, Action onArrive)
        {
            // Restoring a dogTrail checkpoint may have no transient traveller.
            // The bridge shot starts at its safe, visible centreline.
            transform.position=nearBank.position + nearBank.forward*1.65f;
            SetRoute(new[]{nearBank.position+nearBank.forward*6.8f,nearBank.position+nearBank.forward*12.7f,
                new Vector3(-41f,-3.1f,17f),destination},true,onArrive);
        }

        void SetRoute(Vector3[] points,bool crossing,Action done)
        {
            path=points; next=0; velocity=0f; arriving=crossing; finish=done;
            var d=Vector3.ProjectOnPlane(path[0]-transform.position,Vector3.up);
            if(d.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(d);
        }

        void Update() { Step(Time.deltaTime); }

        void Step(float dt)
        {
            if(!Moving || GameEvents.Paused) return;
            if(dt<=0) return;
            var p=transform.position;
            var d=Vector3.ProjectOnPlane(path[next]-p, Vector3.up);
            float dist=d.magnitude;
            velocity=Mathf.MoveTowards(velocity,4.5f,dt*7f);
            float step=Mathf.Min(velocity*dt,dist);
            if(dist>.001f)
            {
                var dir=d/dist;
                p+=dir*step;
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),dt*320f);
            }
            // Follow nearby walkable surfaces only. Avoid hitting signs, tall walls or
            // roof meshes several metres above this ground-level path.
            if(Physics.Raycast(p + Vector3.up*.78f,Vector3.down,out var floor,2.4f,~(1<<2),QueryTriggerInteraction.Ignore))
                p.y=Mathf.MoveTowards(p.y,floor.point.y+.018f,dt*6f);
            transform.position=p;
            phase+=step*(Mathf.PI*2f/1.37f);
            Pose(1f);
            if(dist-step<.025f && ++next>=path.Length)
            {
                Pose(0f);
                if(arriving)finish?.Invoke();
            }
        }

        void Pose(float weight)
        {
            float wave=Mathf.Sin(phase);
            foreach(var s in skins)
            {
                for(int i=0;i<s.original.Length;i++)
                {
                    var v=s.body[i];
                    // A diagonal pair bears weight while the opposite pair swings.
                    // The belly is high-weight only above the paws, avoiding stretching
                    // the foot planted on the ground. Apply a small lift at the hips
                    // to take the original seated pose into its travelling stance.
                    float leg=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.045f,.47f,v.y));
                    float side=Mathf.Clamp(v.x/.065f,-1f,1f);
                    float front=Mathf.Clamp((v.z+.04f)/.14f,-1f,1f);
                    float tail=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.49f,.96f,-v.z));
                    float paw=leg*(1f-tail);
                    float pair=side*front;
                    var delta=new Vector3(
                        tail*.094f*Mathf.Sin(phase*.5f),
                        (1f-leg)*(.036f*(1f-Mathf.Cos(phase*2f))+.072f*Mathf.Clamp01(-v.z+.2f)) +
                            paw*.104f*Mathf.Max(0f,Mathf.Cos(phase)*pair),
                        paw*.165f*wave*pair);
                    s.output[i]=s.original[i]+s.bodyToMesh.MultiplyVector(delta*weight);
                }
                s.copy.vertices=s.output;
            }
        }

        void OnDestroy()
        {
            foreach(var s in skins) if(s.copy) Destroy(s.copy);
        }
    }
}
