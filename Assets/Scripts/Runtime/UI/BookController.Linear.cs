using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using EggRescue.MiniGame;

namespace EggRescue
{
    // The notebook is a view of the save. Opening it or turning a page never awards a fact.
    public sealed partial class BookController
    {
        // First token is the evidence on the original spread. Further tokens are later
        // annotations a reader can inspect on that same drawing.
        static readonly Dictionary<string,string[]> RecordFacts = new Dictionary<string,string[]> {
            {"D01",new[]{"commission","chicksMeet","henSketch","caseClosed","snailEnd"}},
            {"E01",new[]{"chickCharcoal"}},{"E02",new[]{"chickDown"}},{"D02",new[]{"chickEaves"}},
            {"D03",new[]{"chicksMonster","chicksConfess"}},{"FROG_IMAGE",new[]{"frogMeet"}},
            {"E12",new[]{"greenSeen","fishTaken"}},{"D04",new[]{"frogWords"}},{"D05",new[]{"frogWords","caseTold"}},
            {"D06",new[]{"frogWords","stoneSketch"}},{"E23",new[]{"pondPrint","bucketFound","caseTold"}},
            {"E25",new string[0]},{"E04",new[]{"dogWitness","ladderBorrow"}},
            {"D07",new[]{"dogWitness","stoneSketch","dogTrail"}},{"D08",new[]{"henRemedy","chickRemedy","mouseRemedy","waterTaken"}},
            {"E06",new[]{"wallInspect","ladderBorrow"}},{"E07",new[]{"napSpot","nestBlackFur","catNap"}},
            {"E08",new[]{"burnSpot","crowBurn","catNap"}},{"E09",new[]{"nestPrint"}},
            {"E27",new[]{"roofGlint"}},{"E34",new[]{"nestBead","crowBurn"}},
            {"E10",new[]{"stoneSketch","henSketch","chicksConfess"}},{"D09",new[]{"chicksConfess"}},
            {"E13",new[]{"doorTried","dogTrail","windowOpen"}},{"E14",new[]{"catDoor","comicDone"}},
            {"E15",new[]{"catBowl"}},{"E16",new[]{"catFur","nestBlackFur","catNap"}},
            {"E28",new[]{"catMarks"}},{"E17",new[]{"bucketFound","bucketTold","caseTold"}},
            {"E18",new[]{"bootsFound","bootsTold","caseTold"}},
            {"D12",new[]{"catTasks","fishTaken","fishGiven","caseTold"}},
            {"D13",new[]{"greenSeen","fishTaken","fishGiven"}},{"D14",new[]{"paidFrog"}},
            {"D18",new[]{"windowOpen","comicDone","caseClosed"}}
        };
        static readonly string[][] MarginFacts = {
            new[]{"chicksMeet","henSketch","caseClosed","snailEnd"},
            new[]{"waterTaken","ladderBorrow","crowBurn","nestBlackFur","catNap","dogTrail"},
            new[]{"dogTrail","catTasks","bucketTold","bootsTold","caseTold","fishTaken","fishGiven","windowOpen","comicDone","caseClosed"}
        };
        static readonly Dictionary<string,string> MappedOldReceipt = new Dictionary<string,string> {
            {"Mouse_CheapSold_07","mouseRemedy"},{"Mouse_CheapSold_09","mouseChicks"},
            {"Mouse_PremiumSold_02","mouseLaunch"},{"Mouse_PremiumSold_04","mouseBoots"}
        };

