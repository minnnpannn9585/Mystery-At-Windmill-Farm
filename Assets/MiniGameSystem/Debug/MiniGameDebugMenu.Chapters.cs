#if UNITY_EDITOR
using System;
using EggRescue.Recaps;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame.EditorTools
{
    public sealed partial class MiniGameDebugMenu
    {
        RectTransform _chapterLayer;
        TMP_Text _chapterInfo, _chapterStatus;
        Button _chapters, _loadChapter, _returnFromChapter;
        bool _choosingChapter;

        static void At(RectTransform rect,float x,float y,float w,float h)
        {
            MiniGameUIKit.Place(rect,Vector2.one*.5f,Vector2.one*.5f,new Vector2(x,y),new Vector2(w,h));
        }

        static Button ChapterButton(RectTransform parent,string text,float x,float y,float w,Action action,bool primary=false)
        {
            var button=MiniGameUIKit.Btn(parent,text,text,primary ? MiniGameTheme.Yellow : MiniGameTheme.Cream,
                MiniGameTheme.Deep,19f);
            At((RectTransform)button.transform,x,y,w,46);
            button.onClick.AddListener(()=>action());
            return button;
        }

        void BuildChapters()
        {
            _chapters=ChapterButton(_body,"F6  章节调试",0,-188,190,ToggleChapters,true);
            _chapterStatus=MiniGameUIKit.Label(_body,"ChapterStatus",16f,MiniGameTheme.Cream);
            At(_chapterStatus.rectTransform,0,-237,204,32);
            _chapterLayer=MiniGameUIKit.Panel(transform,"ChapterDebug",new Color(0,0,0,.46f),0,true);
            MiniGameUIKit.Stretch(_chapterLayer);
            var box=MiniGameUIKit.Panel(_chapterLayer,"Chapters",new Color(.065f,.09f,.11f,.985f),18,true);
            At(box,0,0,820,580);
            var title=MiniGameUIKit.Label(box,"Title",29f,MiniGameTheme.Yellow,TextAlignmentOptions.Left);
            At(title.rectTransform,-77,240,586,48);
            title.text="章节调试    /    过场预览";
            ChapterButton(box,"关闭  F6",305,240,132,ToggleChapters);
            _chapterInfo=MiniGameUIKit.Label(box,"Progress",18f,MiniGameTheme.Cream,TextAlignmentOptions.Left);
            At(_chapterInfo.rectTransform,0,185,740,44);
            _chapterInfo.enableWordWrapping=true;
            for (int i=0;i<ChapterDebugSession.Names.Length;i++)
            {
                int chapter=i;
                float y=119-i*62;
                var label=MiniGameUIKit.Label(box,"Chapter"+i,21f,MiniGameTheme.Cream,TextAlignmentOptions.Left);
                At(label.rectTransform,-221,y,298,46);
                label.text=(i==4 ? "尾声" : "0"+(i+1))+"   "+ChapterDebugSession.Names[i];
                ChapterButton(box,"跳到章首",-4,y,128,()=>DoChapter(()=>ChapterDebugSession.Jump(chapter,false)));
                ChapterButton(box,"进入章末",146,y,128,()=>DoChapter(()=>ChapterDebugSession.Jump(chapter,true)));
                ChapterButton(box,"只看动画",302,y,139,()=>DoChapter(()=>ChapterDebugSession.Preview(chapter)),true);
            }
            _loadChapter=ChapterButton(box,"读取调试档",-258,-204,225,()=>DoChapter(ChapterDebugSession.LoadDebug));
            _returnFromChapter=ChapterButton(box,"返回切章前",0,-204,225,()=>DoChapter(ChapterDebugSession.Return));
            var hint=MiniGameUIKit.Label(box,"Hint",16f,MiniGameTheme.Yellow);
            At(hint.rectTransform,0,-256,770,32);
            hint.text="跳章使用独立存档，进入章末会触发最后一段剧情。只看动画保留当前进度。";
            _chapterLayer.gameObject.SetActive(false);
        }

        void UpdateChapters()
        {
            if (_choosingChapter && !ChapterDebugSession.InFarm) CloseChapters();
            if (Input.GetKeyDown(KeyCode.F6) || (_choosingChapter && Input.GetKeyDown(KeyCode.Escape)))
                ToggleChapters();
            bool ready=ChapterDebugSession.InFarm && !LinearCase.Busy && !_jumping && !RecapScenes.IsPlaying;
            _chapters.interactable=ready;
            _chapterStatus.text=!ChapterDebugSession.InFarm ? "进入农场后可用" :
                ChapterDebugSession.Active ? "调试档  ·  F5 / F9" : "当前游戏进度";
            if (_panel.gameObject.activeSelf==RecapScenes.IsPlaying)
                _panel.gameObject.SetActive(!RecapScenes.IsPlaying);
        }

        void ToggleChapters()
        {
            if (_choosingChapter) { CloseChapters(); return; }
            if (!ChapterDebugSession.InFarm || LinearCase.Busy || RecapScenes.IsPlaying || _jumping) return;
            _choosingChapter=true;
            GameEvents.RaiseNotebookOpened();
            _chapterLayer.gameObject.SetActive(true);
            _returnFromChapter.interactable=ChapterDebugSession.Active;
            _loadChapter.interactable=ChapterDebugSession.CanLoad;
            int index=ChapterDebugSession.CurrentChapter;
            string name=index<ChapterDebugSession.Names.Length ? ChapterDebugSession.Names[index] : "已结案";
            _chapterInfo.text=(ChapterDebugSession.Active ? "独立调试档" : "原进度")+"    ·    "+name+"    "+LinearCase.CurrentGoal;
        }

        void CloseChapters()
        {
            if (!_choosingChapter) return;
            _choosingChapter=false;
            _chapterLayer.gameObject.SetActive(false);
            GameEvents.RaiseNotebookClosed();
        }

        void DoChapter(Action action)
        {
            if (!_choosingChapter) return;
            CloseChapters();
            try { action(); }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ToggleChapters();
                _chapterInfo.text="操作失败    "+ex.Message;
            }
        }

        void OnDisable() { CloseChapters(); }
    }
}
#endif
