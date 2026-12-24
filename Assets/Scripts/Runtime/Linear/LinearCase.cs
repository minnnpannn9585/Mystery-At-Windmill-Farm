using System;
using System.Collections;
using System.Collections.Generic;
using EggRescue.Recaps;
using UnityEngine;
using EggRescue.MiniGame;

namespace EggRescue
{
    // The fact log is part of the normal save file. Gameplay writes story or purchase facts through Commit.
    public sealed class LinearCase : MonoBehaviour
    {
        static LinearCase current;
        public static bool Active { get { return current != null; } }
        public static bool Busy { get { return Active && (current.pending || current.view.Modal || MiniGameHost.IsOpen || GameEvents.InputLocked); } }
        public static event Action WorldChanged;
        const string Prefix = "caseB/";
        internal CaseAction[] actions;
        readonly Dictionary<string,List<CaseAction>> open = new Dictionary<string,List<CaseAction>>();
        void IndexActions() {
            foreach(var list in open.Values) list.Clear();
            // 补查窗口关闭后同步移除旧档和未完成的局内进度。
            foreach(var a in actions)
                if (!string.IsNullOrEmpty(a.puzzle) && CaseAction.Count(a.until, Done) > 0)
                    MiniGameSave.Clear(a.puzzle);
            foreach(var a in actions) if(a.Available(Done)) {
                if(!open.TryGetValue(a.target,out var list)) open.Add(a.target,list=new List<CaseAction>());
                list.Add(a);
            }
        }
        internal CaseView view;
        bool pending, fishTrack;
        int blockedFrame;
        Action dialogueEnded;

        void Awake()
        {
            current = this;
            actions = JsonUtility.FromJson<CaseScript>(Resources.Load<TextAsset>("GameData/linear_case").text).actions;
            IndexActions();
            view = new CaseView(this);
            fishTrack = GameState.GetBool("LinearFishTrack");
            GameEvents.DialogueEnded += FinishSpeech;
        }
        void Start() { Changed(); }
        void OnDestroy()
        {
            CaseSceneShot.End();
            GameEvents.DialogueEnded -= FinishSpeech;
            if (current == this) current = null;
        }
        public static bool Done(string key) { return GameState.CheckBranchFlag(Prefix+key); }
        internal static void Mark(string key) { GameState.SaveBranchFlag(Prefix+key); }
        static void Changed(bool restored=false) { if(Active)current.IndexActions(); if (WorldChanged != null) WorldChanged(); if (Active) { current.view.RefreshHud(); NativeBook()?.RefreshLinearJournal(restored); } }
        public static void Restored()
        {
            if (!Active) return;
            current.fishTrack = GameState.GetBool("LinearFishTrack");
            LinearWorld.ResetAfterLoad();
            Changed(true);
        }
        internal bool Dual { get { return Done("catTasks") && !Done("caseTold") && !Done("fishGiven"); } }
        internal bool TrackingFish { get { return fishTrack; } }
        internal void SwitchTrack() { fishTrack = !fishTrack; GameState.SetBool("LinearFishTrack",fishTrack); SaveService.Save(); view.RefreshHud(); }
        internal string Objective()
        {
            if (Done("caseClosed")) return "";
            string prefer = Done("caseTold") || (fishTrack && !Done("fishGiven")) ? "fish" : "case";
            for (int pass=0; pass<2; pass++)
                foreach (var a in actions)
                    if (!a.optional && !string.IsNullOrEmpty(a.objective) && !ExtraClue(a) && (pass!=0 || string.IsNullOrEmpty(a.track) || a.track==prefer) && a.Available(Done))
                        return a.objective.Replace("{chicks}",Count("chickCharcoal","chickDown","chickEaves")).Replace("{residents}",Count("catDoor","catBowl","catFur","catMarks"));
            return "";
        }
        static bool ExtraClue(CaseAction a)
        {
            if (a.objective.Contains("{chicks}")) return Count("chickCharcoal","chickDown","chickEaves") == "2";
            if (a.objective.Contains("{residents}")) return Count("catDoor","catBowl","catFur","catMarks") == "2";
            return false;
        }
        static string Count(params string[] ids) { return Mathf.Min(2,CaseAction.Count(ids,Done)).ToString(); }
        void Update()
        {
            view.Tick();
            if (Time.frameCount <= blockedFrame || Busy) return;
            if(open.TryGetValue("AUTO",out var auto) && auto.Count>0)Begin(auto[0]);
        }