        readonly Dictionary<string,CaseAction> _linearActions = new Dictionary<string,CaseAction>();
        readonly Dictionary<string,GameObject> _sheepEntries = new Dictionary<string,GameObject>();
        readonly List<Transform> _sheepLinks = new List<Transform>();
        readonly HashSet<string> _ledgerKnown = new HashSet<string>();
        readonly HashSet<string> _linearNotes = new HashSet<string>();
        Text[] _margins = new Text[3];
        Text _track, _stamp, _ledgerFlip;
        GameObject _frogStoneStrike, _frogStoneNote;
        Font _notebookFont;
        RectTransform _detail;
        Text _detailHeader, _detailText, _detailNext;
        List<string> _detailPages;
        int _detailPage, _ledgerPage;
        string _ledgerSignature;
        bool _linearReady, _linearSheepVisible;
        static readonly Color InkBlue = new Color32(40,96,124,255);

        public void OpenLinearJournal() { if (_linearReady && !LinearCase.Busy) OnOpenClick(); }
        void SwitchToPage(int page) { GoToPage(page); }

        void InstallLinearJournal()
        {
            if (_linearReady || boolPanel == null) return;
            InstallSheepPage();
            foreach (var a in LinearCase.CurrentActions) _linearActions[a.id]=a;
            _notebookFont=entry_D01.GetComponentInChildren<Text>(true).font;
            InstallStoneFaces();
            // These original author-drawn corrections were present, but unassigned, in the prefab.
            _frogStoneStrike=pageContents[0].transform.Find("hua01")?.gameObject;
            _frogStoneNote=pageContents[0].transform.Find("text8")?.gameObject;
            EnsureRevision(ref mod_D03_strike,ref mod_D03_note,entry_D03,-129,-1,210,-105,-66,"小鸡们编的");
            EnsureRevision(ref mod_D07_strike,ref mod_D07_note,entry_D07,-414,79,200,-385,-7,"乌鸦叼的是石头");
            SetFirstText(entry_E15,"碗上画着爪印\n碗底还有食渣");
            SetFirstText(entry_D12,"昨晚谁来过红屋？\n猫还托我找一件东西\n闻起来像揉碎的草叶");
            SetFirstText(entry_D18,"黑猫把二层窗推开了\n真得从这儿进去？");
            SetFirstText(mod_E13_note,"门仍锁着\n从二层窗进");
            for (int i=0;i<3;i++)
            {
                var sources=MarginFacts[i];
                _margins[i]=InkButton(pageContents[i].transform,"CaseMargin"+(i+1),-311,-319,288,45,24,"翻看补记　↗",
                    ()=>ShowDetail("现场补记",SnapshotLines(sources)));
            }
            _track=InkButton(pageContents[2].transform,"CaseTrackSwitch",301,-312,535,56,24,"",LinearCase.ToggleTracking);
            _stamp=JournalText(pageContents[0].transform,"CaseClosedStamp",-530,206,164,57,34,"已回窝",new Color32(152,56,43,245));
            _stamp.transform.localRotation=Quaternion.Euler(0,0,-12);
            _stamp.fontStyle=FontStyle.Bold;
            // An uneven ink border keeps the closing stamp readable on the hen drawing.
            for(int edge=0;edge<4;edge++)
            {
                bool vertical=edge>=2;
                var r=JournalRect(_stamp.transform,"SealEdge"+edge,vertical?(edge==2?-68:68):0,
                    vertical?0:(edge==0?-22:22),vertical?2:139,vertical?47:3);
                var im=r.gameObject.AddComponent<Image>();im.color=_stamp.color;im.raycastTarget=false;
            }
            // Keep both the drawing and the text as original hit areas. The serialized
            // entry groups themselves sit at the book's centre with unrelated tiny bounds.
            foreach (var e in _entries)
            {
                if (e.Value.Go==null || !RecordFacts.TryGetValue(e.Key,out var facts) || facts.Length==0) continue;
                HookPaper(e.Value.Go,()=>ShowDetail("观察记录",SnapshotLines(facts)));
            }
            var page5=boolPanel.transform.Find("page5");
            if (page5!=null) foreach(var t in page5.GetComponentsInChildren<Transform>(true))
            {
                if(t.name.StartsWith("Entry_",StringComparison.Ordinal))
                {
                    var k=t.name.Substring(6);
                    _sheepEntries[k]=t.gameObject;
                    t.gameObject.SetActive(false);
                    HookPaper(t.gameObject,()=>ShowDetail("窗下与白粉坑",SnapshotLines(new[]{ k })));
                }
                else if(t.name.StartsWith("Link_",StringComparison.Ordinal)) _sheepLinks.Add(t);
            }
            _ledgerFlip=InkButton(pageContents[3].transform,"CaseLedgerFolio",318,-314,337,44,23,"",()=>{
                _ledgerPage++; RefreshLedger(true);
            });
            _linearReady=true;
        }

