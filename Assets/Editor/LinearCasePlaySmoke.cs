using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EggRescue;
using EggRescue.MiniGame;
using EggRescue.Recaps;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Batch-only. Omit -quit: the smoke test exits after the real scene has completed both routes.
// -batchmode -projectPath <isolated checkout> -executeMethod LinearCasePlaySmoke.Run -logFile <log>
// Inputs are synthetic; this validates the handoffs and persistence, not parkour or puzzle dexterity.
[InitializeOnLoad]
public static class LinearCasePlaySmoke
{
    const string ActiveKey = "EggRescue.BCaseSmoke.active";
    const string PathKey = "EggRescue.BCaseSmoke.scratch";
    const BindingFlags All = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static readonly string[] full = (
        "commission chicksMeet chickEaves chickDown chicksMonster frogMeet frogWords dogWakeLook dogWitness roofLook "+
        "wallInspect dogCall chickRemedy waterTaken dogSober ladderBorrow ladderSet crowMeet stoneSketch chicksConfess "+
        "eggBoard windowTracks daisyGuess greyFeather cuihuaFeather pigeonTalk pitHoof sheepStep mudFeather daisyAdmits bootsHeard "+
        "dogTrail bridgeStep dogDoor doorTried catBowl catMarks catReveal catTasks "+
        "greenSeen frogStart frogRound1 frogRound2 frogRound3 fishTaken fishGiven bootsFound bootsTold bucketFound bucketTold "+
        "caseTold windowOpen comicDone caseClosed snailEnd").Split(' ');
    static readonly string[] paid = ("bootsFound bucketFound bucketTold bootsTold caseTold paidFrog frogShortcut "+
        "fishTaken fishGiven windowOpen comicDone caseClosed").Split(' ');
    static Dictionary<string,CaseAction> data;
    static int index, frame, clicks, totalBoards, playedComic, interruptedQ12;
    static bool alternate, wrongTried, shortSeen, declined, running, failure;
    static int lastBoard, interruptedPit, initialFrames;
    static bool firstNotebook, finishing;
    static readonly HashSet<string> solvedChapterBoards=new HashSet<string>();
    static double deadline;
    static readonly string[] recapOrder = {
        "roofLook","chicksConfess","bridgeStep","comicDone","caseClosed","comicDone","caseClosed"
    };
    static int recapCount;
    static ChapterRecap watching;
    static string ActiveId {get {var r=alternate?paid:full;return index<r.Length?r[index]:"complete";}}
    static string Scratch {get {return SessionState.GetString(PathKey,"");}}
    static bool IsOn {get {return SessionState.GetBool(ActiveKey,false);}}

