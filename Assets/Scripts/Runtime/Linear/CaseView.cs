using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue
{
    internal sealed partial class CaseView
    {
        readonly LinearCase owner;
        readonly RectTransform canvas;
        readonly TMP_FontAsset font;
        readonly RectTransform hud;
        readonly TMP_Text goal;
        RectTransform shade, paper;

        static readonly Color Ink = new Color32(49,55,43,255), Paper = new Color32(248,236,210,255),
            Sage = new Color32(64,91,68,255), Tan = new Color32(225,205,170,255);
        public bool Modal { get { return shade!=null; } }
        public CaseView(LinearCase owner)
        {
            this.owner=owner; font=UiFontCatalog.Load();
            var root=new GameObject("CaseNotebookCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(owner.transform,false);
            var c=root.GetComponent<Canvas>(); c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=80;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.85f;
            canvas=(RectTransform)root.transform;
            hud=Panel(canvas,"CurrentObjective",0,0,460,56,Paper);
            hud.anchorMin=hud.anchorMax=new Vector2(0,1); hud.pivot=new Vector2(0,1);hud.anchoredPosition=new Vector2(18,-16);
            goal=Label(hud,"Goal",-5,0,418,46,20,"",false);
            RefreshHud();
        }
        public void RefreshHud()
        {
            if(goal==null) return;
            goal.text=owner.Objective();
            if(string.IsNullOrEmpty(goal.text) && LinearCase.Done("caseClosed")) goal.text="寻蛋委托　·　已回窝";
        }
        public void Tick()
        {
            bool visible=!LinearCase.Busy;
            if(hud.gameObject.activeSelf!=visible) hud.gameObject.SetActive(visible);

        }
        RectTransform Panel(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
            var img=go.GetComponent<Image>();img.color=color;HudPaperStyle.ApplyShape(img,8);
            return r;
        }
        TMP_Text Label(Transform parent,string name,float x,float y,float w,float h,int size,string text,bool center)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));
            var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
            var t=go.GetComponent<TextMeshProUGUI>(); if(font!=null)t.font=font;
            t.text=text;t.fontSize=size;t.color=Ink;t.raycastTarget=false;t.richText=false;
            t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            t.enableAutoSizing=true;t.fontSizeMax=size;t.fontSizeMin=Mathf.Min(size,15);return t;
        }
        void Button(RectTransform parent,string text,float x,float y,float w,float h,Action fn,bool enabled=true)
        {
            var r=Panel(parent,"Choice",x,y,w,h,enabled?Sage:Tan);
            var label=Label(r,"Label",0,0,w-10,h-3,17,text,true); label.color=enabled?Color.white:Ink;
            var b=r.gameObject.AddComponent<Button>();b.interactable=enabled;b.onClick.AddListener(()=>fn());
        }
        void Sheet(string title)
        {
            if(shade==null)
            {
                GameEvents.RaiseNotebookOpened();
                shade=Panel(canvas,"Scrim",0,0,0,0,new Color(0.06f,.10f,.08f,.72f));
                shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;
            }
            if(paper!=null){paper.gameObject.SetActive(false);UnityEngine.Object.Destroy(paper.gameObject);}
            paper=Panel(shade,"Paper",0,0,914,610,Paper);
            Label(paper,"Heading",-65,260,680,48,30,GameLocale.Line(title),false);
            Button(paper,GameLocale.Line("收起"),386,260,95,38,()=>{Close();owner.Release();});
        }
        void Close()
        {
            if(shade==null)return;
            shade.gameObject.SetActive(false);UnityEngine.Object.Destroy(shade.gameObject);
            shade=null;paper=null;
            GameEvents.RaiseNotebookClosed();
        }
        public void Pick(List<CaseAction> actions)
        {
            bool shop=actions.Exists(a=>a.price>0);
            Sheet(shop?"墙缝货单":"想问些什么？");
            string hint=shop
                ? string.Format(GameLocale.Line("随身奶酪　{0} 块"),GameState.GetInt("CheeseCount"))
                : GameLocale.Line("选一个话题。");
            if(shop && LinearCase.Done("chicksMonster") && !LinearCase.Done("frogWords")) {
                string gap=GameLocale.IsEnglish?" ":"　";
                if(actions.Exists(a=>a.id=="mouseChicks")) hint+=gap+GameLocale.Line("问昨晚那几只小鸡？一块。");
                if(actions.Exists(a=>a.id=="mouseSound")) hint+=gap+GameLocale.Line("想听听那声怪叫？五块。");
            }
            Label(paper,"Hint",0,192,800,44,18,hint,false);
            int i=0;
            foreach(var item in actions)
            {
                var a=item;
                string name=GameLocale.Line(a.label);
                if(a.price>0) name=string.Format(GameLocale.Line("{0}　·　{1} 块"),name,a.price);
                Button(paper,name,0,129-i++*52,790,44,()=>{
                    if(a.price>0) Confirm(a);else{Close();owner.Begin(a);}
                },a.price<=GameState.GetInt("CheeseCount"));
            }
        }
        void Confirm(CaseAction a)
        {
            Sheet("向鼠兄弟购买消息");
            if(a.id=="paidFrog") {
                Label(paper,"Offer",0,156,780,55,19,GameLocale.Speech("鼠哥","只不过放我们这儿——保管费八块奶酪碎，公道价。","　"),true);
                if(!LinearCase.Done("feeOffered")){LinearCase.Mark("feeOffered");SaveService.Save();}
            }
            Label(paper,"Item",0,64,750,90,29,GameLocale.Line(a.label),true);
            Label(paper,"Price",0,-12,750,58,20,string.Format(GameLocale.Line("花 {0} 块奶酪，买下后可在手帐中重读。"),a.price),true);
            Button(paper,GameLocale.Line("确认购买"),-120,-119,205,58,()=>{Close();owner.Begin(a);});
            Button(paper,GameLocale.Line("先不买"),120,-119,205,58,()=>{Close();owner.Release();});
        }
        internal void Retry(Action retry,Action shortcut)
        {
            Sheet("池边");
            Button(paper,GameLocale.Line("再听它说一次"),0,75,540,56,()=>{Close();retry();});
            if(LinearCase.Done("paidFrog"))Button(paper,GameLocale.Line("换个说法"),0,6,540,56,()=>{Close();shortcut();});
            Button(paper,GameLocale.Line("我先把话听完。"),0,-68,540,56,()=>{Close();owner.Release();});
        }
        public void Question(CaseAction a,Action<int> answer)
        {
            Sheet("池塘边的谈话");
            Label(paper,"Question",0,132,790,100,24,GameLocale.Line(a.question??a.label),true);
            for(int i=0;i<a.answers.Length;i++)
            {
                int selected=i;Button(paper,GameLocale.Line(a.answers[i]),0,32-i*71,740,60,()=>{Close();answer(selected);});
            }
        }
    }
}