        public void RefreshLinearJournal(bool restored=false)
        {
            if (!_linearReady || !LinearCase.Active) return;
            if (restored) { CloseLinearDetail(); _pending.Clear(); _anims.Clear(); _ledgerPage=0; }
            _linearNotes.Clear();
            foreach(var a in _linearActions.Values)
                if(a.notes!=null) for(int i=0;i<a.notes.Length;i++)
                    if(LinearCase.Done("note/"+a.id+"/"+i)) { _linearNotes.Add(a.id);break; }
            foreach(var e in _entries)
            {
                if(e.Value.Go==null)continue;
                bool seen=EntryRecorded(e.Key);
                bool newly=seen && !IsUnlocked(e.Key);
                _unlocked[e.Key]=seen;
                SyncDrawing(e.Key,e.Value.Go,seen,newly,restored);
            }
            foreach (var l in _links)
            {
                bool visible=IsUnlocked(l.A) && IsUnlocked(l.B);
                if(l.Go!=null) l.Go.SetActive(visible);
                if(l.Gos!=null) SetGos(l.Gos,visible);
            }
            SetMark(_frogStoneStrike,IsUnlocked("D06") && Known("stoneSketch"));
            SetMark(_frogStoneNote,IsUnlocked("D06") && Known("stoneSketch"));
            SetMark(mod_D03_strike,IsUnlocked("D03") && Known("chicksConfess")); SetMark(mod_D03_note,IsUnlocked("D03") && Known("chicksConfess"));
            SetMark(mod_D07_strike,IsUnlocked("D07") && Known("stoneSketch")); SetMark(mod_D07_note,IsUnlocked("D07") && Known("stoneSketch"));
            SetMark(mod_E04_borrowed,IsUnlocked("E04") && Known("ladderBorrow")); SetMark(mod_E04_ladderPic,IsUnlocked("E04") && Known("ladderBorrow"));
            SetMark(mod_E06_done,IsUnlocked("E06") && LinearCase.Done("ladderSet") && !LinearCase.Done("imported/ladderSetSkipped") && (Known("ladderBorrow") || GameState.GetBool("E06_LadderPlaced")));
            SetMark(mod_D08_got,IsUnlocked("D08") && Known("waterTaken"));
            SetMark(mod_E08_glassNote,IsUnlocked("E08") && (Known("crowBurn") || GameState.GetBool("Crow_GlassBeadAsked")));
            SetMark(mod_D12_got,IsUnlocked("D12") && Known("fishTaken")); SetMark(mod_D12_fishPic,IsUnlocked("D12") && Known("fishTaken"));
            SetFirstText(entry_D13,Known("fishTaken")?"绿垫原来是布鱼\n带着一股薄荷味":"这块绿垫子……\n和猫说的甜草味一样？");
            SetMark(mod_E13_strike,IsUnlocked("E13") && Known("windowOpen")); SetMark(mod_E13_note,IsUnlocked("E13") && Known("windowOpen"));

            _linearSheepVisible=false;
            foreach(var e in _sheepEntries)
            {
                bool show=Known(e.Key);
                _linearSheepVisible|=show;
                SyncDrawing("sheep/"+e.Key,e.Value,show,show && !e.Value.activeSelf,restored);
            }
            foreach(var t in _sheepLinks)
            {
                string[] ids=t.name.Split('_');
                SetMark(t.gameObject,ids.Length==3 && Known(ids[1]) && Known(ids[2]));
            }
            foreach(var tab in sheepTabs) if(tab!=null)tab.gameObject.SetActive(_linearSheepVisible);
            if(!_linearSheepVisible && _page==5) { _page=1;HidePages();ShowPage(); }
            for(int i=0;i<_margins.Length;i++) _margins[i].gameObject.SetActive(Array.Exists(MarginFacts[i],Known));
            _stamp.gameObject.SetActive(Known("caseClosed"));
            _track.gameObject.SetActive(LinearCase.DualTracking);
            _track.text=LinearCase.IsFishTracked?"正在找猫的失物　 /　改查红屋":"正在查红屋案情　 /　改找失物";
            RefreshLedger(false,restored);
            UpdatePageDots();
        }

