using System;
using System.IO;
using System.Linq;
using EggRescue;
using UnityEditor;
using UnityEngine;

public static class LinearSaveChecks
{
    static void Check(bool ok,string label) { if(!ok)throw new Exception(label);Debug.Log("[LinearSave] PASS "+label); }
    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use a disposable batch-mode editor.");
        string dir=Path.Combine(Path.GetTempPath(),"windmill-legacy-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        SaveService.TestPath=Path.Combine(dir,"fixture.json");
        try
        {
            var illustrations=Resources.Load<CaseIllustrations>("CaseIllustrations");
            Check(illustrations!=null && illustrations.sheep.Length==6 && illustrations.original.Length>=10 &&
                illustrations.sheep.Concat(illustrations.original).All(e=>e.Resolve()!=null),"six replaceable new illustrations and original references resolve");
            File.WriteAllText(SaveService.Path,"{\"variables\":{\"ChickStatus\":3,\"E10_ViewWhiteStone\":true,\"CheeseCount\":9}}");
            Check(SaveService.Load() && LinearCase.Done("chicksConfess") && !LinearCase.Done("windowTracks") && !LinearCase.Done("dogTrail"),"pre-bridge confession resumes at window");
            string original="{\"variables\":{\"DogStatus\":4,\"E13_ViewDoorBlocked\":true,\"Mouse_MintFishPaid\":true,\"BlackCat_MintFishPending\":true,\"BlackCat_CaseLineBootSaid\":true,\"CheeseCount\":11,\"Mouse_CheapSold_08\":true},\"player\":{\"x\":-2,\"y\":1,\"z\":20}}";
            File.WriteAllText(SaveService.Path,original);
            Check(SaveService.Load() && LinearCase.Done("bridgeStep") && LinearCase.Done("paidFrog") && !LinearCase.Done("fishGiven") && LinearCase.Done("bootsTold") && !LinearCase.Done("bucketTold"),"red-house save keeps rounds, receipts and unfinished presentation");
            Check(!LinearCase.Done("note/mudFeather/0") && !LinearCase.Done("note/bootsHeard/0"),"skipped sheep investigation creates no evidence");
            Check(GameState.GetInt("CheeseCount")==11 && GameState.GetBool("Mouse_CheapSold_08") && SaveService.HasPose && SaveService.PosePosition.z==20,"legacy balance, old receipt and pose preserved");
            Check(SaveService.Save() && SaveService.Load() && LinearCase.Done("paidFrog") && !LinearCase.Done("bucketTold"),"migrated file reloads");
            Check(SaveService.WriteNewGame() && SaveService.Load() && !LinearCase.Done("bridgeStep") && !GameState.GetBool("Mouse_CheapSold_08") && GameState.GetInt("CheeseCount")==0,"new game clears archive and all case progress");
            Check(File.Exists(SaveService.Path+".pre-linear"),"original save backed up before migration");
        }
        finally { SaveService.TestPath=null; Directory.Delete(dir,true); }
    }
}
