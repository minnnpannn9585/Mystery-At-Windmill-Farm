using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue
{
    /// <summary>Adapts the authored farm objects to the linear case. Existing event
    /// subscriptions and Lua-era status variables never decide what can be investigated.</summary>
    public sealed class LinearWorld : MonoBehaviour
    {
        static LinearWorld live;
        readonly Dictionary<string, Transform> objects = new Dictionary<string, Transform>();
        readonly List<Zone> zones = new List<Zone>();
        sealed class Zone
        {
            public string target, completed;
            public Collider volume;
        }

        GameObject ladder, newborn;
        EndingController comic;
        CaseDogRun runner;
        AudioSource barnSnore;
        SpriteRenderer glint;
        Sprite glintSprite;
        Texture2D glintTexture;
        bool initialized, wasClosed, revealedChick;
        float roofWait;
        // Player feet on stable ground, recorded only in the two active climbing sections.
        Vector3 safeLanding;
        bool hasLanding;
        CharacterController playerBody;

        void Awake()
        {
            live = this;
            SuspendLegacyBehaviours();
            LinearCase.WorldChanged += Sync;
        }

        void OnDestroy()
        {
            LinearCase.WorldChanged -= Sync;
            StopRun();
            if (glintSprite) Destroy(glintSprite);
            if (glintTexture) Destroy(glintTexture);
            if (live == this) live = null;
        }

        void SuspendLegacyBehaviours()
        {
            foreach (var b in FindObjectsOfType<MonoBehaviour>(true))
            {
                if (b is DialogueAreaTrigger || b is E03EavesdropController || b is E05GrainSoakController ||
                    b is E06LadderController || b is ShuFenController || b is DaHuangController ||
                    b is BeiShangWaController || b is BlackCatInteractionController || b is CrowInteractionController ||
                    b is SecondFloorWindowController || b is TreeInteractionController ||
                    b is MouseBrotherShop || b is CheeseRefreshManager ||
                    b is ClimbPathPoint || b is InteractionPointVfx)
                    b.enabled = false;
            }
        }

        void Start()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!objects.ContainsKey(t.name)) objects.Add(t.name, t);
                    // All E points have unique prefixes except four separately placed hairs.
                    string n = t.name;
                    if (n.Length >= 5 && n[0] == 'E' && char.IsDigit(n[1]) && char.IsDigit(n[2]) && n[3] == ' ')
                    {
                        var id = n.Substring(0, 3);
                        if (!objects.ContainsKey(id)) objects.Add(id, t);
                        if (id == "E19" || id == "E20" || id == "E35" || id == "E36" ||
                            id == "E37" || id == "E38" || id == "E39") continue;
                        Bind(t, id == "E32" ? "NPC_013" : id == "E30" && n.Contains("黑色") ? "E30_black" : id);
                    }
                }

            Bind("淑芬1", "NPC_488"); Bind("淑芬2", "NPC_488"); Bind("淑芬3", "NPC_488");
            Bind("小鸡侦探团", "NPC_009"); Bind("乌鸦", "NPC_014"); Bind("黑猫", "NPC_010");
            Bind("悲伤蛙1", "NPC_012"); Bind("悲伤蛙2", "NPC_012");
            Bind("大黄", "NPC_005"); Bind("大黄 2", "NPC_005"); Bind("闪电蜗牛", "NPC_013");
            Bind("老鼠兄弟 · 墙缝", "NPC_015");
            AddZone("CrowRoofZone", "NPC_014", "crowMeet");
            AddZone("E35", "E35", "crowCall1"); AddZone("E36", "E36", "crowCall2");
            AddZone("E37", "E37", "catCall1"); AddZone("E38", "E38", "catCall2");
            AddZone("E39", "E39", "mouseHail"); AddZone("E20", "E20", "comicDone");

            var e6 = Find("E06");
            if (e6 != null && e6.TryGetComponent<E06LadderController>(out var old)) ladder = old.e06PlacedLadder;
            var mother = Find("淑芬3");
            var hub = Find("淑芬2");
            if (mother && hub)
            {
                mother.SetPositionAndRotation(hub.position, hub.rotation);
                var chick = mother.Find("SmallChick");
                if (chick) newborn = chick.gameObject;
            }
            // The serialized "beforeSpot" on the old frog controller is its parent.
            // Keep that parent active; swap only the two actual poses.
            Show("悲伤蛙", true);
            foreach (var item in objects)
            {
                // VFX names repeat. Hide each point's own inactive or active effect.
                Transform t = item.Value;
                if (t.name.StartsWith("E", StringComparison.Ordinal) || t.name == "TreeClickZone" ||
                    t.GetComponent<DialogueTrigger>() != null)
                    foreach (var child in t.GetComponentsInChildren<Transform>(true))
                        if (child.name.StartsWith("VFX_InteractionPoint", StringComparison.Ordinal) ||
                            child.name == "targetVfx") Show(child.gameObject, false);
            }
            var book = Find("Notebook");
            if (book != null)
            {
                // The original book and its HUD are managed by BookController.
                // The comic is a separate, normally inactive sibling panel.
                var ending = book.Find("Ending");
                if (ending)
                {
                    comic = ending.GetComponent<EndingController>();
                    if (!comic) comic = ending.gameObject.AddComponent<EndingController>();
                    comic.panels = new GameObject[10];
                    for (int i = 0; i < 10; ++i)
                    {
                        var panel = ending.Find((i + 1).ToString());
                        if (!panel || !panel.TryGetComponent<Image>(out var img) || !img.sprite)
                            Debug.LogError("[LinearWorld] Missing comic panel " + (i + 1));
                        else comic.panels[i] = panel.gameObject;
                    }
                }
            }
            if (!comic) Debug.LogError("[LinearWorld] Notebook/Ending missing in Mechanics_Code.");
            initialized = true;
            Sync();
        }

        Transform Find(string key) { objects.TryGetValue(key, out var t); return t; }
        void Show(string key, bool on) { var t = Find(key); if (t) Show(t.gameObject, on); }
        static void Show(GameObject go, bool on)
        {
            if (go && go.activeSelf != on) go.SetActive(on);
        }

        void Bind(string key, string id) { Bind(Find(key), id); }
        static void Bind(Transform t, string id)
        {
            if (!t) return;
            var interactable = t.GetComponent<Interactable>();
            if (!interactable) interactable = t.gameObject.AddComponent<Interactable>();
            interactable.linearTarget = id;
            // A direct trigger also makes points reachable if their artwork is inactive,
            // scaled visually, or temporarily swapped (the original sleeping dog, etc).
            var direct = t.GetComponent<Collider>();
            if (direct == null)
            {
                var sphere = t.gameObject.AddComponent<SphereCollider>();
                sphere.radius = 0.68f;
                sphere.center = new Vector3(0f, 0.47f, 0f);
                sphere.isTrigger = true;
            }
            else if (direct.isTrigger) direct.enabled = true;
        }

        void AddZone(string key, string target, string completed)
        {
            var t = Find(key);
            var col = t ? t.GetComponent<Collider>() : null;
            if (col == null) { Debug.LogError("[LinearWorld] Missing crossing volume " + key); return; }
            col.enabled = true;
            zones.Add(new Zone { target = target, completed = completed, volume = col });
        }

        static bool Done(string id) { return LinearCase.Done(id); }

        void Sync()
        {
            if (!initialized) return;
            bool commissioned = Done("commission"), epilogue = Done("comicDone");
            Show("淑芬1", !commissioned); Show("淑芬2", commissioned && !epilogue); Show("淑芬3", epilogue);
            Show("HenQuestBlock", !commissioned);
            if (!epilogue || (wasClosed && !Done("caseClosed"))) revealedChick = false;
            Show(newborn, revealedChick || Done("caseClosed"));
            bool departed = Done("dogTrail");
            Show("大黄", !departed); Show("大黄 2", departed && !runner);
            var dog = Find("大黄");
            if (dog && dog.TryGetComponent<DaHuangController>(out var poses))
            {
                Show(poses.sleepDog, !Done("dogSober"));
                Show(poses.soberDog, Done("dogSober"));
            }
            Show("pingmuti", !Done("ladderBorrow"));
            Show(ladder, Done("ladderSet"));
            Show("E05", !Done("waterTaken"));
            bool released = Done("frogYield");
            Show("悲伤蛙1", !released); Show("悲伤蛙2", released); Show("E12", !Done("fishTaken"));
            Show("黑猫", Done("catReveal") && (!Done("windowOpen") || epilogue));
            Show("E19", !Done("windowOpen")); Show("E20", Done("windowOpen"));
            Beacon("E35", Done("ladderSet") && !Done("crowCall1") && !Done("crowMeet"));
            Beacon("E36", Done("ladderSet") && Done("crowCall1") && !Done("crowCall2") && !Done("crowMeet"));
            Beacon("E37", Done("windowOpen") && !Done("catCall1") && !epilogue);
            Beacon("E38", Done("windowOpen") && Done("catCall1") && !Done("catCall2") && !epilogue);
            Beacon("E20", Done("windowOpen") && !epilogue);
            // The legacy rainbow shaft on the barn beam would otherwise announce the
            // roof evidence from the spawn. Its coloured glint belongs to chapter two.
            var beam = Find("E27");
            var rainbow = beam ? beam.Find("VerticalLight") : null;
            if (rainbow) Show(rainbow.gameObject, Done("roofLook") && !Done("stoneSketch"));
            if (Done("dogWitness") && !Done("roofLook")) EnsureRoofGlint();
            if (glint) Show(glint.gameObject,Done("dogWitness") && !Done("roofLook"));
            var closed = Done("caseClosed");
            if (closed != wasClosed)
            {
                foreach (var p in FindObjectsOfType<CheesePickup>(true)) p.ApplyVisibility();
                wasClosed = closed;
            }
        }

        void StopRun()
        {
            if (!runner) return;
            runner.gameObject.SetActive(false);
            Destroy(runner.gameObject);
            runner = null;
        }

        CaseDogRun MakeRun(Vector3 start)
        {
            var dog=Find("大黄");
            if (!dog || !dog.TryGetComponent<DaHuangController>(out var poses)) return null;
            return CaseDogRun.Create(poses.soberDog,start);
        }

        public static void OnActionCommitted(string id)
        {
            var world=live;
            if (!world || !world.initialized) return;
            var dog=world.Find("大黄");
            if (id=="frogWords" && dog)
            {
                var clip=Resources.Load<AudioClip>("CaseSnore");
                if (clip)
                {
                    if (!world.barnSnore)
                    {
                        var a = new GameObject("大黄 · 谷仓鼾声");
                        a.transform.SetParent(dog,false);
                        a.transform.localPosition=Vector3.up*.6f;
                        world.barnSnore=a.AddComponent<AudioSource>();
                        world.barnSnore.playOnAwake=false;
                        world.barnSnore.spatialBlend=.92f;
                        world.barnSnore.rolloffMode=AudioRolloffMode.Linear;
                        world.barnSnore.minDistance=3f; world.barnSnore.maxDistance=58f;
                        world.barnSnore.dopplerLevel=0f;
                    }
                    world.barnSnore.PlayOneShot(clip,.88f);
                }
            }
            if (id=="dogTrail" && dog)
            {
                var bridge=FindObjectOfType<CaseBridgeBoard>();
                world.StopRun();
                if (!bridge) return;
                world.runner=world.MakeRun(dog.position);
                if (world.runner) world.runner.Depart(bridge.transform.position+bridge.transform.forward*.8f);
            }
        }

        public static void OnBridgeArrival()
        {
            var w=live;
            if(!w || !w.initialized || !Done("dogTrail") || Done("bridgeStep")) return;
            var board=FindObjectOfType<CaseBridgeBoard>();
            var far=w.Find("大黄 2");
            if(!board || !far) return;
            if(!w.runner)w.runner=w.MakeRun(board.transform.position);
            if(!w.runner)return;
            w.Show("大黄 2",false);
            w.runner.Cross(board.transform,far.position,()=> { w.StopRun(); w.Sync(); });
        }

        void EnsureRoofGlint()
        {
            if (glint) return;
            var nest = Find("E10");
            if (!nest) return;
            var hint=new GameObject("屋脊白光");
            hint.transform.SetParent(nest,false); hint.transform.localPosition=Vector3.up*.5f;
            glintTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);
            var pixels=new Color32[32*32];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float dx=Mathf.Abs(x-15.5f)/15.5f,dy=Mathf.Abs(y-15.5f)/15.5f;
                float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx)-Mathf.Sqrt(dy));
                pixels[y*32+x]=new Color(1f,1f,.93f,Mathf.Min(1f,a*2f));
            }
            glintTexture.SetPixels32(pixels);glintTexture.Apply(false,true);
            glintSprite=Sprite.Create(glintTexture,new Rect(0,0,32,32),new Vector2(.5f,.5f),52f);
            glint=hint.AddComponent<SpriteRenderer>();glint.sprite=glintSprite;
        }

        public static void ResetAfterLoad()
        {
            if (!live) return;
            live.StopRun();
            if(live.barnSnore)live.barnSnore.Stop();
            live.hasLanding = false;
            live.roofWait = 0f;
            live.revealedChick = false;
            live.Sync();
        }

        void Beacon(string key, bool visible)
        {
            var parent = Find(key);
            var marker = parent ? parent.Find("targetVfx") : null;
            if (marker) Show(marker.gameObject, visible);
        }

