using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EggRescue
{
    public sealed partial class BookController
    {
        readonly List<Button> sheepTabs = new List<Button>(5);
        Button[] page5TabBtns;
        RectTransform bookCanvas;
        Vector3 authoredBookScale;
        Vector2 fittedCanvasSize;

        // The original canvas matches height. In a 4:3 or narrower game window
        // the outer bookmark would otherwise be partly outside the input surface.
        void FitLinearBook()
        {
            if (!bookCanvas || !boolPanel) return;
            var size=bookCanvas.rect.size;
            if (size.x<=0 || size.y<=0 || fittedCanvasSize==size) return;
            fittedCanvasSize=size;
            var fit=Mathf.Min(1f, size.x/(1728f*Mathf.Abs(authoredBookScale.x)),
                size.y/(925f*Mathf.Abs(authoredBookScale.y)));
            boolPanel.transform.localScale=authoredBookScale*fit;
        }
        void LateUpdate() { if (LinearCase.Active) FitLinearBook(); }

        // page5 itself and its editable ink/text layers are authored in Notebook.prefab.
        // Extend the original bookmarks with the same paper tabs, red notification dots
        // and source font. The original 4 rows are left in place until a fifth is needed.
        void InstallSheepPage()
        {
            if (sheepTabs.Count != 0 || !boolPanel) return;
            var root = GetComponentInParent<Canvas>();
            if(root) bookCanvas=root.rootCanvas.transform as RectTransform;
            authoredBookScale=boolPanel.transform.localScale;
            FitLinearBook();
            var leaf = boolPanel.transform.Find("page5");
            if (!leaf || pageContents == null || pageContents.Length < 4)
            {
                Debug.LogError("[Notebook] The fifth evidence spread is missing from Notebook.prefab.");
                return;
            }
            if (pageContents.Length == 4) Array.Resize(ref pageContents, 5);
            pageContents[4] = leaf.gameObject;
            Font pen = entry_E10.GetComponentInChildren<Text>(true).font;
            for (int p = 0; p < 4; ++p)
            {
                var tab = MakeFifthTab(pageContents[p].transform, page1TabBtns[3], pen, false);
                tab.onClick.AddListener(() => SwitchToPage(5));
                sheepTabs.Add(tab);
                RegisterFifthDot(tab);
            }

            page5TabBtns = new Button[5];
            for (int i = 0; i < 4; ++i)
            {
                var source = page4TabBtns[Mathf.Min(i, 2)];
                var tab = Instantiate(source, leaf, false);
                tab.name = "Tab_Left_Small_" + (i + 1);
                tab.onClick = new Button.ButtonClickedEvent();
                var target = i + 1;
                tab.onClick.AddListener(() => SwitchToPage(target));
                if (i == 3)
                {
                    var r = (RectTransform)tab.transform;
                    r.anchoredPosition = new Vector2(-694f, -165f);
                    var c = page4TabBtns[3];
                    tab.GetComponent<Image>().color = c.GetComponent<Image>().color;
                    tab.transform.Find("Image").GetComponent<Image>().sprite =
                        c.transform.Find("Image").GetComponent<Image>().sprite;
                }
                tab.interactable = true;
                page5TabBtns[i] = tab;
            }
            page5TabBtns[4] = MakeFifthTab(leaf, page4TabBtns[3], pen, true);
            sheepTabs.Add(page5TabBtns[4]);
            Collect(page5TabBtns);
        }

        void RegisterFifthDot(Button b)
        {
            var dot = b.transform.Find("Dot");
            if (!dot) return;
            if (!_pageDots.TryGetValue(5, out var list))
                _pageDots.Add(5, list=new List<GameObject>());
            list.Add(dot.gameObject);
            dot.gameObject.SetActive(false);
        }

        static Button MakeFifthTab(Transform parent, Button source, Font pen, bool selected)
        {
            var tab = Instantiate(source, parent, false);
            tab.name = selected ? "Tab_Right_5" : "Tab_Right_Small_5";
            tab.onClick = new Button.ButtonClickedEvent();
            var r = (RectTransform)tab.transform;
            r.anchoredPosition = selected ? new Vector2(715,-319) : new Vector2(727,-358);
            r.sizeDelta = selected ? new Vector2(99,158) : new Vector2(73,92);
            tab.GetComponent<Image>().color = new Color32(183,140,180,255);
            tab.transform.Find("Image").gameObject.SetActive(false);
            var mark = new GameObject("Number",typeof(RectTransform),typeof(Text));
            var rt = (RectTransform)mark.transform;
            rt.SetParent(tab.transform,false);
            rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
            rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero;
            rt.localRotation = Quaternion.Euler(0,0,-6);
            var lettering = mark.GetComponent<Text>();
            lettering.font=pen; lettering.fontSize=selected?85:65; lettering.fontStyle=FontStyle.Bold;
            lettering.alignment=TextAnchor.MiddleCenter; lettering.raycastTarget=false;
            lettering.horizontalOverflow=HorizontalWrapMode.Overflow;
            lettering.verticalOverflow=VerticalWrapMode.Overflow; lettering.text="5";
            lettering.color = new Color32(38,30,31,255);
            tab.transform.Find("Dot").SetAsLastSibling();
            tab.interactable = !selected;
            return tab;
        }
    }
}