        public static bool HasAction(string target)
        {
            if(!Active || string.IsNullOrEmpty(target))return false;
            return current.open.TryGetValue(target,out var list) && list.Count>0;
        }
        public static string Prompt(string target)
        {
            if (!Active || string.IsNullOrEmpty(target)) return null;
            if(current.open.TryGetValue(target,out var list) && list.Count>0)
                return list[0].price>0 ? "向鼠兄弟打听" : list[0].label;
            return Idle(target) != null ? "聊几句" : null;
        }
        static string Idle(string target)
        {
            switch(target)
            {
                case "NPC_488": return "淑芬　你来了。";
                case "NPC_009": return "瓜子　墨镜给我戴一下。";
                case "NPC_005": return !Done("dogSober") ? "大黄　呼噜……" : Done("stoneSketch") && !Done("chicksConfess") ? "大黄　鸡舍门口那几只小的，你问过没？" : Done("chicksConfess") && !Done("bootsHeard") && !Done("dogTrail") ? "大黄　缓口气，鼻子里还有苹果渣那味儿。" : "大黄　我在呢。";
                case "NPC_012": return "悲伤蛙　……水面刚平。";
                case "NPC_013": return "闪电蜗牛　慢……慢……来……";
                case "NPC_014": return "乌鸦　嘎。";
                case "NPC_010": return Done("catReveal") ? "黑猫　喵。" : null;
                case "NPC_015": return "鼠哥　今儿这会儿没什么新鲜的。回头路过，来喊一声。";
                case "cuihua": return "李翠花　这花戴歪了吗？";
                case "daisy": return (Done("daisyGuess") ? "黛西" : "张阿菊") + "　借过一点，你挡着我的镜子了。";
                case "mianmian": return "绵棉　一、二、三……别打乱我的拍子。";
                default: return null;
            }
        }
        BookController notebook;
        static BookController NativeBook() {
            if(!Active) return null;
            return current.notebook ? current.notebook : (current.notebook=FindObjectOfType<BookController>());
        }
        public static CaseAction[] CurrentActions { get { return Active ? current.actions : Array.Empty<CaseAction>(); } }
        public static bool DualTracking { get { return Active && current.Dual; } }
        public static bool IsFishTracked { get { return Active && current.TrackingFish; } }
        public static string CurrentGoal { get { return Active ? current.Objective() : ""; } }
        public static void ToggleTracking() { if(DualTracking) { current.SwitchTrack(); NativeBook()?.RefreshLinearJournal(); } }
        public static void ShowNotebook() { if (Active && !Busy) NativeBook()?.OpenLinearJournal(); }

