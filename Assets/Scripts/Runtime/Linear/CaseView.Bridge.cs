using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue
{
    internal sealed partial class CaseView
    {
        internal void HoldBridge(Action resume)
        {
            // Let the last words fade over the visible far bank. Only the button and
            // the open sketchbook page cover the 3D frame.
            GameEvents.RaiseNotebookOpened();
            shade=Panel(canvas,"BridgePause",0,0,0,0,Color.clear);
            shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;
            shade.offsetMin=shade.offsetMax=Vector2.zero;
            var card=Panel(shade,"速写",0,0,217,153,Paper);
            card.anchorMin=card.anchorMax=new Vector2(0,0);
            card.anchoredPosition=new Vector2(135,91);
            card.localRotation=Quaternion.Euler(0,0,6);
            var drawing=Panel(card,"白石与歪嘴",0,7,112,110,Color.white);
            var art=drawing.GetComponent<Image>();
            art.sprite=Resources.Load<Sprite>("MiniGameArt/SP_M05_whitestone_Q12");
            art.type=Image.Type.Simple; art.preserveAspect=true;
            EggRescue.MiniGame.StoneSketchDrawing.Draw(drawing,true,.50f);
            Label(card,"笔记",0,-56,201,26,15,"谷仓屋顶　·　白石背面",true);
            owner.StartCoroutine(WaitAtBridge(card,resume));
        }

        IEnumerator WaitAtBridge(RectTransform card,Action resume)
        {
            var original=shade;
            float t=0f;
            while(t<2f && original && original==shade)
            {
                yield return null;
                if(!GameEvents.Paused) t+=Time.unscaledDeltaTime;
            }
            if(!original || original!=shade) yield break;
            card.gameObject.SetActive(false);
            AudioDirector.PlayAudio("audio_closeNote");
            var footer=Panel(shade,"BridgeContinue",0,0,180,56,Color.clear);
            footer.anchorMin=footer.anchorMax=new Vector2(.5f,0); footer.anchoredPosition=new Vector2(0,55);
            Button(footer,"继续",0,0,164,48,()=>{Close();resume();});
        }
    }
}