        bool EntryRecorded(string key)
        {
            switch(key)
            {
                case "FROG_IMAGE":return GameState.GetBool("Frog_FirstMeetShown") || Known("frogWords") || (LinearCase.Done("frogMeet") && !LinearCase.Done("frogWords"));
                case "E25":return GameState.GetBool("E25_ChickenFootprints"); // pond prints are distinct from the new window tracks
                case "E27":return LinearCase.Done("roofGlint") || GameState.GetBool("E27_ColorReflective");
                case "D08":return Known("henRemedy") || Known("chickRemedy") || Known("mouseRemedy");
                case "D13":return Known("catTasks") && (Known("greenSeen") || Known("fishTaken"));
                default:return RecordFacts.TryGetValue(key,out var facts) && facts.Length>0 && Known(facts[0]);
            }
        }
        bool Known(string k) {return _linearNotes.Contains(k);}
        void SyncDrawing(string key,GameObject go,bool show,bool newly,bool restored)
        {
            if(go.activeSelf!=show)go.SetActive(show);
            if(!show || restored) { _pending.Remove(key); _anims.Remove(key); GetGroup(go).alpha=show?1:0; }
            else if(newly) QueueReveal(key,go);
        }
        static void SetMark(GameObject go,bool on) { if(go!=null && go.activeSelf!=on) go.SetActive(on); }
        static void SetFirstText(GameObject go,string text)
        {
            if(go==null) return;
            var label=go.GetComponentInChildren<Text>(true);
            if(label!=null && label.text!=text)label.text=text;
        }

