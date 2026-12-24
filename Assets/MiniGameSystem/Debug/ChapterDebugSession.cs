#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using EggRescue.Recaps;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EggRescue.MiniGame.EditorTools
{
    // Only a play-session snapshot is needed for returning. The debug save persists across plays.
    public static class ChapterDebugSession
    {
        public static readonly string[] Names = {
            "鸡舍里有水怪", "乌鸦的宝贝", "白粉坑里的蹄印", "红顶屋的房客", "回鸡舍看看"
        };
        static readonly string[] Route = (
            "commission chicksMeet chickEaves chickDown chicksMonster frogMeet frogWords dogWakeLook dogWitness roofLook " +
            "wallInspect dogCall chickRemedy waterTaken dogSober ladderBorrow ladderSet crowMeet stoneSketch chicksConfess " +
            "windowTracks eggBoard daisyGuess greyFeather cuihuaFeather pigeonTalk pitHoof sheepStep mudFeather daisyAdmits bootsHeard " +
            "dogTrail bridgeStep dogDoor doorTried catBowl catMarks catReveal catTasks " +
            "greenSeen frogStart frogRound1 frogRound2 frogRound3 fishTaken fishGiven bootsFound bootsTold bucketFound bucketTold " +
            "caseTold windowOpen comicDone caseClosed").Split(' ');
        static readonly string[] Ends = { "roofLook", "chicksConfess", "bridgeStep", "comicDone", "caseClosed" };
        static string originalPath, folder;
        static string Slot(string name) { return Path.Combine(folder, name + ".json"); }
        public static bool Active { get { return folder != null && SaveService.TestPath == Slot("chapter"); } }
        public static string DebugPath { get { return Active ? Slot("chapter") : Path.Combine(Path.GetDirectoryName(SaveService.Path), "ChapterDebug", "chapter.json"); } }
        public static bool CanLoad { get { return File.Exists(DebugPath); } }
        public static bool InFarm { get { return LinearCase.Active && SceneManager.GetActiveScene().name == GameSession.GameSceneName; } }
        public static int CurrentChapter
        {
            get
            {
                for (int i=0; i<Ends.Length; i++) if (!LinearCase.Done(Ends[i])) return i;
                return Ends.Length;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (Active) SaveService.TestPath = originalPath;
            originalPath = folder = null;
        }

        static void SceneChanged(Scene oldScene, Scene next)
        {
            if (next.name == GameSession.MenuSceneName) Reset();
        }

        static void CheckReady()
        {
            if (!InFarm || LinearCase.Busy || RecapScenes.IsPlaying || !PlayerController.Instance)
                throw new InvalidOperationException("请回到农场自由操作状态。");
        }

        static void Restore(string file)
        {
            SaveService.TestPath = file;
            if (!SaveService.Load()) throw new IOException("无法读取进度 " + file);
            GameBootstrap.RefreshLoadedState();
        }

        // Protect both unsaved world state and the original save. If a jump fails, the
        // rollback slot captures the immediately previous state, even on repeated jumps.
        static void Change(Action change, bool returning = false)
        {
            CheckReady();
            bool entering = !Active;
            if (entering)
            {
                originalPath = SaveService.TestPath;
                folder = Path.Combine(Path.GetDirectoryName(SaveService.Path), "ChapterDebug");
                Directory.CreateDirectory(folder);
            }
            var previous = SaveService.TestPath;
            string backup = Slot(entering ? "return" : "rollback");
            bool captured = false;
            try
            {
                SaveService.TestPath = backup;
                if (!SaveService.Save()) throw new IOException("无法保留切章前的进度。");
                captured = true;
                SaveService.TestPath = Slot("chapter");
                change();
                SaveService.TestPath = Slot("chapter");
                if (returning) Reset();
                else if (entering) SceneManager.activeSceneChanged += SceneChanged;
            }
            catch
            {
                try { if (captured) Restore(backup); }
                finally
                {
                    SaveService.TestPath = previous;
                    if (entering) Reset();
                }
                throw;
            }
        }

        public static void LoadDebug()
        {
            if (!CanLoad) throw new FileNotFoundException("还没有调试档。");
            Change(() => Restore(Slot("chapter")));
        }

        public static void Return()
        {
            if (Active) Change(() => Restore(Slot("return")), true);
        }

        public static void Preview(int chapter)
        {
            CheckReady();
            if (chapter < 0 || chapter >= Ends.Length) throw new ArgumentOutOfRangeException(nameof(chapter));
            LinearCase.DebugPreview((RecapChapter)(chapter+1));
        }

        public static void Jump(int chapter, bool finale)
        {
            CaseAction next = Prepare(chapter, finale);
            if (finale) LinearCase.DebugStartFinale(next);
        }

        public static CaseAction Prepare(int chapter, bool finale)
        {
            CheckReady();
            if (chapter < 0 || chapter >= Ends.Length) throw new ArgumentOutOfRangeException(nameof(chapter));
            int stop = finale ? Array.IndexOf(Route, Ends[chapter]) :
                chapter == 0 ? 0 : Array.IndexOf(Route, Ends[chapter-1]) + 1;
            var actions = new Dictionary<string,CaseAction>();
            foreach (var a in LinearCase.CurrentActions) actions.Add(a.id, a);
            var next = actions[Route[stop]];
            Change(() =>
            {
                GameState.LoadDefaults();
                GameEvents.RaiseCheeseCountChanged();
                NpcRegistry.ResetBranchesToStart();
                CheeseRegistry.ClearPicked();
                InteractionPointVfx.ClearDiscovered();
                MiniGameSave.ResetAll();
                SaveService.ClearPose();
                for (int i=0; i<stop; i++)
                {
                    CaseAction a = actions[Route[i]];
                    if (a.price != 0 || !a.Available(LinearCase.Done))
                        throw new InvalidOperationException("零消费路线需要更新，受阻动作 " + a.id);
                    if (!string.IsNullOrEmpty(a.puzzle))
                    {
                        var def = MiniGameRegistry.Get(a.puzzle);
                        if (def == null) throw new InvalidOperationException("未注册调查 " + a.puzzle);
                        MiniGameHostRunner.RecordSubmission(def);
                        if (!string.IsNullOrEmpty(def.ContinuationId))
                        {
                            var continuation = MiniGameRegistry.Get(def.ContinuationId);
                            if (continuation == null) throw new InvalidOperationException("未注册续局 " + def.ContinuationId);
                            MiniGameHostRunner.RecordSubmission(continuation);
                        }
                    }
                    LinearCase.RecordFacts(a);
                }
                if (!next.Available(LinearCase.Done) || CurrentChapter != chapter)
                    throw new InvalidOperationException("章节前置条件不满足 " + next.id);
                LinearCase.Restored();
                GameBootstrap.RefreshLoadedState();
                MoveToCheckpoint(next, finale);
                if (!SaveService.Save()) throw new IOException("调试档保存失败。");
            });
            return next;
        }

        static void MoveToCheckpoint(CaseAction next, bool finale)
        {
            // Reuse the normal landing after the window for the epilogue entrance and comic.
            if (next.id == "comicDone" || (next.id == "caseClosed" && !finale))
            {
                LinearWorld.ReturnFromWindow();
                return;
            }
            if (next.id == "commission" && GameBootstrap.Instance && GameBootstrap.Instance.playerSpawn)
            {
                Transform spawn = GameBootstrap.Instance.playerSpawn;
                Place(spawn.position, spawn.eulerAngles.y);
                return;
            }
            Transform anchor = null;
            if (next.id == "bridgeStep")
            {
                var board = UnityEngine.Object.FindObjectOfType<CaseBridgeBoard>();
                if (board) anchor = board.transform;
            }
            else
            {
                string target = next.id == "roofLook" ? "NPC_005" : next.target;
                foreach (var point in UnityEngine.Object.FindObjectsOfType<Interactable>())
                    if (point.linearTarget == target && point.isActiveAndEnabled) { anchor = point.transform; break; }
            }
            if (!anchor) throw new InvalidOperationException("没有找到章节落点 " + next.target);
            Vector3 toward = Vector3.ProjectOnPlane(anchor.forward,Vector3.up).normalized;
            if (toward.sqrMagnitude < .01f) toward = Vector3.forward;
            if (next.id == "bridgeStep") toward = -toward;
            Physics.SyncTransforms();
            var body = PlayerController.Instance.GetComponent<CharacterController>();
            const int mask = ~(1<<2); // Player uses Ignore Raycast, as in LinearWorld.ReturnFromWindow.
            for (int j=0; j<36; j++)
            {
                Vector3 dir = Quaternion.Euler(0, j*30f, 0) * toward;
                var spot = anchor.position + dir*(2.2f + (j/12)*1.2f);
                if (!Physics.Raycast(spot + Vector3.up*1.5f, Vector3.down, out var hit, 6f, mask, QueryTriggerInteraction.Ignore)
                    || hit.normal.y < .72f) continue;
                spot.y = hit.point.y + .08f;
                if (body)
                {
                    float radius = body.radius * .93f;
                    var bottom = spot + Vector3.up*(radius+.05f);
                    var top = spot + Vector3.up*Mathf.Max(radius+.05f,body.height-radius);
                    if (Physics.CheckCapsule(bottom,top,radius,mask,QueryTriggerInteraction.Ignore)) continue;
                }
                Place(spot, Quaternion.LookRotation(-dir).eulerAngles.y);
                return;
            }
            throw new InvalidOperationException("目标附近找不到安全落点 " + next.id);
        }

        static void Place(Vector3 position,float yaw)
        {
            PlayerController.Instance.Teleport(position,yaw);
            if (ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.SetView(yaw,8f);
        }
    }
}
#endif