    static LinearCasePlaySmoke()
    {
        EditorApplication.update+=Tick;
    }
    public static void Run()
    {
        if(!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use a separate batch-mode editor for this test.");
        // This method must be able to install the save redirect before it opens a gameplay scene.
        string dir=Path.Combine(Path.GetTempPath(),"windmill-linear-smoke-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        SessionState.SetString(PathKey,Path.Combine(dir,"isolated-save.json"));
        InstallRedirect();
        SessionState.SetBool(ActiveKey,true);
        EditorSceneManager.playModeStartScene=null;
        EditorSceneManager.OpenScene("Assets/Scenes/Mechanics_Code.unity");
        EditorApplication.isPlaying=true;
        Debug.Log("[LinearSmoke] Requested gameplay scene. Save file "+Scratch);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void InstallBeforeBoot()
    {
        if(!IsOn) return;
        InstallRedirect();
        GameSession.Pending=GameSession.Mode.NewGame;
    }
    static void InstallRedirect()
    {
        FieldInfo field=typeof(SaveService).GetField("TestPath",All);
        PropertyInfo prop=typeof(SaveService).GetProperty("TestPath",All);
        if(field!=null)field.SetValue(null,Scratch);
        else if(prop!=null && prop.CanWrite)prop.SetValue(null,Scratch,null);
        else throw new InvalidOperationException("No editor-only SaveService.TestPath; refusing to run.");
        Assert(SaveService.Path==Scratch && !String.IsNullOrEmpty(Scratch),"No test save redirect.");
    }
    static void Assert(bool condition,string msg) { if(!condition)throw new InvalidOperationException(msg); }
    static void Log(string msg) { Debug.Log("[LinearSmoke] "+msg); }
    static void Tick()
    {
        if(!IsOn || failure || !EditorApplication.isPlaying) return;
        try
        {
            if(!running)
            {
                if(!LinearCase.Active) return;
                InstallRedirect();
                data=new Dictionary<string,CaseAction>();
                foreach(var a in JsonUtility.FromJson<CaseScript>(Resources.Load<TextAsset>("GameData/linear_case").text).actions)data.Add(a.id,a);
                running=true;deadline=EditorApplication.timeSinceStartup+240; // five interactive previews before the routes
                Assert(!LinearCase.Done("commission"),"Test did not start fresh.");
                Assert(LinearCase.Prompt("E12")==null && LinearCase.Prompt("powder_pit")==null && LinearCase.Prompt("E13")==null,"Early investigation visible.");
                Log("Fresh scene initialized.");
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Stalled at "+ActiveId+" puzzle="+MiniGameHost.CurrentId+" locked="+GameEvents.InputLocked+" buttons="+string.Join(",",Labels()));
            if(frame==Time.frameCount)return;
            frame=Time.frameCount;
            if (!firstNotebook)
            {
                if (initialFrames++ < 2) return; // let scene Start and HUD bindings complete
                if (!ChapterDebugChecks.Tick(Scratch)) return;
                deadline=EditorApplication.timeSinceStartup+100; // previews have their own budget
                LinearNotebookChecks.Milestone("start"); firstNotebook=true;return;
            }
            if(LinearNotebookChecks.WaitingForInk())return;
            if (finishing)
            {
                // Loading a much older farm at the current player position can make a
                // proximity witness speak on the next frame. Finish only that normal
                // dialogue before trying to reopen the book; all other modal locks fail.
                if(GameEvents.DialogueActive) { Log("Post-load ambient dialogue"); DriveDialogue(); return; }
                Assert(!LinearCase.Busy,"Unexpected post-load modal: paused="+GameEvents.Paused+", notebook="+GameEvents.NotebookOpen+", board="+MiniGameHost.CurrentId+", UI="+string.Join(",",Labels()));
                if(!LinearNotebookChecks.Finish(Scratch))return;
                SessionState.SetBool(ActiveKey,false);
                Log("PASS. Completed free and paid routes, "+totalBoards+" board handoffs, "+playedComic+" comic pages, "+clicks+" dialogue advances. Isolated save "+Scratch);
                EditorApplication.Exit(0);return;
            }
            if(RecapScenes.IsPlaying) { DriveRecap(); return; }
            if(DriveDialogue() || DriveBoard() || DriveComic())return;
            string k=ActiveId;
            if(k=="complete")
            {
                if(LinearCase.Busy)return;
                Assert(recapCount==(alternate?7:5),"Missing chapter recap before route end.");
                if(!alternate){StartPaid();return;}
                Assert(shortSeen && declined && wrongTried && interruptedQ12==2,"Some retry or purchase checks were skipped.");
                Assert(solvedChapterBoards.Count==5 && interruptedPit==3,"New chapter board judgment or partial progress was skipped.");
                Assert(playedComic==20,"Expected two runs through ten distinct comic panels, got "+playedComic);
                Assert(GameState.GetInt("CheeseCount")==0 && LinearCase.Done("paidFrog"),"Price/receipt lost.");
                Assert(SaveService.Load() && LinearCase.Done("caseClosed"),"Final stamp not present after reload.");
                finishing=true;return;
            }
            var action=data[k];
            if(LinearCase.Done(k) && GameEvents.NotebookOpen &&
                (k=="bucketTold" || k=="bootsTold" || k=="frogStart" || k=="frogRound1" || k=="frogRound2"))
            {
                // Leaving the optional follow-up should not roll back the answer/exhibit. Resume via E.
                foreach(var heading in UnityEngine.Object.FindObjectsOfType<TMP_Text>())
                    if(heading.name=="Heading" && heading.text=="想问些什么？" && Click("收起"))return;
            }
            if(LinearCase.Done(k) && !LinearCase.Busy)
            {
                Log((alternate?"paid ":"free ")+k);
                CheckMilestone(k);
                index++;deadline=EditorApplication.timeSinceStartup+100;return;
            }
            if(DriveCaseMenu(action))return;
            if(LinearCase.Busy || LinearCase.Done(k) || action.target=="AUTO") return;
            if(k=="pitHoof" && interruptedPit==1)
            { Assert(SaveService.Load() && !LinearCase.Done(k),"Partial powder investigation must remain incomplete."); interruptedPit=2; }
            Assert(action.Available(LinearCase.Done),"Unexpected gate failure at "+k);
            Assert(LinearCase.Prompt(action.target)!=null,"No prompt for "+k+" at "+action.target);
            LinearCase.Interact(action.target);
        }
        catch(Exception e)
        {
            failure=true;SessionState.SetBool(ActiveKey,false);
            Debug.LogError("[LinearSmoke] FAIL at "+ActiveId+"\n"+e);
            EditorApplication.Exit(2);
        }
    }
    static void DriveRecap()
    {
        Assert(LinearCase.Busy && GameEvents.NotebookOpen && !GameEvents.DialogueActive &&
               !MiniGameHost.IsOpen,"Unexpected modal during recap.");
        var player=UnityEngine.Object.FindObjectOfType<ChapterRecap>();
        if(!player || player.IsFinished) return; // Additive load/unload.
        if(watching!=player)
        {
            Assert(recapCount<recapOrder.Length && ActiveId==recapOrder[recapCount] &&
                LinearCase.Done(ActiveId),"Recap out of order or before commit.");
            var chapter=(RecapChapter)(recapCount<5 ? recapCount+1 : recapCount-1);
            Assert(player.gameObject.scene.path==RecapScenes.PathFor(chapter),"Wrong chapter scene.");
            watching=player;
            player.Finished+=p=>recapCount++;
        }
        if(!player.Waiting)return;
        var area=player.Current.area;
        var point=RectTransformUtility.WorldToScreenPoint(null,area.TransformPoint(area.rect.center));
        Assert(player.TryClick(point),"Could not click recap clue "+player.Solved);
    }

    static void CheckMilestone(string k)
    {
        Assert(SaveService.Path==Scratch && File.Exists(Scratch),"Commit not serialized to test file.");
        LinearNotebookChecks.Milestone(k);
        switch(k)
        {
            case "chicksMonster": Assert(LinearCase.Prompt("E01")==null,"Third trace remained active.");break;
            case "chicksConfess": Assert(LinearCase.Prompt("window_tracks")!=null && !data["dogTrail"].Available(LinearCase.Done),"Sheep chapter skipped.");break;
            case "sheepStep": Reload(k);Assert(data["mudFeather"].Available(LinearCase.Done),"Cannot resume second pit search.");break;
            case "eggBoard": File.Copy(Scratch,Scratch+".board",true);LinearNotebookChecks.WatchFirstInk();break;
            case "bootsHeard":
                File.Copy(Scratch,Scratch+".after-sheep",true);
                File.Copy(Scratch+".board",Scratch,true);
                Reload("eggBoard");LinearNotebookChecks.Milestone("partial rewind");
                File.Copy(Scratch+".after-sheep",Scratch,true);Reload("bootsHeard");
                break;
            case "catTasks": if(!alternate) File.Copy(Scratch,Scratch+".cat",true);break;
            case "bootsTold": if(!alternate){Reload(k);Assert(!LinearCase.Done("bucketTold") && !LinearCase.Done("windowOpen"),"Partial presentation opened window.");}break;
            case "paidFrog": Reload(k);Assert(GameState.GetInt("CheeseCount")==0 && !data[k].Available(LinearCase.Done) && data["frogShortcut"].Available(LinearCase.Done) && !LinearCase.Done("greenSeen"),"Paid shortcut invalid after reload.");break;
            case "fishGiven": if(!alternate) Assert(!LinearCase.Done("windowOpen") && !LinearCase.Done("caseTold"),"Fish alone opened window.");break;
            case "comicDone": Assert(!LinearCase.Done("caseClosed") && LinearCase.Prompt("NPC_488")!=null && !data["snailEnd"].Available(LinearCase.Done),"Epilogue started closed.");break;
            case "caseClosed": if(!alternate) Assert(!LinearCase.Done("paidFrog") && GameState.GetInt("CheeseCount")==0,"Free route spent cheese.");break;
        }
    }
    static void Reload(string fact)
    {
        Assert(SaveService.Load() && LinearCase.Done(fact),"Load lost "+fact);
    }
    static void StartPaid()
    {
        File.Copy(Scratch+".cat",Scratch,true);
        Assert(SaveService.Load() && LinearCase.Done("catTasks") && !LinearCase.Done("caseClosed") && !LinearCase.Done("greenSeen"),"Restoring earlier save did not replace facts.");
        LinearNotebookChecks.Milestone("rewind");
        alternate=true;index=0;deadline=EditorApplication.timeSinceStartup+100;
        Log("Restored pre-investigation checkpoint for independent paid route.");
    }
    static bool DriveDialogue()
    {
        var d=DialogueManager.Instance;if(d==null || !GameEvents.DialogueActive)return false;
        LinearNotebookChecks.Blocked("dialogue");
        MethodInfo next=typeof(DialogueManager).GetMethod("OnNextClick",All);
        Assert(next!=null,"Dialogue advance callback missing.");next.Invoke(d,null);clicks++;return true;
    }
    static bool DriveBoard()
    {
        if(!MiniGameHost.IsOpen)return false;
        var board=UnityEngine.Object.FindObjectOfType<MiniGameBoard>();
        Assert(board!=null,"No active board in scene.");
        LinearNotebookChecks.Blocked("board");
        var expected=data[ActiveId].puzzle;
        Assert(expected==board.DefId || (expected=="Q12" && board.DefId=="Q12B"),"Wrong puzzle "+board.DefId+" vs "+expected);
        if(board.State!=MiniGameState.Play)return true;
        if(lastBoard==board.GetInstanceID())
        {
            // Q19 waits for its direction cards after placing the last fragment.
            if(board.DefId=="Q19") LinearPuzzleAudit.DriveRealBoard(board);
            return true;
        }
        lastBoard=board.GetInstanceID();totalBoards++;
        if(board.DefId.StartsWith("L",StringComparison.Ordinal) || board.DefId=="Q12")
        {
            Assert(board.DefId!="Q12" || interruptedQ12==0,"Completing uncover did not survive a Q12B exit.");
            SolveChapterBoard(board);return true;
        }
        if(board.DefId=="Q12B")
        {
            var parent=board.GetComponentInChildren<EggRescue.MiniGame.Boards.RotateBoard>();
            var faceFront=FindNode(board,"FaceFront");var faceBack=FindNode(board,"FaceBack");
            var heart=FindNode(board,"Target_heart").GetComponent<Button>();var grin=FindNode(board,"Target_ghost").GetComponent<Button>();
            Assert(faceFront.transform.Find("PaintedHeart") && faceBack.transform.Find("CrookedGrin"),"Missing distinct stone drawings.");
            Assert(heart && grin && parent,"Missing stone hit targets.");
            var turn=parent.GetType().GetMethod("ApplyAngle",All);
            if(interruptedQ12==0)
            {
                Assert(faceFront.activeInHierarchy && !faceBack.activeInHierarchy,"Both drawings visible from front.");
                grin.onClick.Invoke();Assert(board.CaptureProgress().Done==0,"Hidden face counted.");
                turn.Invoke(parent,new object[]{180f,true});
                grin.onClick.Invoke();Assert(board.CaptureProgress().Done==0,"Back confirmed before front.");
                turn.Invoke(parent,new object[]{0f,true});
                Assert(heart.interactable,"Heart not clickable.");
                heart.onClick.Invoke();heart.onClick.Invoke();
                Assert(board.CaptureProgress().Done==1 && board.State==MiniGameState.Play,"Repeated heart bypassed the flip.");
                interruptedQ12=1;
                typeof(MiniGameBoard).GetMethod("ConfirmExit",All).Invoke(board,null);
                Log("Exited Q12B after confirming only the heart.");
            }
            else
            {
                Assert(board.CaptureProgress().Done==1,"Front confirmation was lost.");
                turn.Invoke(parent,new object[]{180f,true});
                Assert(!faceFront.activeInHierarchy && faceBack.activeInHierarchy && grin.interactable && !heart.interactable,"Incorrect face after turning.");
                grin.onClick.Invoke();
                Assert(board.State==MiniGameState.Complete && board.CaptureProgress().Done==2,"Sketch submitted without two verified faces.");
                interruptedQ12=2;
                Log("Real board judged complete: Q12B");
            }
            return true;
        }
        // Exercise the other original templates through their own pickup, drop and judgment.
        LinearPuzzleAudit.DriveRealBoard(board);
        return true;
    }
    static GameObject FindNode(MiniGameBoard board,string name)
    {
        foreach(var t in board.GetComponentsInChildren<Transform>(true))if(t.name==name)return t.gameObject;
        throw new InvalidOperationException("Missing board control "+name);
    }
    static void SolveChapterBoard(MiniGameBoard board)
    {
        var id=board.DefId;
        var template=board.Definition.Template;
        var content=MiniGameRegistry.Content(board.Definition);
        var type=board.GetType();
        var read=board.CaptureProgress();
        if(template==MiniGameTemplate.Magnifier)
        {
            var inspect=type.GetMethod("Investigate",All);
            inspect.Invoke(board,new object[]{new Vector2(-2000f,-2000f)});
            Assert(board.CaptureProgress().Done==read.Done,"A magnifier miss counted in "+id);
            if(id=="L04" && interruptedPit==2)
            {
                Assert(read.Done==1,"L04 did not restore the first finding.");
                Assert(!String.IsNullOrEmpty(read.MaskBase64) && System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(read.MaskBase64)).Contains(content.Targets[0].Id),"L04 restored count but lost target identity.");
                interruptedPit=3;
            }
            for(int i=read.Done;i<content.Targets.Length;i++)
            {
                var p=content.Targets[i].Pos;
                inspect.Invoke(board,new object[]{new Vector2(p.x,-p.y)});
                Assert(board.CaptureProgress().Done==i+1,"Magnifier hit not registered in "+id);
                if(id=="L04" && interruptedPit==0)
                {
                    Assert(board.State==MiniGameState.Play && content.Targets.Length>1,"First L04 mark finished the whole board.");
                    interruptedPit=1;
                    typeof(MiniGameBoard).GetMethod("ConfirmExit",All).Invoke(board,null);
                    Log("Exited L04 after the first of two traces; will reload.");
                    return;
                }
            }
        }
        else if(template==MiniGameTemplate.Uncover)
        {
            var covers=(List<MiniGamePiece>)typeof(MiniGameBoard).GetField("Pieces",All).GetValue(board);
            var parks=(List<DropTarget>)typeof(MiniGameBoard).GetField("Targets",All).GetValue(board);
            Assert(covers.Count>0 && parks.Count==1,"Absent cover or destination in "+id);
            var targets=new List<Button>();
            foreach(var b in board.GetComponentsInChildren<Button>(true))
                if(b.name.StartsWith("Target_",StringComparison.Ordinal))targets.Add(b);
            Assert(targets.Count==content.Targets.Length,"Incorrect uncover targets.");
            foreach(var b in targets)
            {
                Assert(!b.interactable,"Evidence visible before uncovering in "+id);
                b.onClick.Invoke();
                Assert(board.CaptureProgress().Done==0,"Occluded click counted in "+id);
            }
            var drop=type.GetMethod("OnDrop",All);
            int parked=0;
            if(id=="Q12")Assert(covers.Count==3,"Expected three nest bundles.");
            foreach(var cover in covers)
            {
                Assert(!(bool)drop.Invoke(board,new object[]{new DropTarget{Id="outside"},cover.Handle}),"Wrong destination accepted.");
                Assert((bool)drop.Invoke(board,new object[]{parks[0],cover.Handle}),"Cannot park cover in "+id);
                if(++parked<covers.Count && id=="Q12") {
                    Assert(!targets[0].interactable,"Stone exposed before the third bundle was parked.");
                    targets[0].onClick.Invoke();Assert(board.CaptureProgress().Done==0,"Two bundles bypassed the third.");
                }
            }
            foreach(var b in targets)
            {
                Assert(b.interactable,"Could not expose clue in "+id);
                b.onClick.Invoke();
            }
        }
        else throw new InvalidOperationException("Unsupported chapter board "+id);
        Assert(board.State==MiniGameState.Complete && board.CaptureProgress().Done==content.Targets.Length,
            "Board judge did not signal completion in "+id);
        if(id.StartsWith("L",StringComparison.Ordinal)) solvedChapterBoards.Add(id);
        Log("Real board judged complete: "+id);
    }
    static bool DriveComic()
    {
        var comic=UnityEngine.Object.FindObjectOfType<EndingController>();
        if(!comic || ActiveId!="comicDone" || LinearCase.Done("comicDone"))return false;
        var phase=(string)typeof(EndingController).GetField("_phase",All).GetValue(comic);
        if(phase==null || phase=="idle" || phase=="done")return false;
        LinearNotebookChecks.Blocked("comic");
        if(phase=="waitClick")
        {
            Assert(comic.panels!=null && comic.panels.Length==10,"Comic does not have ten panels.");
            int i=(int)typeof(EndingController).GetField("_panelIndex",All).GetValue(comic);
            Assert(i==1+playedComic%10 && comic.panels[i-1].activeInHierarchy,"Comic skipped or hid panel "+i);
            typeof(EndingController).GetMethod("OnAdvance",All).Invoke(comic,null);playedComic++;
        }
        return true;
    }
    static IEnumerable<string> Labels()
    {
        foreach(var b in UnityEngine.Object.FindObjectsOfType<Button>())
        {
            var label=b.GetComponentInChildren<TMP_Text>();if(label && b.transform.root!=null) yield return label.text;
        }
    }
    static Button Find(string text, bool prefix=false)
    {
        foreach(var b in UnityEngine.Object.FindObjectsOfType<Button>())
        {
            if(b.name!="Choice")continue;
            var label=b.GetComponentInChildren<TMP_Text>();
            if(label && (prefix?label.text.StartsWith(text,StringComparison.Ordinal):label.text==text))return b;
        }
        return null;
    }
    static bool Click(string text,bool prefix=false)
    {
        var b=Find(text,prefix);
        if(!b || !b.isActiveAndEnabled || !b.interactable)return false;
        b.onClick.Invoke();return true;
    }
    static bool DriveCaseMenu(CaseAction a)
    {
        if(!GameEvents.NotebookOpen)return false;
        LinearNotebookChecks.Blocked("choice");
        if(Click("继续"))return true;
        if(a.id=="paidFrog")
        {
            var offer=Find(a.label,true);
            if(offer && !shortSeen)
            {
                Assert(!offer.interactable && !LinearCase.Done(a.id),"Insufficient balance allowed purchase.");
                Assert(Click("收起"),"No exit from shop.");shortSeen=true; GameState.SetInt("CheeseCount",8); return true;
            }
            if(!declined && Click("先不买"))
            {
                declined=true;Assert(GameState.GetInt("CheeseCount")==8 && !LinearCase.Done(a.id),"Declining spent money.");return true;
            }
            if(declined && Click("确认购买"))return true;
        }
        if(a.answers!=null)
        {
            if(a.id=="frogRound2" && !wrongTried && Click(a.answers[0]))
            {
                wrongTried=true;Assert(LinearCase.Done("frogRound1") && !LinearCase.Done(a.id),"Wrong answer advanced.");return true;
            }
            if(Click("再听它说一次") || Click(a.answers[a.correct]))return true;
        }
        return Click(a.label,a.price>0);
    }
}