#if UNITY_EDITOR
        internal static void DebugLookAtRoof()
        {
            if (!live) return;
            var roof = live.Find("E10");
            if (roof) live.LookAt(roof.position);
        }
#endif

        public static void BeforeInteract(string target)
        {
            if (live == null || target != "NPC_488" || !Done("comicDone")) return;
            live.revealedChick = true;
            Show(live.newborn, true);
            if (!Done("caseClosed") && live.newborn) live.LookAt(live.newborn.transform.position + Vector3.up * .3f);
        }

        public static void PlayComic(Action onFinished)
        {
            if (live == null || live.comic == null)
                throw new InvalidOperationException("Mechanics_Code is missing Notebook/Ending.");
            GameEvents.RaiseNotebookOpened();
            live.comic.gameObject.SetActive(true);
            live.comic.StartLinearEnding(() =>
            {
                GameEvents.RaiseNotebookClosed();
                onFinished?.Invoke();
            });
        }

        public static void ReturnFromWindow()
        {
            if (!live || !PlayerController.Instance) return;
            var door = live.Find("E13");
            var dog = live.Find("大黄 2");
            if (!door || !dog) return;
            // Stand outside the permanently locked front door, looking towards the farm.
            var outward = Vector3.ProjectOnPlane(dog.position - door.position, Vector3.up).normalized;
            var point = door.position + outward * 2.1f;
            if (Physics.Raycast(point + Vector3.up * 1.4f, Vector3.down, out var ground, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                point.y = ground.point.y + .05f;
            else point.y = dog.position.y + .1f;
            var coop = live.Find("淑芬3");
            var face = Vector3.ProjectOnPlane(coop ? coop.position - point : outward, Vector3.up);
            float yaw = Quaternion.LookRotation(face.sqrMagnitude > .001f ? face : Vector3.forward).eulerAngles.y;
            PlayerController.Instance.Teleport(point, yaw);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SetView(yaw, 8f);
        }

        void LookAt(Vector3 point)
        {
            var player = PlayerController.Instance;
            var cam = ThirdPersonCamera.Instance;
            if (!player || !cam) return;
            var pivot = player.CameraPivot ? player.CameraPivot.position : player.transform.position + Vector3.up;
            var d = point - pivot;
            if (d.sqrMagnitude < .01f) return;
            cam.SetView(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg,
                -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        void LateUpdate()
        {
            if (glint && glint.gameObject.activeInHierarchy && Camera.main)
            {
                glint.transform.rotation=Camera.main.transform.rotation;
                float pulse=.3f+.7f*Mathf.Pow(.5f+.5f*Mathf.Sin(Time.time*4.3f),3f);
                glint.transform.localScale=Vector3.one*(.45f+.65f*pulse);
                glint.color=new Color(1f,1f,.95f,pulse);
            }
            var player = PlayerController.Instance;
            // This drop is intentional, even when the player leaves before meeting the crow.
            if (CrowTowerLeap.IsPlaying) hasLanding = false;
            if (!initialized || !player || LinearCase.Busy || GameEvents.InputLocked) return;
            if (!playerBody) playerBody = player.GetComponent<CharacterController>();
            var body = playerBody ? playerBody.bounds : new Bounds(player.transform.position + Vector3.up * .7f, Vector3.one);
            foreach (var z in zones)
            {
                if (!z.volume || !z.volume.enabled || !z.volume.gameObject.activeInHierarchy ||
                    !z.volume.bounds.Intersects(body) || Done(z.completed)) continue;
                if (z.target == "E20" && z.volume is BoxCollider opening)
                {
                    // The old rotated box was a click target: its world AABB projects
                    // onto the adjacent ledge. Require the player inside the jamb itself.
                    var local = opening.transform.InverseTransformPoint(body.center) - opening.center;
                    var half = opening.size * .5f;
                    if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y ||
                        Mathf.Abs(local.z) > half.z * .66f) continue;
                }
                if (z.target == "NPC_014" && !Done("ladderSet")) continue; // An early greeting is not a confrontation.
                if (LinearCase.Prompt(z.target) == null) continue;
                LinearCase.Interact(z.target);
                return;
            }

            if (Done("dogWitness") && !Done("roofLook"))
            {
                var roof = Find("E10"); var dog = Find("大黄"); var cam = Camera.main;
                if (roof && dog && cam && Vector3.Distance(player.transform.position, dog.position) <= 12f)
                {
                    var view = cam.WorldToViewportPoint(roof.position);
                    bool looking = view.z > 0f && Mathf.Abs(view.x - .5f) < .3f && Mathf.Abs(view.y - .5f) < .32f;
                    roofWait += Time.deltaTime;
                    if (looking || roofWait >= 3f)
                    {
                        if (!looking) LookAt(roof.position);
                        if (LinearCase.Prompt("roof") != null) LinearCase.Interact("roof");
                        return;
                    }
                }
                else roofWait = 0f;
            }
            else roofWait = 0f;

            RecoverMissedJump(player);
        }

        void RecoverMissedJump(PlayerController player)
        {
            bool barn = Done("ladderSet") && !Done("crowMeet");
            bool house = Done("windowOpen") && !Done("comicDone");
            var start = Find(barn ? "E06" : "E13"); var end = Find(barn ? "E10" : "E20");
            if ((!barn && !house) || !playerBody || !start || !end) { hasLanding = false; return; }
            var p = player.transform.position;
            var mid = (start.position + end.position) * .5f;
            if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(mid.x, mid.z)) > 17f)
            { hasLanding = false; return; }
            if (hasLanding && p.y < safeLanding.y - 2.6f)
            {
                player.Teleport(safeLanding + Vector3.up * .08f, player.transform.eulerAngles.y);
                hasLanding = false;
                return;
            }
            if (playerBody.isGrounded && p.y > start.position.y + .65f)
            {
                // Keep a margin from ledges before promoting a foot position to a checkpoint.
                if (Physics.Raycast(p + player.transform.forward * .35f + Vector3.up * .28f,
                    Vector3.down, .58f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                { safeLanding = p; hasLanding = true; }
            }
        }
    }
}
