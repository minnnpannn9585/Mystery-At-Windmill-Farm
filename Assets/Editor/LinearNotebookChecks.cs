using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EggRescue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Exercises the real notebook in the instantiated Mechanics_Code scene. The fifth spread
// is intentionally hidden until an observation has been filed, including on imported saves.
internal static class LinearNotebookChecks
{
    static readonly string[] Sheep = {"windowTracks", "eggBoard", "greyFeather", "pitHoof", "mudFeather", "bootsHeard"};
    static readonly string[] Testimony = {"daisyGuess", "cuihuaFeather", "pigeonTalk", "sheepStep", "daisyAdmits"};
    static readonly HashSet<string> blocked = new HashSet<string>();
    static readonly HashSet<string> audited = new HashSet<string>();
    static readonly HashSet<string> required = new HashSet<string>(new[] {"start", "commission", "chicksMonster", "stoneSketch", "chicksConfess", "eggBoard", "windowTracks", "greyFeather", "pitHoof", "sheepStep", "mudFeather", "bootsHeard", "daisyGuess", "cuihuaFeather", "pigeonTalk", "daisyAdmits", "catTasks", "caseTold", "fishGiven", "paidFrog", "rewind", "partial rewind", "restored", "legacy", "legacy reload"});
    static readonly BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static int checks, phase;
    static BookController fadingBook;
    static CanvasGroup freshInk;
    static float fadeBegan;
    static bool renderedInk;
    static readonly HashSet<string> pointerHits = new HashSet<string>();
    static readonly HashSet<string> nullDeviceClicks = new HashSet<string>();

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Original notebook: " + detail);
        checks++;
    }

    internal static BookController Book()
    {
        var books = UnityEngine.Object.FindObjectsOfType<BookController>(true).Where(b => b.isActiveAndEnabled).ToArray();
        Check(books.Length == 1, "expected one enabled BookController, found " + books.Length);
        var b = books[0];
        Check(b.boolPanel && b.boolPanel.transform == b.transform.Find("book"), "original bound book panel missing");
        Check(b.boolPanel.TryGetComponent<Image>(out var paper) && paper.sprite && paper.sprite.name == "book", "original paper artwork lost");
        Check(b.open && b.close && b.close.transform.IsChildOf(b.boolPanel.transform), "original buttons disconnected");
        Check(b.pageContents != null && b.pageContents.Length == 5, "expected five original-panel spreads");
        for (int i = 0; i < 5; i++)
            Check(b.pageContents[i] && b.pageContents[i].transform == b.boolPanel.transform.Find("page"+(i+1)), "page order or parent changed at " + (i+1));
        return b;
    }

    internal static void Blocked(string overlay)
    {
        if (!blocked.Add(overlay)) return;
        var b = Book();
        Check(!b.boolPanel.activeInHierarchy && LinearCase.Busy, "precondition for " + overlay);
        LinearCase.ShowNotebook();
        if (b.open.isActiveAndEnabled && b.open.IsInteractable()) b.open.onClick.Invoke();
        Check(!b.boolPanel.activeInHierarchy && LinearCase.Busy, "native book opened over " + overlay);
    }

    static BookController Open(bool viaIcon = false)
    {
        var b = Book();
        Check(!GameEvents.NotebookOpen && !LinearCase.Busy, "attempted to open during another modal");
        if (viaIcon) Press(b.open, "native notebook icon"); else LinearCase.ShowNotebook();
        Check(b.boolPanel.activeInHierarchy && GameEvents.NotebookOpen && LinearCase.Busy, "failed to open the original panel and lock movement");
        return b;
    }

    static void Close(BookController b)
    {
        Press(b.close, "original close button");
        Check(!b.boolPanel.activeInHierarchy && !GameEvents.NotebookOpen && !LinearCase.Busy, "closing notebook failed to release movement");
    }

    static int VisiblePage(BookController b)
    {
        var pages = b.pageContents.Where(p => p && p.activeInHierarchy).ToArray();
        Check(pages.Length == 1, "an open spread must have exactly one visible page, found " + pages.Length);
        return Array.IndexOf(b.pageContents, pages[0]);
    }

    static string VisibleText(GameObject scope)
    {
        return string.Join("\n", scope.GetComponentsInChildren<Text>().Where(t => t.isActiveAndEnabled).Select(t => t.text)
            .Concat(scope.GetComponentsInChildren<TMP_Text>().Where(t => t.isActiveAndEnabled).Select(t => t.text)));
    }

    static void Press(Button button, string description)
    {
        Check(button && button.isActiveAndEnabled && button.IsInteractable(), "could not press " + description);
        button.onClick.Invoke();
    }

    // Synthesize a screen-space click for both new-tab directions. A callback alone
    // would miss a tab covered by a page image or a competing graphics raycaster.
    static void PressTab(Button button,int from,int to)
    {
        string label="page " + (from+1) + " to " + (to+1);
        if (!((from==0 && to==4) || (from==4 && to==0)) || pointerHits.Contains(label) || nullDeviceClicks.Contains(label)) { Press(button,label); return; }
        Check(button && button.isActiveAndEnabled && button.IsInteractable(),"tab unavailable: "+label);
        Canvas.ForceUpdateCanvases();
        var canvas=button.GetComponentInParent<Canvas>().rootCanvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var rt=button.transform as RectTransform; var r=rt.rect;
        var ev=EventSystem.current; Check(ev,"no UI event system");
        var point=new PointerEventData(ev){button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>(); string top="outside screen";
        foreach (float x in new[]{.5f,.25f,.75f,.12f,.88f}) foreach(float y in new[]{.5f,.25f,.75f,.12f,.88f})
        {
            point.position=RectTransformUtility.WorldToScreenPoint(camera,rt.TransformPoint(r.min+Vector2.Scale(r.size,new Vector2(x,y))));
            if(point.position.x<0 || point.position.x>=Screen.width || point.position.y<0 || point.position.y>=Screen.height)continue;
            hits.Clear(); ev.RaycastAll(point,hits);
            if(hits.Count==0) { top="no hits"; continue; }
            top=hits[0].gameObject.name;
            if(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=button.gameObject)continue;
            ExecuteEvents.Execute(button.gameObject,point,ExecuteEvents.pointerClickHandler);
            pointerHits.Add(label);return;
        }
        int drawn=canvas.GetComponentsInChildren<Graphic>().Count(g=>g.depth>=0);
        var corners=new Vector3[4];rt.GetWorldCorners(corners);
        var bounds=string.Join("..",new[]{corners[0],corners[2]}.Select(c=>RectTransformUtility.WorldToScreenPoint(camera,c).ToString()));
        string diagnostic="screen pointer could not reach " + label + " at " + Screen.width + "x" + Screen.height + " (button bounds "+bounds+", last pointer "+point.position+", top hit: " + top + ", drawn graphics: "+drawn+")";
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null && drawn==0)
        {
            Debug.Log("[LinearNotebook] Null graphics device has no rendered UI hit surfaces; invoking button listener for "+label+".");
            nullDeviceClicks.Add(label);Press(button,label);return;
        }
        Check(false,diagnostic);
    }

    static Button Tab(BookController b, int from, int to)
    {
        var field = typeof(BookController).GetField("page"+(from+1)+"TabBtns", Instance);
        var tabs = field != null ? field.GetValue(b) as Button[] : null;
        if (tabs != null && to < tabs.Length && tabs[to]) return tabs[to];
        // The additional ear may be constructed during play; look for its bound Button.
        return b.pageContents[from].GetComponentsInChildren<Button>(true).FirstOrDefault(t =>
            t.name.IndexOf("Tab", StringComparison.OrdinalIgnoreCase) >= 0 && t.name.EndsWith((to+1).ToString(), StringComparison.Ordinal));
    }

    static void Turn(BookController b, int to)
    {
        int from = VisiblePage(b);
        if (from == to) return;
        PressTab(Tab(b,from,to),from,to);
        Check(VisiblePage(b) == to, "tab selected a different page");
    }

    static void Tour(BookController b, bool hasFifth, bool everyPair)
    {
        int n = hasFifth ? 5 : 4;
        for (int i = 0; i<n; i++)
        {
            Turn(b, i);
            if (!hasFifth)
            {
                var t = Tab(b, i, 4);
                Check(!t || !t.gameObject.activeInHierarchy, "visible fifth tab before recording evidence on page " + (i+1));
            }
            if (everyPair) for (int to=0;to<n;to++) { Turn(b, to); Turn(b, i); }
        }
    }

    static void Entry(BookController book, GameObject entry, string originalPage, bool visible)
    {
        var page = book.boolPanel.transform.Find(originalPage);
        Check(entry && page && entry.transform.IsChildOf(page), "serialized clue no longer belongs to original " + originalPage);
        Check(entry.activeSelf == visible, originalPage + "/" + entry.name + " should be " + (visible ? "recorded" : "hidden"));
    }

    static GameObject Child(Transform parent, string name)
    {
        return parent.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).Select(t => t.gameObject).SingleOrDefault();
    }

    static void SheepEvidence(BookController b)
    {
        Turn(b, 4);
        foreach (var id in Sheep)
        {
            bool acquired = LinearCase.Done("note/" + id + "/0");
            var e = Child(b.pageContents[4].transform, "Entry_" + id);
            Check((e && e.activeInHierarchy) == acquired, "new page revealed or lost " + id);
            if (!acquired) continue;
            Check(e.GetComponentsInChildren<Image>().Any(im=>im.isActiveAndEnabled && im.sprite), "missing evidence drawing for " + id);
            Check(!string.IsNullOrWhiteSpace(VisibleText(e)), "missing handwritten entry for " + id);
        }
    }

    static void ReadSlip(BookController b,GameObject cover,string marker)
    {
        Check(cover,"missing readable drawing or receipt");
        Press(cover.GetComponent<Button>(),"open observation or receipt details");
        var slip=Child(b.boolPanel.transform,"CaseReadingSlip");
        var lines=Child(slip.transform,"FieldNotes").GetComponent<Text>();
        var advance=Child(slip.transform,"NextNote").GetComponent<Button>();
        var pages=new List<string>();
        for (int i=0;i<48;i++)
        {
            Check(slip.activeInHierarchy && lines.isActiveAndEnabled && !string.IsNullOrWhiteSpace(lines.text),"empty reading slip");
            if(pages.Contains(lines.text))break;
            pages.Add(lines.text);
            if(!advance.isActiveAndEnabled)break;
            Press(advance,"next written note");
        }
        Check(string.Join("",pages).Contains(marker),"saved original statement missing from reading slip: "+marker);
        Press(Child(slip.transform,"Fold").GetComponent<Button>(),"fold reading slip");
        Check(!slip.activeInHierarchy && b.boolPanel.activeInHierarchy && GameEvents.NotebookOpen,"closing detail also closed book or left detail visible");
    }

    static Button Tracking(BookController b)
    {
        var go = Child(b.pageContents[2].transform, "CaseTrackSwitch");
        return go ? go.GetComponentInChildren<Button>(true) : null;
    }

    static string Objective()
    {
        string objective=LinearCase.CurrentGoal;
        var hud=UnityEngine.Object.FindObjectsOfType<TMP_Text>(true).SingleOrDefault(t=>t.name=="Goal" && t.transform.parent && t.transform.parent.name=="CurrentObjective");
        Check(hud && hud.text==objective,"visible HUD content disagrees with the selected task");
        return objective;
    }

    static void CheckTracks(BookController b)
    {
        Turn(b, 2);
        var button = Tracking(b);
        string porch = Objective();
        Check(!GameState.GetBool("LinearFishTrack") && !string.IsNullOrWhiteSpace(porch), "did not start on the porch task");
        var flags = new HashSet<string>(GameState.BranchFlagKeys);
        int balance = GameState.GetInt("CheeseCount");
        Press(button, "track the missing item");
        string pond = Objective();
        Check(GameState.GetBool("LinearFishTrack") && !string.IsNullOrWhiteSpace(pond) && porch!=pond, "switch did not update the active objective");
        Close(b);
        Check(SaveService.Load() && GameState.GetBool("LinearFishTrack") && Objective()==pond, "loading forgot the selected task");
        b=Open(); Turn(b, 2);
        Press(Tracking(b), "restore porch tracking");
        Check(!GameState.GetBool("LinearFishTrack") && Objective()==porch && flags.SetEquals(GameState.BranchFlagKeys) && GameState.GetInt("CheeseCount")==balance,
            "switching the tracker changed evidence, money or outstanding tasks");
    }

    internal static void Milestone(string id)
    {
        if (!required.Contains(id)) return;
        audited.Add(id);
        var b=Open(id=="start");
        bool hasFifth=Sheep.Any(k=>LinearCase.Done("note/"+k+"/0"));
        if(id=="eggBoard")
        {
            var unread=Tab(b,VisiblePage(b),4);
            Check(unread && unread.transform.Find("Dot") && unread.transform.Find("Dot").gameObject.activeInHierarchy,"first sheep evidence did not mark its bookmark as unread");
        }
        if (id=="start" || id=="chicksConfess" || id=="legacy" || id=="eggBoard") Tour(b,hasFifth,id=="eggBoard");
        if (id=="start" || id=="chicksConfess" || id=="legacy") Check(!hasFifth,"fixture accidentally granted a sheep observation");
        if (hasFifth)
        {
            SheepEvidence(b);
            foreach(var fact in Testimony)
            {
                var entry=Child(b.pageContents[4].transform,"Entry_"+fact);
                Check((entry && entry.activeInHierarchy)==LinearCase.Done("note/"+fact+"/0"),"testimony shown before witness was actually heard: "+fact);
            }
            foreach(var pair in new[]{new[]{"windowTracks","greyFeather"},new[]{"pitHoof","mudFeather"}})
            {
                var link=Child(b.pageContents[4].transform,"Link_"+pair[0]+"_"+pair[1]);
                Check(link && link.activeInHierarchy==pair.All(f=>LinearCase.Done("note/"+f+"/0")),"unearned or missing connection between "+string.Join("/",pair));
            }
            if(id=="eggBoard") Check(!Tab(b,4,4).transform.Find("Dot").gameObject.activeSelf,"read sheep spread retained its unread dot");
            if(id=="pigeonTalk") ReadSlip(b,Child(b.pageContents[4].transform,"Entry_pigeonTalk"),"美黑");
        }
        if (id=="partial rewind") Check(hasFifth && Sheep.Count(k=>LinearCase.Done("note/"+k+"/0"))==1 && LinearCase.Done("eggBoard"),"failed to restore the single-entry spread");
        if (id=="start" || id=="commission") Entry(b,b.entry_D01,"page1",id=="commission");
        if (id=="start" || id=="chicksMonster")
        {
            Entry(b,b.entry_E01,"page1",false); Entry(b,b.entry_E02,"page1",id!="start"); Entry(b,b.entry_D02,"page1",id!="start");
        }
        if (id=="stoneSketch")
        {
            Turn(b, 2); Entry(b,b.entry_E10,"page3",true);
            var front=Child(b.entry_E10.transform,"SketchFront"); var back=Child(b.entry_E10.transform,"SketchBack");
            Check(front && front.activeInHierarchy && back && back.activeInHierarchy && front.transform.Find("PaintedHeart") && back.transform.Find("CrookedGrin"), "original E10 spread lost either stone face");
        }
        if (id=="catTasks") CheckTracks(b);
        if (id=="rewind")
        {
            Entry(b,b.entry_E17,"page3",false); Entry(b,b.entry_E18,"page3",false);
            Entry(b,b.entry_E15,"page3",true); Entry(b,b.entry_E28,"page3",true); Entry(b,b.entry_E14,"page3",false);
        }
        if (id=="start" || id=="caseTold" || id=="fishGiven")
        {
            Turn(b, 2); var track=Tracking(b); Check(!track || !track.gameObject.activeInHierarchy || !track.IsInteractable(), "tracker offered a completed/unavailable branch");
        }
        if (id=="paidFrog" || id=="legacy" || id=="legacy reload")
        {
            Turn(b, 3); string text=VisibleText(b.pageContents[3]);
            string marker=id=="paidFrog"?"池塘边":GameLocale.Line("主人这几天常趴窗看鸡舍方向——看完又不进去。");
            Check(text.Contains(marker), "missing saved mouse intel on the fourth original spread: "+text);
            if (id.StartsWith("legacy",StringComparison.Ordinal))
            {
                Check(text.IndexOf(marker,StringComparison.Ordinal)==text.LastIndexOf(marker,StringComparison.Ordinal),"legacy receipt duplicated");
                Entry(b,b.entry_E06,"page2",true);Check(b.mod_E06_done && !b.mod_E06_done.activeSelf,"skipped ladder placement got a completion mark");
            }
            string row=id=="paidFrog"?"Receipt_paidFrog":"Receipt_Mouse_CheapSold_08";
            ReadSlip(b,Child(b.pageContents[3].transform,row),id=="paidFrog"?"顶多排第七":marker);
            if(id.StartsWith("legacy",StringComparison.Ordinal))
            {
                var page=b.pageContents[3]; var flip=Child(page.transform,"CaseLedgerFolio").GetComponent<Button>();
                Func<HashSet<string>> visibleRows=()=>new HashSet<string>(page.GetComponentsInChildren<Button>().Where(t=>t.name.StartsWith("Receipt_",StringComparison.Ordinal)).Select(t=>t.name));
                var first=visibleRows(); Press(flip,"second receipt sheet"); var second=visibleRows();
                Check(second.Count>0 && !second.Overlaps(first) && first.Count+second.Count==18,"ledger pagination lost or duplicated an old receipt");
                Press(flip,"return to first receipt sheet");Check(visibleRows().SetEquals(first),"could not revisit the first receipt sheet");
            }
        }
        Close(b);
        Debug.Log("[LinearNotebook] PASS " + id + " ("+checks+" assertions to date)");
    }

    internal static void WatchFirstInk()
    {
        fadingBook=Open();Turn(fadingBook,4);
        freshInk=Child(fadingBook.pageContents[4].transform,"Entry_eggBoard").GetComponent<CanvasGroup>();
        Check(freshInk && freshInk.isActiveAndEnabled,"first new observation lacks the original ink-reveal group");
        fadeBegan=Time.time;
    }

    internal static bool WaitingForInk()
    {
        if(!fadingBook)return false;
        if(Time.time-fadeBegan<1.65f)return true;
        Check(freshInk && freshInk.gameObject.activeInHierarchy && freshInk.alpha>.99f,"first observation stayed transparent after the original reveal animation");
        renderedInk=true;Close(fadingBook); fadingBook=null;freshInk=null;return true;
    }

    internal static bool Finish(string scratch)
    {
        if (phase==0)
        {
            Check(SaveService.Path==scratch,"fixture storage not isolated");
            SaveService.TestPath=scratch+".legacy-notebook";
            var vars=new List<string>{"\"DogStatus\":4","\"E06_ViewNeedLadder\":true","\"E06_LadderBorrowed\":true"};
            for(int i=1;i<=10;i++) vars.Add("\"Mouse_CheapSold_"+i.ToString("D2")+"\":true");
            for(int i=1;i<=8;i++) vars.Add("\"Mouse_PremiumSold_"+i.ToString("D2")+"\":true");
            File.WriteAllText(SaveService.TestPath,"{\"variables\":{"+string.Join(",",vars)+"}}");
            Check(SaveService.Load() && LinearCase.Done("bridgeStep") && !LinearCase.Done("note/windowTracks/0"), "failed to import red-house checkpoint");
            phase++;return false;
        }
        if (phase==1)
        {
            Milestone("legacy"); Check(SaveService.Save() && SaveService.Load(),"legacy save reload failed"); phase++;return false;
        }
        if (phase==2)
        {
            Milestone("legacy reload"); SaveService.TestPath=scratch; Check(SaveService.Load() && LinearCase.Done("paidFrog"),"failed to restore paid checkpoint");phase++;return false;
        }
        Milestone("restored");
        Check(renderedInk, "original ink animation never verified");
        Check(pointerHits.Count+nullDeviceClicks.Count==2, "fifth-tab bidirectional check omitted");
        Check(required.IsSubsetOf(audited),"skipped notebook checkpoints: "+string.Join(",",required.Except(audited)));
        Check(blocked.SetEquals(new[]{"dialogue","board","comic","choice"}),"skipped a modal lock test: "+string.Join(",",blocked));
        Debug.Log("[LinearNotebook] PASS all "+audited.Count+" milestones, "+blocked.Count+" modal exclusions and "+checks+" assertions; coordinate clicks="+pointerHits.Count+", Null-device fallback clicks="+nullDeviceClicks.Count+".");return true;
    }
}