        List<string> SnapshotLines(string[] ids)
        {
            var lines=new List<string>();
            foreach(var k in ids)
            {
                if(!_linearActions.TryGetValue(k,out var a))continue;
                if(k=="catTasks" && Known(k) && LinearCase.DualTracking && !string.IsNullOrEmpty(LinearCase.CurrentGoal))
                    lines.Add("这会儿正在查　"+LinearCase.CurrentGoal);
                if(k=="paidFrog" && Known(k) && GameState.GetBool("Mouse_MintFishPaid"))
                {
                    // The two original eight-cheese options share one payment flag.
                    // Only the separate fallback flag proves the frog's rhyme was heard.
                    lines.Add("旧账　向鼠兄弟付过八块奶酪碎。");
                    if(GameState.GetBool("Mouse_FrogFallbackGiven"))
                        lines.Add(GameLocale.Speech("鼠哥","它在这一带顶多排第七。","　"));
                    continue;
                }
                bool old=false;
                foreach(var receipt in MappedOldReceipt) if(receipt.Value==k && GameState.GetBool(receipt.Key))
                {lines.Add("旧账　"+GameLocale.Line(_intelText[receipt.Key]));old=true;break;}
                if(old)continue;
                if(a.notes==null)
                {
                    if(k=="frogMeet" && EntryRecorded("FROG_IMAGE"))lines.Add("蛙坐在池边，肯开口了。小鸡说昨晚它也在这里。");
                    if(k=="roofGlint" && EntryRecorded("E27"))lines.Add("梁缝里闪过一点彩色反光，隔着梁看不清。");
                    continue;
                }
                for(int i=0;i<a.notes.Length;i++)
                    if(LinearCase.Done("note/"+k+"/"+i))
                    {
                        // Conditions were evaluated at the moment of discovery. Later facts
                        // must never rewrite a purchase or replace the actual reply received.
                        var line=a.notes[i];
                        while(line.StartsWith("[",StringComparison.Ordinal) && line.IndexOf(']')>=0)
                            line=line.Substring(line.IndexOf(']')+1).TrimStart();
                        if(a.price>0 && GameLocale.IsEnglish)
                        {
                            LinearCase.SplitSpeech(line,out var speaker,out var body);
                            if(speaker!=null && LocaleCatalog.NameEntries().ContainsKey(speaker))
                                line=GameLocale.Speech(speaker,body,"　");
                        }
                        if(!lines.Contains(line))lines.Add(line);
                    }
            }
            return lines;
        }
        sealed class JournalReceipt
        {
            public string id, label;
            public bool premium;
            public List<string> lines;
        }
        List<JournalReceipt> Receipts()
        {
            var rows=new List<JournalReceipt>(); var mapped=new HashSet<string>();
            foreach(var key in IntelOrder)
            {
                if(!GameState.GetBool(key))continue;
                var line=GameLocale.Line(_intelText[key]);
                if(MappedOldReceipt.TryGetValue(key,out var fact)) mapped.Add(fact);
                rows.Add(new JournalReceipt {id=key,label=(_intelTier[key]=="premium"?"5 块　":"1 块　")+line,premium=_intelTier[key]=="premium",lines=new List<string>{"旧账　"+line}});
            }
            foreach(var a in LinearCase.CurrentActions)
            {
                if(a.price<=0 || mapped.Contains(a.id) || !Known(a.id))continue;
                var lines=SnapshotLines(new[]{a.id});
                if(lines.Count==0)continue;
                var headline=lines[0];
                int sep=headline.IndexOf('　');
                if(sep>=0 && sep<11) headline=headline.Substring(sep+1);
                if(headline.Length>30)headline=headline.Substring(0,29)+"…";
                rows.Add(new JournalReceipt {id=a.id,premium=a.price>1,label=a.price+" 块　"+headline,lines=lines});
            }
            return rows;
        }
        void RefreshLedger(bool advance,bool restored=false)
        {
            var rows=Receipts();int perColumn=Mathf.Clamp(intelLeftColumnMax,1,8),perPage=perColumn*2;
            int count=Mathf.Max(1,(rows.Count+perPage-1)/perPage);
            var newIds=new HashSet<string>();
            if(!advance && !restored && _ledgerSignature!=null)
                for(int i=0;i<rows.Count;i++) if(!_ledgerKnown.Contains(rows[i].id))
                { newIds.Add(rows[i].id);_ledgerPage=i/perPage; }
            _ledgerKnown.Clear();foreach(var row in rows)_ledgerKnown.Add(row.id);
            _ledgerPage=(_ledgerPage%count+count)%count;
            string signature=_ledgerPage+"|"+string.Join("|",rows.ConvertAll(r=>r.id+"="+r.label).ToArray());
            _ledgerFlip.gameObject.SetActive(count>1);
            _ledgerFlip.text="账单　"+(_ledgerPage+1)+" / "+count+"　换一张 →";
            if(!restored && !advance && signature==_ledgerSignature)return;
            _ledgerSignature=signature;
            // Remove old objects from layout immediately. Destroy alone leaves them visible
            // until the end of the frame when the player loads a different save.
            foreach(var item in _intelSpawned)
            {
                var id="receipt/"+item.Key;
                // Preserve an unread dot when buying twice before visiting page four.
                if(!restored && !advance && _pending.ContainsKey(id))newIds.Add(item.Key);
                _pending.Remove(id);_anims.Remove(id);
                var go=item.Value;
                if(go!=null){go.SetActive(false);go.transform.SetParent(null,false);Destroy(go);}
            }
            _intelSpawned.Clear();
            for(int i=0;i<perPage;i++)
            {
                var index=perPage*_ledgerPage+i;if(index>=rows.Count)break;
                var row=rows[index];var prefab=row.premium?intelPremiumPrefab:intelCheapPrefab;
                var layout=i<perColumn?intelLayoutLeft:intelLayoutRight;
                if(prefab==null || layout==null)continue;
                var go=Instantiate(prefab,layout.transform,false);
                go.name="Receipt_"+row.id;go.SetActive(true);
                _intelSpawned[row.id]=go;
                var t=go.GetComponentInChildren<Text>(true);
                if(t!=null)t.text=row.label;
                HookPaper(go,()=>ShowDetail("情报账单",row.lines));
                if(newIds.Contains(row.id))QueueReveal("receipt/"+row.id,go);
            }
        }