        public static void Interact(string target)
        {
            if (!Active || Busy || Time.frameCount <= current.blockedFrame) return;
            current.open.TryGetValue(target,out var choices);
            if(choices==null || choices.Count==0)
            {
                var line=Idle(target);
                if(line!=null) current.Say(new[]{line},()=>current.Release());
            }
            else if(target=="NPC_015" && choices.Exists(a=>a.id=="mouseFishTease")) current.Begin(choices.Find(a=>a.id=="mouseFishTease"));
            else if(choices.Count==1 && choices[0].price==0) current.Begin(choices[0]);
            else current.view.Pick(choices);
        }
        internal void Begin(CaseAction a)
        {
            if (!a.Available(Done)) { Release(); return; }
            pending=true;
            CaseSceneShot.Begin(a.target);
            if(a.target=="bridge")LinearWorld.OnBridgeArrival();
            if(a.price>0)
            {
                // Explicit confirmation precedes this call. Keep payment and notebook receipt in one save.
                if(GameState.GetInt("CheeseCount")<a.price) { Release(); return; }
                GameState.SetInt("CheeseCount",GameState.GetInt("CheeseCount")-a.price);
                Commit(a);
            }
            if (MiniGameSave.Has(a.puzzle) || (a.puzzle=="Q12" && MiniGameHost.ReadyForContinuation("Q12")))
            {
                Puzzle(a);
                return;
            }
            if(a.id=="comicDone") { LinearWorld.PlayComic(()=>{ Commit(a); Say(a.after,()=>EndAction(a.id)); }); return; }
            Say(a.lines,()=>{
                if (a.answers!=null && a.answers.Length>0) { Ask(a); return; }
                if (!string.IsNullOrEmpty(a.puzzle)) { Puzzle(a); return; }
                Finish(a);
            });
        }
        void Ask(CaseAction a)
        {
            view.Question(a,index=>{
                if(index==a.correct) { Finish(a); return; }
                var reason=a.wrong!=null && index<a.wrong.Length?a.wrong[index]:null;
                Say(new[]{reason??"悲伤蛙　……你再想想。"},()=>view.Retry(()=>Ask(a),()=>{
                    foreach(var candidate in actions)
                        if(candidate.id=="frogShortcut" && candidate.Available(Done)) {Begin(candidate);return;}
                    Release();
                }));
            });
        }
        public static string ReplayText(string puzzle)
        {
            if(!Active || string.IsNullOrEmpty(puzzle)) return null;
            foreach(var a in current.actions) if(a.puzzle==puzzle && a.lines!=null) {
                var lines=new List<string>();
                foreach(var src in a.lines)
                {
                    var line=CaseAction.ReadLine(src,Done);
                    if(string.IsNullOrEmpty(line)) continue;
                    SplitSpeech(line,out var speaker,out var body);
                    lines.Add(GameLocale.Speech(speaker,body,"　"));
                }
                return string.Join("\n\n",lines.ToArray());
            }
            return null;
        }
        void Puzzle(CaseAction a)
        {
            var final=a.puzzle=="Q12" ? "Q12B" : a.puzzle;
            if(MiniGameHost.IsSubmitted(final)) { Finish(a); return; }
            var open=a.puzzle=="Q12" && MiniGameHost.ReadyForContinuation("Q12") ? "Q12B" : a.puzzle;
            if(!MiniGameHost.OpenWithCommit(MiniGameRegistry.Get(open),()=>{
                if(MiniGameHost.IsSubmitted(final)) Finish(a);
                else Release();
            },()=>Commit(a,false))) { Debug.LogError("无法打开调查 "+open); Release(); }
        }
        void Finish(CaseAction a)
        {
            if(a.price==0) Commit(a);
            if(a.target=="bridge") Say(a.after,()=>view.HoldBridge(()=>EndAction(a.id)));
            else Say(a.after,()=>{
                // Stay at the witness when a second piece is already in hand, or the frog
                // is still asking questions. The player may close the menu between replies.
                string next = a.id=="bucketTold"?"bootsTold":a.id=="bootsTold"?"bucketTold":
                    a.id=="frogStart"?"frogRound1":a.id=="frogRound1"?"frogRound2":a.id=="frogRound2"?"frogRound3":null;
                if(next!=null && open.TryGetValue(a.target,out var choices) && choices.Exists(x=>x.id==next)) view.Pick(choices);
                else EndAction(a.id);
            });
        }

        // Only the successful action path arrives here, after dialogue and any bridge hold.
        // Commit already saved the milestone. Restoring a save never queues a recap.
        void EndAction(string id)
        {
            RecapChapter chapter;
            switch(id)
            {
                case "roofLook":      chapter=RecapChapter.Coop; break;
                case "chicksConfess": chapter=RecapChapter.Crow; break;
                case "bridgeStep":    chapter=RecapChapter.Feathers; break;
                case "comicDone":     chapter=RecapChapter.RedRoof; break;
                case "caseClosed":    chapter=RecapChapter.Home; break;
                default: Release(); return;
            }
            if (GameEvents.InputLocked || RecapScenes.IsPlaying)
            {
                Debug.LogWarning("[Recap] Another modal owns input at "+id);
                Release();
                return;
            }
            StartCoroutine(PlayRecap(chapter));
        }

