#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EggRescue.EditorTools
{
    // Batch-only integration test. Test story facts are injected to isolate the physical
    // scene adapter; the actual comic crossing, ten clicks, save and teleport run normally.
    [InitializeOnLoad]
    public static class LinearWorldProbe
    {
        const string Run = "EggRescue.LinearWorldProbe";
        static int step, pages;
        static double started;
        static EndingController ending;
        static Vector3 original;
        static CheesePickup cheese;
        static float lastPage;
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static LinearWorldProbe() { EditorApplication.update += Tick; }
        public static void RunBatch()
        {
            string isolated = Environment.GetEnvironmentVariable("WINDMILL_TEST_SAVE_PATH");
            if (!Application.isBatchMode || string.IsNullOrEmpty(isolated) || !Path.IsPathRooted(isolated))
                throw new InvalidOperationException("Use batch mode and an absolute WINDMILL_TEST_SAVE_PATH for disposable test saves.");
            Directory.CreateDirectory(Path.GetDirectoryName(isolated));
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Mechanics_Code.unity");
            SessionState.SetBool(Run, true);
            EditorApplication.EnterPlaymode();
        }
        static void Check(bool ok, string text)
        {
            if (!ok) throw new InvalidOperationException(text);
            Debug.Log("[LinearWorldProbe] PASS " + text);
        }
        static void CheckScene()
        {
            Check(SaveService.Path == Environment.GetEnvironmentVariable("WINDMILL_TEST_SAVE_PATH"), "isolated save path");
            Check(!LinearCase.Done("commission"), "new session");
            original = PlayerController.Instance.transform.position;
            Check(At("淑芬1").activeInHierarchy && !At("淑芬2").activeInHierarchy, "commission giver only at gate");
            Check(!At("黑猫").activeInHierarchy && !At("大黄 2").activeInHierarchy, "unrevealed actors hidden");
            var slots = Object.FindObjectsOfType<Interactable>(true);
            foreach (var target in new[]{"NPC_488","NPC_009","NPC_005","NPC_012","NPC_015","NPC_013","NPC_010","E01","E06","E10","E30_black",
                "window_tracks","egg_board","daisy","gray_feather","cuihua","pigeon","powder_pit","mianmian"})
                Check(slots.Any(s=>s.linearTarget==target && s.GetComponentsInChildren<Collider>(true).Length>0),"scene binding "+target);
            var book = global::LinearNotebookChecks.Book();
            Check(!book.boolPanel.activeInHierarchy && book.open.isActiveAndEnabled, "original notebook ready and closed during exploration");
            foreach (var spot in slots.Where(s=>s.linearTarget=="E01" || s.linearTarget=="E10" || s.linearTarget=="powder_pit"))
            {
                Check(!spot.InteractionEnabled && !spot.PromptVisible, "early press hidden "+spot.linearTarget);
                spot.Interact();
            }
            Check(!GameEvents.InputLocked && !LinearCase.Busy && !LinearCase.Done("chickCharcoal"), "early interaction did not open a puzzle or grant evidence");
            var window=At("E20 · 打开二层窗");
            Move(window.transform.position);
            WorldTick();
            Check(!LinearCase.Busy && !LinearCase.Done("comicDone"), "early window crossing ignored");
            Move(original);
            Give("commission","chicksMeet");
            Check(!At("淑芬1").activeInHierarchy && At("淑芬2").activeInHierarchy && !At("HenQuestBlock").activeInHierarchy, "gate opens and mother returns to coop");
            var charcoal=slots.First(s=>s.linearTarget=="E01");
            Move(charcoal.transform.position - Vector3.forward*1.05f);
            var input=PlayerController.Instance.GetComponent<PlayerInteraction>();
            var selected=(Interactable)typeof(PlayerInteraction).GetMethod("ProximityInteractable",Private).Invoke(input,new object[]{null});
            Check(selected==charcoal && charcoal.InteractionEnabled, "proximity search selects the newly opened charcoal point");
            Move(original);
            Give("dogSober","ladderBorrow","ladderSet");
            CheckTakeoff();
            step=1;
        }

        static void CheckTakeoff()
        {
            var player=PlayerController.Instance;
            var body=player.GetComponent<CharacterController>();
            var edge=Object.FindObjectOfType<CrowTowerLeap>().transform.position;
            var jump=typeof(CrowTowerLeap).GetMethod("TryJump",BindingFlags.Static|BindingFlags.NonPublic);
            bool TryJump() => (bool)jump.Invoke(null,new object[]{player});
            Check(!TryJump(),"ordinary jump outside tower");
            Move(edge+new Vector3(1.48f,.45f,0f));
            for(int i=0;i<15;i++)body.Move(new Vector3(-.15f,-.065f,0f));
            WorldTick();
            Check(body.isGrounded && Mathf.Abs(player.transform.position.x-edge.x)<.25f,"walk through skylight and stop at edge");
            Check(TryJump() && GameEvents.InputLocked && !body.enabled && !ThirdPersonCamera.Instance.enabled,
                "crow tower jump takes control");
        }

        static void CheckLanding()
        {
            WorldTick();
            var player=PlayerController.Instance;
            var hay=Object.FindObjectOfType<CrowTowerLeap>().transform.Find("Haystack");
            var body=player.GetComponent<CharacterController>();
            Check(body.enabled && ThirdPersonCamera.Instance.enabled && !GameEvents.InputLocked,"return movement and camera after jump");
            body.Move(Vector3.down*.12f);
            var foot=player.transform.position;
            foot.y=body.bounds.min.y;
            Check(body.isGrounded && Vector3.Distance(foot,hay.position)<.15f && !LinearCase.Done("crowMeet"),
                "land on straw without fall recovery or advancing the crow encounter");
        }

        static void CheckRestOfScene()
        {
            Move(original);
            var window=At("E20 · 打开二层窗");
            var dog=At("大黄").GetComponent<DaHuangController>();
            Check(dog.soberDog.activeInHierarchy && !dog.sleepDog.activeInHierarchy && !At("pingmuti").activeInHierarchy && At("limuati gai").activeInHierarchy,"sober dog, borrowed and placed ladders");
            CheckDogPerformance();
            Give("dogTrail","catReveal");
            Check(!At("大黄").activeInHierarchy && At("大黄 2").activeInHierarchy && At("黑猫").activeInHierarchy,"red-roof meeting");
            Give("frogYield");
            Check(!At("悲伤蛙1").activeInHierarchy && At("悲伤蛙2").activeInHierarchy && At("E12 · 悲伤蛙身下绿垫").activeInHierarchy,"frog moves before item is taken");
            Give("fishTaken");
            Check(!At("E12 · 悲伤蛙身下绿垫").activeInHierarchy,"physical item removed on pickup");
            cheese=Object.FindObjectsOfType<CheesePickup>().First(c=>c.pickupId.StartsWith("C01_") && !CheeseRegistry.IsPicked(c.pickupId));
            var n=GameState.GetInt("CheeseCount");
            cheese.TryPickup();cheese.TryPickup();
            Check(GameState.GetInt("CheeseCount")==n+cheese.amount && CheeseRegistry.IsPicked(cheese.pickupId),"cheese claimed exactly once");
            ending=Object.FindObjectOfType<EndingController>(true);
            Check(ending && ending.panels.Length==10 && ending.panels.All(p=>p&&p.GetComponent<Image>()&&p.GetComponent<Image>().sprite),"ten original comic images bound");
            Give("windowOpen");
            Check(!At("E19 · 关闭二层窗").activeInHierarchy && window.activeInHierarchy && !At("黑猫").activeInHierarchy,"window and cat swap only after last condition");
            Move(window.transform.position + window.transform.forward * 1.32f);
            WorldTick();
            Check(!LinearCase.Busy && !LinearCase.Done("comicDone"), "standing beside open window does not start comic");
            Move(window.transform.position);
            WorldTick();
            Check(LinearCase.Busy && GameEvents.NotebookOpen && ending.gameObject.activeInHierarchy && !LinearCase.Done("comicDone"), "actual crossing opens and locks the comic before commit");
            ending.fadeDuration=.04f;
            step=2;
        }

        static void CheckDogPerformance()
        {
            var barn=At("大黄"); var destination=At("大黄 2");
            var world=Object.FindObjectOfType<LinearWorld>();
            var a=barn.transform.position;var b=destination.transform.position;
            GameState.SaveBranchFlag("caseB/frogWords");
            LinearWorld.OnActionCommitted("frogWords");
            var sound=barn.transform.Find("大黄 · 谷仓鼾声");
            var clip=Resources.Load<AudioClip>("CaseSnore");
            Check(sound && clip && clip.length>2f && sound.GetComponent<AudioSource>().spatialBlend>.8f,"directional snore at barn");
            Give("dogWitness");
            Check(At("屋脊白光").activeInHierarchy,"roof glint cues gaze only after dog's account");
            Give("roofLook");
            Check(!At("屋脊白光").activeInHierarchy,"glint cleared after roof sighting");
            GameState.SaveBranchFlag("caseB/dogTrail");
            LinearWorld.OnActionCommitted("dogTrail");
            typeof(LinearWorld).GetMethod("Sync",Private).Invoke(world,null);
            var runner=At("大黄 · 循迹途中");
            Check(runner.activeInHierarchy && !barn.activeInHierarchy && !destination.activeInHierarchy,"only travelling dog visible at departure");
            var motor=runner.GetComponent("CaseDogRun");
            var tick=motor.GetType().GetMethod("Step",Private);
            var mesh=runner.GetComponentsInChildren<MeshFilter>().First(x=>x.name=="dogbody").sharedMesh;
            Check(mesh.isReadable && mesh.name.EndsWith("(trot)"),"moving dog has isolated animated mesh");
            var rest=mesh.vertices;
            for(int i=0;i<35;i++)tick.Invoke(motor,new object[]{.03f});
            var gait=mesh.vertices;
            Check(rest.Where((v,i)=>(gait[i]-v).sqrMagnitude>1e-12f).Any() &&
                Vector3.Distance(runner.transform.position,a)>2f,"dog trots forward and deforms paw geometry");
            for(int i=0;i<285;i++)tick.Invoke(motor,new object[]{.03f});
            var board=Object.FindObjectOfType<CaseBridgeBoard>();
            Check(Vector3.Distance(board.transform.position,runner.transform.position)<2f,"dog reaches near bridge via ground path");
            LinearCase.Restored();
            Check(!runner.activeSelf && destination.activeInHierarchy,"restore places dog instantly without replay");
            LinearWorld.OnBridgeArrival();
            runner=Object.FindObjectsOfType<Transform>().First(t=>t.name=="大黄 · 循迹途中").gameObject;
            motor=runner.GetComponent("CaseDogRun");
            var start=runner.transform.position;
            for(int i=0;i<35;i++)tick.Invoke(motor,new object[]{.03f});
            Check(Vector3.Dot(runner.transform.position-start,board.transform.forward)>2f,"camera sees dog running across bridge");
            for(int i=0;i<285 && runner.activeSelf;i++)tick.Invoke(motor,new object[]{.03f});
            Check(!runner.activeSelf && destination.activeInHierarchy && barn.transform.position==a && destination.transform.position==b,
                "arrival restores red-roof dog without moving either authored anchor");
        }

        static GameObject At(string name)
        {
            var t=Object.FindObjectsOfType<Transform>(true).FirstOrDefault(x=>x.name==name && x.gameObject.scene.IsValid());
            if(!t)throw new InvalidOperationException("Missing world object "+name);
            return t.gameObject;
        }
        static void Give(params string[] keys)
        {
            foreach(string k in keys) GameState.SaveBranchFlag("caseB/"+k);
            LinearCase.Restored();
            Physics.SyncTransforms();
        }
        static void Move(Vector3 position)
        {
            PlayerController.Instance.Teleport(position,0);
            Physics.SyncTransforms();
        }
        static void WorldTick()
        {
            typeof(LinearWorld).GetMethod("LateUpdate",Private).Invoke(Object.FindObjectOfType<LinearWorld>(),null);
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Run,false) || !EditorApplication.isPlaying || EditorApplication.isPaused) return;
            if (started==0) started=EditorApplication.timeSinceStartup;
            try
            {
                if(EditorApplication.timeSinceStartup-started>120) throw new TimeoutException("World probe step "+step+" pages "+pages);
                if(!LinearCase.Active || !PlayerController.Instance || Time.frameCount<4) return;
                if(step==0) { CheckScene(); return; }
                if(step==1)
                {
                    if(CrowTowerLeap.IsPlaying) return;
                    CheckLanding();
                    CheckRestOfScene();
                    return;
                }
                string phase=(string)typeof(EndingController).GetField("_phase",Private).GetValue(ending);
                if(phase=="waitClick" && Time.realtimeSinceStartup>lastPage+.08f)
                {
                    pages++;
                    Check(pages<=10 && ending.panels[pages-1].activeInHierarchy && !LinearCase.Done("comicDone"),"comic page "+pages+" before conclusion");
                    ending.clickArea.onClick.Invoke();
                    lastPage=Time.realtimeSinceStartup;
                }
                if(!LinearCase.Done("comicDone"))return;
                Check(pages==10 && !GameEvents.NotebookOpen && !GameState.GetBool("NGPlus"),"ten frames closed, no old NG+");
                var distance=Vector3.Distance(PlayerController.Instance.transform.position,At("E13 · 紧闭大门").transform.position);
                Check(distance<4f && !LinearCase.Done("caseClosed"),"returns to red house with commission still open");
                Check(File.Exists(SaveService.Path),"comic checkpoint saved");
                var n=GameState.GetInt("CheeseCount");
                Give("caseClosed");
                // Closing text may still own input; visibility and claims verify refresh separately.
                Check(cheese.GetComponentInChildren<Collider>(true).enabled && GameState.GetInt("CheeseCount")==n,"reunion refreshes cheese without crediting it");
                Finish(0,"all world checks passed");
            }
            catch(Exception err) { Finish(1,err.ToString()); }
        }
        static void Finish(int code,string result)
        {
            SessionState.EraseBool(Run); if(code==0)Debug.Log("[LinearWorldProbe] "+result);else Debug.LogError("[LinearWorldProbe] "+result);
            EditorApplication.Exit(code);
        }
    }
}
#endif