        void InstallStoneFaces()
        {
            if(entry_E10==null)return;
            var original=entry_E10.transform.Find("pic1") as RectTransform;
            if(original==null)return;
            var old=original.GetComponent<Image>();
            if(old==null || old.sprite==null)return;
            // This is the original notebook's line drawing, not the rendered 3D/Q12 prop.
            // Keep the original node and draw both surfaces alongside each other in its place.
            original.gameObject.SetActive(false);
            for(int i=0;i<2;i++)
            {
                var face=JournalRect(entry_E10.transform,i==0?"SketchFront":"SketchBack",-557+i*90,258,87,90);
                var img=face.gameObject.AddComponent<Image>();img.sprite=old.sprite;img.preserveAspect=true;img.raycastTarget=false;
                StoneSketchDrawing.Draw(face,i==1,.54f);
            }
        }

        void EnsureRevision(ref GameObject strike,ref GameObject note,GameObject host,float x,float y,float width,float nx,float ny,string correction)
        {
            if(host==null)return;
            if(strike==null)
            {
                var r=JournalRect(host.transform,"CaseStrike",x,y,width,34);
                var im=r.gameObject.AddComponent<Image>();
                var sample=mod_E13_strike!=null?mod_E13_strike.GetComponent<Image>():null;
                if(sample!=null && sample.sprite!=null)im.sprite=sample.sprite;
                else {r.sizeDelta=new Vector2(width,3);im.color=new Color32(139,57,44,235);}
                im.raycastTarget=false;
                strike=r.gameObject;
            }
            if(note==null)
            {
                var t=JournalText(host.transform,"CaseCorrection",nx,ny,252,50,23,correction,InkBlue);
                t.transform.localRotation=Quaternion.Euler(0,0,5);
                note=t.gameObject;
            }
            SetMark(strike,false);SetMark(note,false);
        }