        IEnumerator PlayRecap(RecapChapter chapter)
        {
            // Keep pending until unload. Drive the iterator here to catch scene load failures.
            var playback=RecapScenes.Play(chapter);
            try
            {
                GameEvents.RaiseNotebookOpened();
                while (true)
                {
                    bool more;
                    try { more=playback.MoveNext(); }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[Recap] "+chapter+" skipped. "+e);
                        break;
                    }
                    if (!more) break;
                    yield return playback.Current;
                }
            }
            finally
            {
                (playback as IDisposable)?.Dispose();
                GameEvents.RaiseNotebookClosed();
                Release();
            }
        }

        void Commit(CaseAction a, bool save = true)
        {
            if(Done(a.id)) return;
            RecordFacts(a);
            LinearWorld.OnActionCommitted(a.id);
            Changed();
            if (save) SaveService.Save();
        }
        // Also used by editor checkpoints. No effects, input or disk writes here.
        internal static void RecordFacts(CaseAction a)
        {
            Mark(a.id);
            if(a.grants!=null) foreach(var k in a.grants) Mark(k);
            if(a.notes!=null) for(int i=0;i<a.notes.Length;i++)
                if(CaseAction.ReadLine(a.notes[i],Done)!=null) Mark("note/"+a.id+"/"+i);
        }

#if UNITY_EDITOR
        internal static void DebugPreview(RecapChapter chapter)
        {
            if (!Active || Busy || RecapScenes.IsPlaying) return;
            current.pending = true;
            current.StartCoroutine(current.PlayRecap(chapter));
        }

        internal static void DebugStartFinale(CaseAction action)
        {
            if (!Active || Busy || !action.Available(Done)) return;
            if (action.id == "roofLook") LinearWorld.DebugLookAtRoof();
            LinearWorld.BeforeInteract(action.target);
            current.Begin(action);
        }
#endif
        internal void Release() { CaseSceneShot.End(); pending=false; blockedFrame=Time.frameCount; }
        void FinishSpeech()
        {
            var then=dialogueEnded;
            dialogueEnded=null;
            if(then!=null) then();
        }
        void Say(string[] lines, Action then)
        {
            var graph=new DialogueGraph { Module="linear_case" };
            if(lines!=null) foreach(var raw in lines)
            {
                var s=CaseAction.ReadLine(raw,Done);
                if(string.IsNullOrEmpty(s)) continue;
                SplitSpeech(s,out var speaker,out var body);
                var name=speaker??"描述";
                var n=new DialogueNode {Id=graph.Nodes.Count+1,NpcName=name=="芦笛"?"玩家":name, Dialogue=body,NpcSprite=Portrait(name)};
                if(n.Id>1) graph.Nodes[n.Id-1].Next=n.Id;
                graph.Nodes.Add(n.Id,n);
            }
            if(graph.Nodes.Count==0) { then(); return; }
            pending=true;
            dialogueEnded=then;
            DialogueManager.Instance.StartWithData(graph,1);
        }

        internal static void SplitSpeech(string line,out string speaker,out string body)
        {
            int cut=line.IndexOf('　');
            speaker=cut>0?line.Substring(0,cut):null;
            body=cut>0?line.Substring(cut+1).Trim():line;
        }

        static string Portrait(string speaker)
        {
            switch(speaker)
            {
                case "鼠弟": case "鼠哥": return "兜售";
                case "豆豆": case "瓜子": case "米粒": case "阿满": return Done("chicksConfess")?"愧疚":"装酷";
                case "黑猫": return "审视";
                case "悲伤蛙": return "丧";
                case "淑芬": return Done("comicDone")?"护雏":"守望";
                case "乌鸦": return "得意";
                case "大黄": return Done("dogSober")?"执勤":"醉倒";
                case "闪电蜗牛": return "待机";
                default:return null;
            }
        }
    }
}
