#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using EggRescue;
using EggRescue.MiniGame;
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class LinearPuzzleAudit
{
 const BindingFlags BF=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly;
 const string K="Windmill.linear.puzzlemenu.audit";
 static string[] ids={"Q13","Q01","Q02","Q03","Q04","Q05","Q06","Q07","Q08","Q09","Q10","Q11","Q12","Q14","Q15","Q16","Q17","Q18","Q19","L01","L02","L03","L04","L05"};
 static bool placedTiles, q13Exited, q13Reloaded; static int jigsawInstance; static int idx,stage,frame,errors,stageFrame;static bool live,opened,solved,detail;
 static double deadline;static string scratch,archive;static readonly HashSet<string> won=new HashSet<string>();
 static LinearPuzzleAudit(){EditorApplication.update+=Tick;}
 public static void Run(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Open edit mode.");
   var d=Path.Combine(Path.GetTempPath(),"windmill-audit-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(d);
   SessionState.SetString(K+"save",Path.Combine(d,"save.json"));SessionState.SetBool(K,true);
   EditorSceneManager.playModeStartScene=null;EditorSceneManager.OpenScene("Assets/Scenes/Mechanics_Code.unity");EditorApplication.EnterPlaymode();
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
 static void Reset(){if(!SessionState.GetBool(K,false))return; SaveService.TestPath=SessionState.GetString(K+"save","");GameSession.Pending=GameSession.Mode.NewGame;}
 static void Verify(bool pass,string m){if(!pass)throw new Exception(m);}
 static void Log(string s){Debug.Log("[PuzzleMenuAudit] "+s);}
 static object Read(object o,string n){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,BF);if(f!=null)return f.GetValue(o);}throw new Exception("field "+n);}
 static void Set(object o,string n,object v){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,BF);if(f!=null){f.SetValue(o,v);return;}}throw new Exception("field "+n);}
 static object Call(object o,string n,params object[] args){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetMethods(BF).FirstOrDefault(x=>x.Name==n && x.GetParameters().Length==args.Length);if(f!=null)return f.Invoke(o,args);}throw new Exception("method "+n);}
 static void Next(int n){stage=n;stageFrame=Time.frameCount;deadline=EditorApplication.timeSinceStartup+100;}
 static void Tick(){
   if(!SessionState.GetBool(K,false)||!EditorApplication.isPlaying || frame==Time.frameCount)return;frame=Time.frameCount;
   try{
    if(!live){if(!LinearCase.Active)return;live=true;deadline=EditorApplication.timeSinceStartup+120;scratch=SaveService.TestPath;Verify(scratch!=null && scratch==SaveService.Path,"scratch");Log("real level with isolated save "+scratch);}
    Verify(EditorApplication.timeSinceStartup<deadline,"stalled stage "+stage+" id "+idx+" modal "+LinearCase.Busy);
    if(Time.frameCount-stageFrame<4)return;
    if(stage!=0){SessionFlow();return;}
    if(idx>=ids.Length){Next(1);return;}
    if(!opened){opened=true;solved=false;detail=false;placedTiles=false;Log("opening "+ids[idx]);Verify(MiniGameHost.Open(ids[idx]),"host refused");return;}
    if(!MiniGameHost.IsOpen){if(ids[idx]=="Q13" && q13Exited && !q13Reloaded){q13Reloaded=true;Verify(SaveService.Save() && SaveService.Load(),"reopen Q13 save");opened=false;return;}Verify(solved,"closed without judgment "+ids[idx]);opened=false;idx++;deadline=EditorApplication.timeSinceStartup+100;return;}
    var b=Object.FindObjectOfType<MiniGameBoard>();if(!b || b.State!=MiniGameState.Play || won.Contains(b.DefId) || detail)return;
    try{if(!DriveRealBoard(b,true))return;Verify(b.State==MiniGameState.Complete,"never reached Complete, done="+b.CaptureProgress().Done+"/"+b.CaptureProgress().Total);won.Add(b.DefId);Log("PASS real judgment "+b.DefId+" ("+b.Definition.Template+")");solved=true;}
    catch(Exception ex){Log("FAIL real judgment "+b.DefId+" "+ex.GetBaseException());errors++;detail=true;solved=true;Call(b,"ConfirmExit");}
   }catch(Exception ex){Debug.LogError("[PuzzleMenuAudit] FATAL stage="+stage+" "+ex);End(2);}
 }
 static void End(int n){SessionState.EraseBool(K);Log("END "+n+" judged="+won.Count+" failures="+errors);EditorApplication.Exit(n);}
 static void Drop(MiniGameBoard b,string piece,DropTarget t){
   var ps=(List<MiniGamePiece>)Read(b,"Pieces");var p=ps.First(q=>q.Id==piece);
   Call(b,"BeginCarry",p,p.Rect.anchoredPosition);Set(b,"_pressScreen",(Vector2)Input.mousePosition+new Vector2(40f,0)); // actual drag exceeds click slop
   Vector2 v=t.Shape==DropShape.Circle?t.Center:t.Rect.center;
   p.Handle.SyncTo(v);Call(b,"ReleaseCarry",(object)v);
 }
 internal static bool DriveRealBoard(MiniGameBoard b,bool partialQ13=false)
 {
   if(b.DefId=="Q19")
   {
      if(jigsawInstance!=b.GetInstanceID()){jigsawInstance=b.GetInstanceID();placedTiles=false;}
      if(placedTiles && !b.GetComponentsInChildren<Button>(true).Any(x=>x.name=="Dir_往鸡舍"))return false;
   }
   Solve(b,partialQ13);
   if(b.DefId=="Q13" && partialQ13 && q13Exited && !q13Reloaded)return false;
   if(b.DefId=="Q19" && placedTiles && !b.GetComponentsInChildren<Button>(true).Any(x=>x.name=="Dir_往鸡舍"))return false;
   Verify(b.State==MiniGameState.Complete,b.DefId+" failed to reach Complete after legitimate inputs.");
   return true;
 }
 static void Solve(MiniGameBoard b,bool partialQ13){
   string id=b.DefId;var c=MiniGameRegistry.Content(b.Definition);
   var ts=(List<DropTarget>)Read(b,"Targets");var ps=(List<MiniGamePiece>)Read(b,"Pieces");
   switch(b.Definition.Template){
   case MiniGameTemplate.Testimony:
    if(id=="Q13" && partialQ13 && q13Reloaded){var first=ps.First(x=>x.Id==c.Cards[0].Id);Verify(first.Placed && b.CaptureProgress().Done==1,"restored first Q13 card not locked/unique");}
    foreach(var card in c.Cards.OrderBy(x=>string.IsNullOrEmpty(x.SlotId)?0:1)){
      if(id=="Q13" && partialQ13 && q13Reloaded && card.Id==c.Cards[0].Id)continue;
      if(string.IsNullOrEmpty(card.SlotId)){var n=b.CaptureProgress().Done;Drop(b,card.Id,ts[0]);Verify(b.CaptureProgress().Done==n,"decoy accepted");continue;}
      var target=ts.First(t=>t.Id==card.SlotId);int before=b.CaptureProgress().Done;Drop(b,card.Id,target);
      Verify(b.CaptureProgress().Done==before+1,"valid card "+card.Id+" → "+card.SlotId+" refused at "+before+"/"+b.CaptureProgress().Total);
      if(id=="Q13" && card.Id==c.Cards[0].Id){
        var filed=ps.First(x=>x.Id==card.Id);Verify(filed.Placed,"first Q13 card draggable after filing");
        Verify(!(bool)Call(b,"OnDrop",target,filed.Handle) && b.CaptureProgress().Done==before+1,"duplicate Q13 card accepted");
        if(partialQ13 && !q13Exited){q13Exited=true;Call(b,"ConfirmExit");return;}
      }
      if(id=="Q13" && card.Id==c.Cards[1].Id){
        var a=ps.First(x=>x.Id==c.Cards[0].Id); var e=ps.First(x=>x.Id==card.Id);
        Verify(a.Placed && e.Placed,"Q13 cards unlocked");
        float gap=Mathf.Abs(a.HomePos.x-e.HomePos.x)-(a.Rect.rect.width+e.Rect.rect.width)*.5f;
        Verify(gap>=2,"Q13 card faces cover each other, gap="+gap);
        foreach(var f in new[]{a,e}) {var txt=f.Rect.Find("Text").GetComponent<TMPro.TMP_Text>();
          txt.ForceMeshUpdate(true); Verify(!txt.isTextOverflowing && txt.rectTransform.rect.width<f.Rect.rect.width,"Q13 statement text overran its card "+f.Id);}
        Log("Q13 two distinct statements filed on one event, gap="+gap);
      }
    }break;
   case MiniGameTemplate.Tweezer:
    foreach(var p in ps)Drop(b,p.Id,ts.First());break;
   case MiniGameTemplate.Jigsaw:
    if(!placedTiles){for(int i=0;i<ps.Count;i++)Drop(b,"t"+i,ts.First(t=>t.Id==c.Slots[i].Id));placedTiles=true;return;}
    var choices=b.GetComponentsInChildren<Button>(true);var wrong=choices.First(x=>x.name=="Dir_往红顶屋");var right=choices.First(x=>x.name=="Dir_往鸡舍");wrong.onClick.Invoke();Verify(b.State==MiniGameState.Play,"wrong boot direction passed");right.onClick.Invoke();break;
   case MiniGameTemplate.Magnifier:
    foreach(var t in c.Targets)Call(b,"Investigate",new Vector2(t.Pos.x,-t.Pos.y));break;
   case MiniGameTemplate.Uncover:
    foreach(var p in ps)Drop(b,p.Id,ts[0]);
    foreach(var but in b.GetComponentsInChildren<Button>(true).Where(x=>x.name.StartsWith("Target_"))){Verify(but.interactable,"uncovered but unavailable "+but.name);but.onClick.Invoke();}
    break;
   case MiniGameTemplate.Rubbing:
    foreach(var obj in (IList)Read(b,"_segments")){
      var r=(Rect)Read(obj,"Rect");for(float y=r.yMin+1;y<r.yMax+3;y+=3)Call(b,"Stamp",new Vector2(r.xMin,y),new Vector2(r.xMax,y));
    }Call(b,"SampleCoverage");break;
   case MiniGameTemplate.Rotate:
    foreach(var obj in (IList)Read(b,"_targets")){
      var but=(Button)Read(obj,"Button");var owner=Read(obj,"Owner");
      for(int step=0;step<2 && !(bool)Read(obj,"Confirmed");step++){
         if(owner==null)Call(b,"ApplyAngle",step*180f,true);
         else{Call(b,"ApplyObjectAngle",owner,step*180f);Call(b,"RefreshMultiTargets");}
         if(but.interactable)but.onClick.Invoke();
      }
      Verify((bool)Read(obj,"Confirmed"),"could not turn to "+but.name);
    }break;
   default:throw new Exception("unexpected template");}
 }
 static void SessionFlow(){
    if(stage==1){
      // Simulate returning from a completed chapter with genuine board save data.
      GameState.SaveBranchFlag("caseB/caseClosed");GameState.SaveBranchFlag("caseB/commission");
      GameState.SaveBranchFlag("caseB/note/commission/0");GameState.SetInt("CheeseCount",17);
      Verify(SaveService.Save(),"could not save");archive=File.ReadAllText(scratch);
      for(int i=0;i<4;i++){Verify(SaveService.Load() && LinearCase.Done("caseClosed") && GameState.GetInt("CheeseCount")==17,"repeat restore");}
      var p=Object.FindObjectOfType<PauseMenu>();Call(p,"ReturnToMenu");Next(2);return;
    }
    if(stage==2 || stage==4){
      if(SceneManager.GetActiveScene().name!="StartMenu")return;
      var menu=Object.FindObjectOfType<StartMenuController>();if(!menu)return;
      Verify(!LinearCase.Active && Object.FindObjectsOfType<BookController>().Length==0,"previous scene survived menu transition");
      if(stage==2){Call(menu,"OnContinue");Next(3);}else{Call(menu,"OnStart");var confirm=(GameObject)Read(menu,"_confirmRoot");Verify(confirm.activeInHierarchy,"destructive new game omitted confirmation");Call(menu,"ConfirmNewGame");Next(5);}
      return;
    }
    if(SceneManager.GetActiveScene().name!="Mechanics_Code" || !LinearCase.Active)return;
    Verify(Object.FindObjectsOfType<LinearCase>().Length==1 && Object.FindObjectsOfType<BookController>().Length==1,"duplicate/missing scene controllers");
    if(stage==3){Verify(LinearCase.Done("caseClosed") && GameState.GetInt("CheeseCount")==17,"Continue lost archive or money");Log("PASS continue and repeated restoration");Call(Object.FindObjectOfType<PauseMenu>(),"ReturnToMenu");Next(4);return;}
    if(stage==5){Verify(!LinearCase.Done("caseClosed") && !LinearCase.Done("commission") && !MiniGameHost.IsSubmitted("Q01") && GameState.GetInt("CheeseCount")!=17,"new game inherited closed case, board or money");
      Verify(!GameEvents.NotebookOpen && !GameEvents.Paused && !GameEvents.DialogueActive,"old modal survived");
      var b=Object.FindObjectOfType<BookController>();b.OpenLinearJournal();Verify(b.boolPanel.activeInHierarchy && !b.entry_D01.activeSelf,"new journal showed old commission");b.close.onClick.Invoke();
      File.WriteAllText(scratch,archive);Verify(SaveService.Load() && b.entry_D01.activeSelf && GameState.GetInt("CheeseCount")==17,"restore existing journal after fresh save");
      Log("PASS menu → confirmed new game, clean journal and closed-save reread");End(errors>0?1:0);}
 }
}
#endif