        static RectTransform JournalRect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
            r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;
        }
        Text JournalText(Transform parent,string name,float x,float y,float w,float h,int size,string text,Color color)
        {
            var r=JournalRect(parent,name,x,y,w,h);
            var t=r.gameObject.AddComponent<Text>();
            t.font=_notebookFont;t.fontSize=size;t.color=color;t.text=text;
            t.raycastTarget=false;t.alignment=TextAnchor.MiddleCenter;t.supportRichText=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        Text InkButton(Transform parent,string name,float x,float y,float w,float h,int size,string text,Action click)
        {
            var t=JournalText(parent,name,x,y,w,h,size,text,InkBlue);
            t.raycastTarget=true;
            BindInkButton(t.gameObject,t,click);
            return t;
        }
        static void BindInkButton(GameObject go,Graphic surface,Action click)
        {
            var b=go.GetComponent<Button>();
            if(b==null)b=go.AddComponent<Button>();
            b.targetGraphic=surface;b.navigation=new Navigation {mode=Navigation.Mode.None};
            b.transition=Selectable.Transition.None;
            b.onClick.AddListener(()=>click());
        }
        static void HookPaper(GameObject root,Action click)
        {
            // Let events bubble to the entry as a whole. Graphic hit tests are done on
            // its illustrated children, whose transforms retain the author's placement.
            var graphics=root.GetComponentsInChildren<Graphic>(true);
            if(graphics.Length==0)return;
            foreach(var g in graphics)
                if(g!=null && (g is Text || (g is Image && ((Image)g).sprite!=null)))g.raycastTarget=true;
            BindInkButton(root,graphics[0],click);
        }

        void ShowDetail(string title,List<string> lines)
        {
            if(lines==null || lines.Count==0 || !IsOpen())return;
            if(_detail==null)
            {
                _detail=JournalRect(boolPanel.transform,"CaseReadingSlip",0,0,1600,900);
                var shade=_detail.gameObject.AddComponent<Image>();shade.color=new Color32(48,35,26,83);
                BindInkButton(_detail.gameObject,shade,()=>CloseLinearDetail());
                var paper=JournalRect(_detail,"TapedPaper",0,8,910,628);
                var image=paper.gameObject.AddComponent<Image>();
                var sample=entry_D07!=null?entry_D07.transform.Find("pic2"):null;
                if(sample!=null)image.sprite=sample.GetComponent<Image>().sprite;
                if(image.sprite==null)image.color=new Color32(225,211,179,255);
                // Catch unlabelled clicks on the sheet; the shaded margin still closes it.
                BindInkButton(paper.gameObject,image,()=>{});
                _detailHeader=JournalText(paper,"Heading",0,134,640,57,34,"",InkBlue);
                _detailText=JournalText(paper,"FieldNotes",0,-3,652,206,28,"",new Color32(54,46,37,255));
                _detailText.alignment=TextAnchor.MiddleLeft;
                _detailNext=InkButton(paper,"NextNote",-131,-139,266,52,24,"",()=>{_detailPage=(_detailPage+1)%_detailPages.Count;ShowDetailPage();});
                InkButton(paper,"Fold",170,-139,167,52,26,"收起",()=>CloseLinearDetail());
            }
            _detailPages=new List<string>();
            // Use the actual legacy Text metrics so whole Chinese lines fit regardless
            // of fallback glyphs. Keep separate accounts and witnesses on separate slips.
            foreach(var paragraph in lines)
            {
                string rest=paragraph;
                while(rest.Length>0)
                {
                    var settings=_detailText.GetGenerationSettings(new Vector2(_detailText.rectTransform.rect.width,0));
                    int low=1,high=rest.Length;
                    while(low<high)
                    {
                        int mid=(low+high+1)/2;
                        float height=_detailText.cachedTextGeneratorForLayout.GetPreferredHeight(rest.Substring(0,mid),settings)/_detailText.pixelsPerUnit;
                        if(height<=_detailText.rectTransform.rect.height-10)low=mid;else high=mid-1;
                    }
                    _detailPages.Add(rest.Substring(0,low)); rest=rest.Substring(low);
                }
            }
            if(_detailPages.Count==0)return;
            _detailPage=0;_detailHeader.text=title;
            _detail.gameObject.SetActive(true);_detail.SetAsLastSibling();ShowDetailPage();
        }
        void ShowDetailPage()
        {
            _detailText.text=_detailPages[_detailPage];
            _detailNext.gameObject.SetActive(_detailPages.Count>1);
            _detailNext.text="下一条　"+(_detailPage+1)+" / "+_detailPages.Count;
        }
        bool CloseLinearDetail()
        {
            if(_detail==null || !_detail.gameObject.activeSelf)return false;
            _detail.gameObject.SetActive(false);return true;
        }
    }
}
